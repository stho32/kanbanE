using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Aufgaben.Aendern;

// Eine Transaktion je Änderung: erst die Zeile der Aufgabe sperren, dann Sichtbarkeit und Recht lesen, entscheiden, schreiben.
// Sperre und Platzlesen laufen immer, damit eine unbekannte und eine unsichtbare Aufgabe gleich viel kosten.
internal sealed class AufgabenaenderungTransaktion(string verbindung, Aenderungshaken haken)
{
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly KlassenwahlRepository _klassen = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Aufgabenschreibung> SchreibeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, GepruefteAenderung aenderung,
        int? version, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeUnterSperreAsync(tx, benutzer, kennung, aenderung, version, jetzt, ct), ct), ct);

    private async Task<Aufgabenschreibung> SchreibeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        GepruefteAenderung aenderung, int? version, DateTimeOffset jetzt, CancellationToken ct)
    {
        var gespeichert = await _aufgaben.SperreStandAsync(tx, kennung.Wert, ct);
        await WarteAmHakenAsync(ct);
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var ausgang = Aenderungsentscheidung.Entscheide(benutzer, gespeichert, plaetze, version);
        if (ausgang is Schreibausgang abgewiesen)
        {
            return Aufgabenschreibung.Ohne(abgewiesen);
        }

        var klasse = await BestimmeKlassenzielAsync(tx, gespeichert!, plaetze, aenderung.Klasse, ct);
        if (klasse is { IstUnbekannt: true })
        {
            return Aufgabenschreibung.Ohne(Schreibausgang.KlasseUnbekannt);
        }

        var gespeicherteLabels = await _aufgaben.LiesLabelsAsync(tx, kennung.Wert, ct);
        var aenderungen = Feldvergleich.Vergleiche(gespeichert!, gespeicherteLabels, aenderung, klasse?.Ziel);
        if (aenderungen.SindLeer)
        {
            return Aufgabenschreibung.Ohne(Schreibausgang.Unveraendert);
        }

        await _aufgaben.SchreibeFelderAsync(tx, kennung.Wert, aenderungen, gespeichert!.Version, benutzer.Id, jetzt, ct);
        var nummer = await HaengeHistorieAnAsync(tx, kennung.Wert, benutzer, aenderungen, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Aufgabenschreibung(Schreibausgang.Geschrieben, new Aenderungsmeldungen(meldungen), aenderungen);
    }

    private async Task WarteAmHakenAsync(CancellationToken ct)
    {
        if (haken.NachDemSperren is { } nachDemSperren)
        {
            await nachDemSperren(ct);
        }
    }

    // Ein unverändert mitgeschickter Schlüssel wird nicht geprüft (ADR-0048 Festlegung 3): binär gleich dem Schlüssel der gespeicherten Identität.
    private async Task<Klassenpruefung?> BestimmeKlassenzielAsync(SqlTransaktion tx, GesperrterAufgabenstand gespeichert, SichtbarePlaetze plaetze,
        Feldwert? klasse, CancellationToken ct)
    {
        if (klasse is null)
        {
            return null;
        }

        if (klasse.Wert is not string schluessel)
        {
            return new Klassenpruefung(new Klassenziel(null), false);
        }

        var bleibtGleich = string.Equals(schluessel, gespeichert.Klassenschluessel, StringComparison.Ordinal);
        if (bleibtGleich)
        {
            return new Klassenpruefung(new Klassenziel(gespeichert.KlasseId), false);
        }

        var boards = Klassenboards(plaetze);
        haken.BeiKlassenfrage?.Invoke(boards);
        var klasseId = await _klassen.KlasseFuerBoardsAsync(tx, schluessel, boards, ct);
        return new Klassenpruefung(new Klassenziel(klasseId), klasseId is null);
    }

    // Die Boards, über die eine Klasse gilt: dieselbe sichtbare, nicht gelöschte Menge wie beim Lesen (Angriffsmatrix I0101 KL3).
    private static int[] Klassenboards(SichtbarePlaetze plaetze)
    {
        var boards = new List<int>(plaetze.Platzanzahl);
        foreach (var platz in plaetze)
        {
            boards.Add(platz.BoardId);
        }

        return boards.ToArray();
    }

    // Je geändertem Feld eine Zeile in der Reihenfolge Titel, Klasse, Labels, Fälligkeit, Beschreibung; die Meldung trägt die letzte Nummer.
    private async Task<long> HaengeHistorieAnAsync(SqlTransaktion tx, Guid aufgabe, AngemeldeterBenutzer benutzer, Feldaenderungen aenderungen,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        long nummer = 0;
        if (aenderungen.Titel is { } titel)
        {
            nummer = await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.titel", titel.Alt, titel.Neu, jetzt, ct);
        }

        if (aenderungen.Klasse is { } klasse)
        {
            nummer = await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.klasse", Historienwerte.Klasse(klasse.Alt),
                Historienwerte.Klasse(klasse.Neu), jetzt, ct);
        }

        if (aenderungen.Labels is { } labels)
        {
            nummer = await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.labels", Historienwerte.Labels(labels.Alt),
                Historienwerte.Labels(labels.Neu), jetzt, ct);
        }

        if (aenderungen.Faellig is { } faellig)
        {
            nummer = await _ereignisse.AufgabeFeldAnhaengenAsync(tx, aufgabe, benutzer, "aufgabe.faellig", Historienwerte.Faelligkeit(faellig.Alt),
                Historienwerte.Faelligkeit(faellig.Neu), jetzt, ct);
        }

        if (aenderungen.Beschreibung is { } beschreibung)
        {
            nummer = await _ereignisse.AufgabeBeschreibungAnhaengenAsync(tx, aufgabe, benutzer, beschreibung.Text, jetzt, ct);
        }

        return nummer;
    }

    private sealed record Klassenpruefung(Klassenziel Ziel, bool IstUnbekannt);
}

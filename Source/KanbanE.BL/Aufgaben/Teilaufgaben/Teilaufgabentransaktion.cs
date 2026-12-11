using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Eine Transaktion je Anlage oder Änderung (Angriffsmatrix I0104 E1): Sperre der Aufgabe vor jedem Lesen (unter RCSI läse ein Zählen ohne
// Sperre den alten Stand), dann Sichtbarkeit vor Recht (geteilt mit dem Ändern der Aufgabe), dann der Weg. Stand und „zuletzt geändert“ der
// Aufgabe bleiben (ADR-0048 Festlegung 4); die Meldung geht erst nach dem Commit und trägt nur die Aufgabe.
internal sealed partial class Teilaufgabentransaktion(string verbindung, Teilaufgabenhaken haken)
{
    public const int HoechstensTeilaufgaben = 100;
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly TeilaufgabenRepository _teilaufgaben = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Teilaufgabenschreibung> LegeAnAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Guid id, bool istVomClient, string text,
        DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx => LegeUnterSperreAnAsync(tx, benutzer, kennung, id, istVomClient, text, jetzt, ct), ct), ct);

    public Task<Teilaufgabenschreibung> AendereAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Teilaufgabenkennung teilaufgabe,
        Teilaufgabenaenderung aenderung, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx => AendereUnterSperreAsync(tx, benutzer, kennung, teilaufgabe, aenderung, jetzt, ct), ct), ct);

    private async Task<Teilaufgabenausgang?> SperreUndPruefeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, CancellationToken ct)
    {
        var pruefung = await SperreUndPruefeMitPlaetzenAsync(tx, benutzer, kennung, ct);
        return pruefung.Abweisung;
    }

    // Die eine Prüfstelle für Sperre, Sicht und Recht an der Quelle. Das Ausgliedern (ADR-0056) braucht zusätzlich die sichtbaren Plätze, die unter dieser Sperre
    // gelesen wurden: das Zielboard und das Recht dort entscheiden über genau diese Plätze, nie über eine zweite Lesung (Angriffsmatrix I0229 B3, B6).
    internal async Task<Quellpruefung> SperreUndPruefeMitPlaetzenAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, CancellationToken ct)
    {
        var gespeichert = await _aufgaben.SperreStandAsync(tx, kennung.Wert, ct);
        await RufeHakenAsync(haken.NachDemSperren, ct);
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var abgewiesen = Aenderungsentscheidung.Entscheide(benutzer, gespeichert, plaetze, null);
        Teilaufgabenausgang? abweisung = abgewiesen switch
        {
            null => null,
            Schreibausgang.NichtGefunden => Teilaufgabenausgang.AufgabeNichtGefunden,
            Schreibausgang.OhneBearbeitungsrecht => Teilaufgabenausgang.OhneBearbeitungsrecht,
            _ => throw new InvalidOperationException("Unbekannter Ausgang der gemeinsamen Prüfung von Sichtbarkeit und Recht.")
        };
        return new Quellpruefung(abweisung, gespeichert, plaetze);
    }

    private async Task<Teilaufgabenschreibung> LegeUnterSperreAnAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Guid id,
        bool istVomClient, string text, DateTimeOffset jetzt, CancellationToken ct)
    {
        var abgewiesen = await SperreUndPruefeAsync(tx, benutzer, kennung, ct);
        if (abgewiesen is Teilaufgabenausgang ausgang)
        {
            return Teilaufgabenschreibung.Ohne(ausgang);
        }

        var vorhandene = await WiederholungAsync(tx, kennung, id, istVomClient, text, ct);
        if (vorhandene is not null)
        {
            return vorhandene;
        }

        var bestand = await _teilaufgaben.ZaehleAsync(tx, kennung.Wert, ct);
        var istVoll = bestand.Anzahl >= HoechstensTeilaufgaben;
        if (istVoll)
        {
            return Teilaufgabenschreibung.Ohne(Teilaufgabenausgang.ZuViele);
        }

        await RufeHakenAsync(haken.VorDemSchreiben, ct);
        var istEingefuegt = await _teilaufgaben.FuegeEinAsync(tx, kennung.Wert, id, bestand.HoechstePosition + 1, text, benutzer.Id, benutzer.HandelndePersonIdPflicht, jetzt, ct);
        if (!istEingefuegt)
        {
            return Teilaufgabenschreibung.Ohne(Teilaufgabenausgang.KennungVergeben);
        }

        await RufeHakenAsync(haken.NachDemSchreiben, ct);
        var eintrag = new Teilaufgabeneintrag(id, text, false, 1);
        var nummer = await _ereignisse.AufgabeTeilaufgabeAnhaengenAsync(tx, kennung.Wert, benutzer, "teilaufgabe.angelegt", null,
            new { teilaufgabeId = id, text }, jetzt, ct);
        return await MitMeldungenAsync(tx, kennung, Teilaufgabenausgang.Angelegt, eintrag, nummer, jetzt, ct);
    }

    // Eine entfernte Kennung bleibt vergeben, sobald der Verlauf dieser Aufgabe (nie der einer fremden) ihre Entfernung nennt; zurück kommt sie nur über das
    // Wiederherstellen (ADR-0055 Entscheidung 3, Änderung 4).
    // Eine Kennung, die es gibt: an dieser Aufgabe mit demselben Text ist es die Wiederholung (unverändert, heutiger Zustand), sonst ist sie
    // vergeben — an einer fremden Aufgabe unabhängig vom Text, byte-gleich (E3, kein Text-Orakel). Der Vergleich ist ordinal auf dem geprüften Text.
    private async Task<Teilaufgabenschreibung?> WiederholungAsync(SqlTransaktion tx, Aufgabenkennung kennung, Guid id, bool istVomClient, string text,
        CancellationToken ct)
    {
        if (!istVomClient)
        {
            return null;
        }

        var bestehende = await _teilaufgaben.LiesNachKennungAsync(tx, id, ct);
        if (bestehende is null)
        {
            var istEntfernt = await _teilaufgaben.WurdeEntferntAsync(tx, kennung.Wert, id, ct);
            if (istEntfernt)
            {
                return Teilaufgabenschreibung.Ohne(Teilaufgabenausgang.KennungVergeben);
            }

            return null;
        }

        var istWiederholung = bestehende.AufgabeId == kennung.Wert && string.Equals(bestehende.Eintrag.Text, text, StringComparison.Ordinal);
        if (istWiederholung)
        {
            return Teilaufgabenschreibung.Mit(Teilaufgabenausgang.Unveraendert, bestehende.Eintrag);
        }

        return Teilaufgabenschreibung.Ohne(Teilaufgabenausgang.KennungVergeben);
    }

    private async Task<Teilaufgabenschreibung> AendereUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        Teilaufgabenkennung teilaufgabe, Teilaufgabenaenderung aenderung, DateTimeOffset jetzt, CancellationToken ct)
    {
        var abgewiesen = await SperreUndPruefeAsync(tx, benutzer, kennung, ct);
        if (abgewiesen is Teilaufgabenausgang ausgang)
        {
            return Teilaufgabenschreibung.Ohne(ausgang);
        }

        var zeile = await _teilaufgaben.LiesDerAufgabeAsync(tx, kennung.Wert, teilaufgabe.Wert, ct);
        if (zeile is null)
        {
            return Teilaufgabenschreibung.Ohne(Teilaufgabenausgang.TeilaufgabeNichtGefunden);
        }

        var istVeraltet = aenderung.Version is int gelesen && gelesen != zeile.Eintrag.Version;
        if (istVeraltet)
        {
            return Teilaufgabenschreibung.Ohne(Teilaufgabenausgang.Veraltet);
        }

        var ziel = await LiesZielAsync(tx, kennung, teilaufgabe, aenderung.Nach, ct);
        if (ziel is null)
        {
            return Teilaufgabenschreibung.Ohne(Teilaufgabenausgang.NachUnbekannt);
        }

        var aenderungen = Aenderungsplan.Plane(zeile, aenderung, ziel);
        if (aenderungen.IstLeer)
        {
            return Teilaufgabenschreibung.Mit(Teilaufgabenausgang.Unveraendert, zeile.Eintrag);
        }

        return await SchreibeAsync(tx, benutzer, kennung, zeile, aenderungen, ziel, jetzt, ct);
    }

    // null heißt: ein Ziel wurde genannt, gehört aber nicht zu dieser Aufgabe oder ist die Teilaufgabe selbst.
    private async Task<Zielstelle?> LiesZielAsync(SqlTransaktion tx, Aufgabenkennung kennung, Teilaufgabenkennung teilaufgabe, Teilaufgabennach? nach,
        CancellationToken ct)
    {
        if (nach is null)
        {
            return Zielstelle.Keine;
        }

        if (nach.Ziel is null)
        {
            return Zielstelle.AmAnfang;
        }

        var istSelbst = nach.Ziel.Wert == teilaufgabe.Wert;
        if (istSelbst)
        {
            return null;
        }

        var ziel = await _teilaufgaben.LiesDerAufgabeAsync(tx, kennung.Wert, nach.Ziel.Wert, ct);
        if (ziel is null)
        {
            return null;
        }

        return new Zielstelle(ziel.Position, ziel.Eintrag.Id);
    }

    private async Task<Teilaufgabenschreibung> SchreibeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Teilaufgabenzeile zeile,
        Aenderungsplan plan, Zielstelle ziel, DateTimeOffset jetzt, CancellationToken ct)
    {
        await RufeHakenAsync(haken.VorDemSchreiben, ct);
        var alt = zeile.Eintrag;
        var istGeschrieben = await _teilaufgaben.AendereAsync(tx, kennung.Wert, alt.Id, plan.NeuerText, plan.NeuErledigt, alt.Version, benutzer.Id, benutzer.HandelndePersonIdPflicht, jetzt, ct);
        if (!istGeschrieben)
        {
            return Teilaufgabenschreibung.Ohne(Teilaufgabenausgang.Veraltet);
        }

        if (plan.VerschiebtSich)
        {
            await _teilaufgaben.NummeriereAsync(tx, kennung.Wert, alt.Id, ziel.Position, ct);
        }

        await RufeHakenAsync(haken.NachDemSchreiben, ct);
        long nummer = 0;
        foreach (var ereignis in plan.Ereignisse(alt, ziel))
        {
            nummer = await _ereignisse.AufgabeTeilaufgabeAnhaengenAsync(tx, kennung.Wert, benutzer, ereignis.Art, ereignis.AlterWert, ereignis.NeuerWert, jetzt, ct);
        }

        var eintrag = new Teilaufgabeneintrag(alt.Id, plan.NeuerText, plan.NeuErledigt, alt.Version + 1);
        return await MitMeldungenAsync(tx, kennung, Teilaufgabenausgang.Geaendert, eintrag, nummer, jetzt, ct);
    }

    private async Task<Teilaufgabenschreibung> MitMeldungenAsync(SqlTransaktion tx, Aufgabenkennung kennung, Teilaufgabenausgang ausgang,
        Teilaufgabeneintrag eintrag, long nummer, DateTimeOffset jetzt, CancellationToken ct)
    {
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Teilaufgabenschreibung(ausgang, eintrag, new Aenderungsmeldungen(meldungen));
    }

    private static async Task RufeHakenAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }
}

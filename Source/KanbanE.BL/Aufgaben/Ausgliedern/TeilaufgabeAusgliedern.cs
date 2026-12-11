using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.Nummernkreise;
using Serilog;

namespace KanbanE.BL.Aufgaben.Ausgliedern;

// Interactor der Interaction I0229 (A00104, ADR-0056): aus einer Teilaufgabe wird in einer Transaktion eine neue Aufgabe auf einem Board der Quelle oder nichts.
// Die Prüfreihenfolge steht an einer Stelle: Sperre und Sicht der Quelle, Recht an der Quelle, das Zielboard unter den sichtbaren Plätzen der Quelle, Recht am
// Zielboard, Spalte, Teilaufgabe, Stand — Recht vor Wert, und für jedes „nicht erreichbar“ dieselbe Antwort. Geschrieben wird erst danach: Aufgabe anlegen, Klasse und
// Labels übernehmen, Teilaufgabe entfernen, Rückverweis, Nummer zuletzt. Gemeldet wird erst nach dem Commit, je Board der Quelle einmal und für das Ziel einmal.
public sealed class TeilaufgabeAusgliedern
{
    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<Guid> _neueKennung;
    private readonly Ausgliederungshaken _haken;
    private readonly Teilaufgabentransaktion _teilaufgaben;
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly Aufgabenanlegeschritt _anlegen = new();
    private readonly Feldhistorie _historie = new();
    private readonly AusgliederungRepository _spur = new();

    public TeilaufgabeAusgliedern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Func<Guid> neueKennung)
        : this(verbindung, uhr, verteiler, neueKennung, Ausgliederungshaken.Keine, Teilaufgabenhaken.Keine) { }

    internal TeilaufgabeAusgliedern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Func<Guid> neueKennung, Ausgliederungshaken haken,
        Teilaufgabenhaken teilaufgabenhaken)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _neueKennung = neueKennung;
        _haken = haken;
        _teilaufgaben = new Teilaufgabentransaktion(verbindung, teilaufgabenhaken);
    }

    public async Task<Ausgliederungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung quelle, Teilaufgabenkennung teilaufgabe,
        Ausgliederungsanfrage anfrage, CancellationToken ct = default)
    {
        var gespeichert = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeAsync(tx, benutzer, quelle, teilaufgabe, anfrage, ct), ct), ct);
        foreach (var meldung in gespeichert.Meldungen)
        {
            await MeldeAsync(meldung);
        }

        return gespeichert.Ergebnis;
    }

    private async Task<Gespeichert> SchreibeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung quelle, Teilaufgabenkennung teilaufgabe,
        Ausgliederungsanfrage anfrage, CancellationToken ct)
    {
        var pruefung = await _teilaufgaben.SperreUndPruefeMitPlaetzenAsync(tx, benutzer, quelle, ct);
        if (pruefung.Abweisung is Teilaufgabenausgang abweisung)
        {
            return Gespeichert.Ohne(DerAbweisung(abweisung, quelle));
        }

        await RufeAsync(_haken.NachDerPruefung, ct);
        var ziel = FindeZiel(pruefung.Plaetze, anfrage.Board);
        if (ziel is null)
        {
            return Gespeichert.Ohne(new Ausgliederungsergebnis.BoardNichtGefunden(quelle));
        }

        var darfAnlegen = benutzer.IstSuperadmin || ziel.Bearbeitbar;
        if (!darfAnlegen)
        {
            return Gespeichert.Ohne(new Ausgliederungsergebnis.OhneBearbeitungsrecht(quelle));
        }

        var ort = await _plaetze.LiesAnlageortAsync(tx, ziel.BoardId, anfrage.Spalte, ct);
        if (ort is null)
        {
            return Gespeichert.Ohne(new Ausgliederungsergebnis.UnzulaessigeSpalte(quelle));
        }

        var neueAufgabe = _neueKennung();
        var plan = await _teilaufgaben.PlaneAusgliederungAsync(tx, quelle, new Entfernungswunsch(teilaufgabe, anfrage.Version), neueAufgabe, ct);
        if (plan.Abweisung is Teilaufgabenausgang planabweisung)
        {
            return Gespeichert.Ohne(DerAbweisung(planabweisung, quelle));
        }

        var inhalt = Ausgliederungstext.Bilde(plan.Entfernungen.Single().Zeile.Eintrag.Text);
        if (inhalt is null)
        {
            return Gespeichert.Ohne(new Ausgliederungsergebnis.TextUngueltig(quelle));
        }

        return await SchreibeUnterSperreAsync(tx, benutzer, quelle, pruefung.Stand!, ort, plan, inhalt, neueAufgabe, ct);
    }

    private async Task<Gespeichert> SchreibeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung quelle, GesperrterAufgabenstand stand,
        Anlageort ort, Entfernungsplan plan, Ausgliederungstext inhalt, Guid neueAufgabe, CancellationToken ct)
    {
        var jetzt = _uhr.GetUtcNow();
        var teilaufgabe = plan.Entfernungen.Single().Zeile.Eintrag.Id;
        var labels = await _aufgaben.LiesLabelsAsync(tx, quelle.Wert, ct);
        var angelegt = await _anlegen.LegeAnAsync(tx, ort, neueAufgabe, benutzer, inhalt.Titel, [], Zeitangabe.Jetzt(jetzt), ct);
        await _aufgaben.SchreibeUebernahmeAsync(tx, neueAufgabe, stand.KlasseId, labels, inhalt.Beschreibung, ct);
        await _historie.HaengeUebernahmeAnAsync(tx, neueAufgabe, benutzer, stand.KlasseId, labels, inhalt.Beschreibung, jetzt, ct);
        await RufeAsync(_haken.NachDemAnlegen, ct);
        var entfernt = await _teilaufgaben.EntferneSchrittAsync(tx, benutzer, quelle, plan, jetzt, ct);
        await RufeAsync(_haken.NachDemEntfernen, ct);
        await _spur.TrageEinAsync(tx, neueAufgabe, quelle.Wert, teilaufgabe, benutzer.Id, jetzt, ct);
        await RufeAsync(_haken.NachDerSpur, ct);
        await _spur.HaengeEreignisAnAsync(tx, neueAufgabe, benutzer, quelle.Wert, teilaufgabe, jetzt, ct);
        var nummer = await _anlegen.NummeriereAsync(tx, ort, neueAufgabe, ct);
        await RufeAsync(_haken.NachDerNummer, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, quelle.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(entfernt, board, "aufgabe.geaendert", jetzt, quelle.Wert)).Append(angelegt).ToArray();
        var aufgabe = new AngelegteAufgabe(neueAufgabe, ort.Kreis, nummer, inhalt.Titel, ort.BoardId, ort.Slug, ort.SpalteId, ort.Spaltenname, new Kuerzelliste([]),
            ort.KreisArt);
        return new Gespeichert(new Ausgliederungsergebnis.Ausgegliedert(aufgabe, quelle, teilaufgabe), meldungen);
    }

    // Das Zielboard ist ein sichtbares, nicht gelöschtes Board der Quelle: der Vergleich ist ordinal über genau diese Plätze, nie eine Frage an alle Boards.
    private static SichtbarerPlatz? FindeZiel(SichtbarePlaetze plaetze, string board)
    {
        foreach (var platz in plaetze)
        {
            var istDasZiel = string.Equals(platz.Slug, board, StringComparison.Ordinal);
            if (istDasZiel)
            {
                return platz;
            }
        }

        return null;
    }

    private static Ausgliederungsergebnis DerAbweisung(Teilaufgabenausgang ausgang, Aufgabenkennung quelle) => ausgang switch
    {
        Teilaufgabenausgang.AufgabeNichtGefunden => new Ausgliederungsergebnis.AufgabeNichtGefunden(),
        Teilaufgabenausgang.OhneBearbeitungsrecht => new Ausgliederungsergebnis.OhneBearbeitungsrecht(quelle),
        Teilaufgabenausgang.TeilaufgabeNichtGefunden => new Ausgliederungsergebnis.TeilaufgabeNichtGefunden(quelle),
        Teilaufgabenausgang.Veraltet => new Ausgliederungsergebnis.Veraltet(quelle),
        _ => throw new InvalidOperationException("Unbekannter Grund beim Ausgliedern einer Teilaufgabe.")
    };

    private static async Task RufeAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }

    // Nach dem Commit gilt die Schreibung: ein Fehler beim Wecken ändert sie nicht und die Antwort nicht; das Protokoll nennt nur Kennung, Art und Fehlertyp.
    private async Task MeldeAsync(GeschriebenesEreignis meldung)
    {
        try
        {
            await _verteiler.MeldenAsync(meldung);
        }
        catch (Exception fehler)
        {
            Log.Warning("teilaufgabe.meldung-fehlgeschlagen aufgabeId={AufgabeId} art={Art} fehlertyp={Fehlertyp}", meldung.AufgabeId, meldung.Art, fehler.GetType().Name);
        }
    }

    private sealed record Gespeichert(Ausgliederungsergebnis Ergebnis, IReadOnlyList<GeschriebenesEreignis> Meldungen)
    {
        public static Gespeichert Ohne(Ausgliederungsergebnis ergebnis) => new(ergebnis, []);
    }
}

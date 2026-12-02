using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aendern;

// Eine Transaktion je Änderung: erst die Zeile der Aufgabe sperren, dann Sichtbarkeit und Recht lesen, entscheiden, schreiben.
// Sperre und Platzlesen laufen immer, damit eine unbekannte und eine unsichtbare Aufgabe gleich viel kosten.
internal sealed class AufgabenaenderungTransaktion(string verbindung)
{
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Aufgabenschreibung> SchreibeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Aufgabenbeschreibung? beschreibung,
        int? version, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeUnterSperreAsync(tx, benutzer, kennung, beschreibung, version, jetzt, ct), ct), ct);

    private async Task<Aufgabenschreibung> SchreibeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        Aufgabenbeschreibung? beschreibung, int? version, DateTimeOffset jetzt, CancellationToken ct)
    {
        var gespeichert = await _aufgaben.SperreStandAsync(tx, kennung.Wert, ct);
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var ausgang = Aenderungsentscheidung.Entscheide(benutzer, gespeichert, plaetze, beschreibung, version);
        if (ausgang != Schreibausgang.Geschrieben)
        {
            return Aufgabenschreibung.Ohne(ausgang);
        }

        await _aufgaben.SchreibeBeschreibungAsync(tx, kennung.Wert, beschreibung!.Text, gespeichert!.Version, benutzer.Id, jetzt, ct);
        var nummer = await _ereignisse.AufgabeBeschreibungAnhaengenAsync(tx, kennung.Wert, benutzer, beschreibung.Text, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Aufgabenschreibung(Schreibausgang.Geschrieben, new Aenderungsmeldungen(meldungen));
    }
}

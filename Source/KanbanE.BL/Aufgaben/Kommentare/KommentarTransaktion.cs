using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Eine Transaktion je Kommentar mit derselben Sperre, Sichtbarkeit und Rechteregel wie das Ändern der Aufgabe (Aenderungsentscheidung,
// Bearbeitungsrecht.Gilt): Sperre der Aufgabe, sichtbare Plätze, entscheiden, anhängen. Stand und „zuletzt geändert“ bleiben
// (ADR-0048 Festlegung 4); die Meldung trägt die Kommentar-Id als Nummer, es entsteht keine Ereigniszeile.
internal sealed class KommentarTransaktion(string verbindung, Kommentarhaken haken)
{
    public const string Meldungsart = "aufgabe.kommentiert";

    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly KommentarRepository _kommentare = new();

    public Task<Kommentarschreibung> HaengeAnAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Kommentartext text,
        DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx => HaengeUnterSperreAnAsync(tx, benutzer, kennung, text, jetzt, ct), ct), ct);

    private async Task<Kommentarschreibung> HaengeUnterSperreAnAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        Kommentartext text, DateTimeOffset jetzt, CancellationToken ct)
    {
        var gespeichert = await _aufgaben.SperreStandAsync(tx, kennung.Wert, ct);
        await RufeHakenAsync(haken.NachDemSperren, ct);
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var abgewiesen = Aenderungsentscheidung.Entscheide(benutzer, gespeichert, plaetze, null);
        if (abgewiesen is Schreibausgang ausgang)
        {
            return Kommentarschreibung.Ohne(ausgang);
        }

        var kommentar = await _kommentare.HaengeAnAsync(tx, kennung.Wert, benutzer.Id, benutzer.HandelndePersonIdPflicht, text.Text, jetzt, ct);
        await RufeHakenAsync(haken.NachDemEinfuegen, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(kommentar.Id, board, Meldungsart, jetzt, kennung.Wert));
        return new Kommentarschreibung(Schreibausgang.Geschrieben, kommentar, new Aenderungsmeldungen(meldungen));
    }

    private static async Task RufeHakenAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }
}

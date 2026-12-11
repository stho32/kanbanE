using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Loeschung;

public sealed class BoardLoeschen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly Boardloeschzugang _zugang = new(verbindung);
    private readonly BoardRepository _boards = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();

    public async Task<Boardloeschergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterVerwaltungssperreAsync(benutzer, slug,
            (tx, board) => LoescheUnterSperreAsync(tx, board, benutzer, weckrufe, ct), ct);
        foreach (var weckruf in weckrufe)
        {
            await verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Boardloeschergebnis> LoescheUnterSperreAsync(SqlTransaktion tx, Boardarchivstand board,
        AngemeldeterBenutzer benutzer, List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var jetzt = uhr.GetUtcNow();
        // Erst die X-Sperre des UPDATE wartet auf eine Anlage, die schon eine gemeinsame Sperre hält.
        await _boards.LoeschungSetzenAsync(tx, board.Id, benutzer.Id, jetzt, ct);
        var folgen = await _plaetze.ZaehleLoeschfolgenAsync(tx, board.Id, ct);
        var vorher = new { slug = board.Slug, titel = board.Titel, archiviert = board.ArchiviertAm.HasValue };
        var nachher = new { karten = folgen.Karten, nurHier = folgen.NurHier };
        var geloescht = await _ereignisse.BoardGeloeschtAnhaengenAsync(tx, board.Id, benutzer.Id, benutzer.HandelndePersonId, vorher, nachher, jetzt, ct);
        await _ereignisse.AufgabeBoardEntferntAnhaengenAsync(tx, board.Id, benutzer.Id, benutzer.HandelndePersonId, jetzt, ct);

        weckrufe.Add(geloescht);
        weckrufe.AddRange(await _ereignisse.RestboardWeckrufeVormerkenAsync(tx, board.Id, jetzt, ct));
        return new Boardloeschergebnis.Geloescht(board.Id, board.Slug, board.Titel, folgen);
    }
}

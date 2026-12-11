using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Boards.Loeschung;

public sealed class LoeschfolgenLesen(string verbindung)
{
    private readonly Boardloeschzugang _zugang = new(verbindung);
    private readonly PlatzRepository _plaetze = new();

    public Task<Boardloeschergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct) =>
        _zugang.UnterVerwaltungssperreAsync(benutzer, slug, async (tx, board) =>
        {
            var folgen = await _plaetze.ZaehleLoeschfolgenAsync(tx, board.Id, ct);
            return new Boardloeschergebnis.FolgenGelesen(folgen);
        }, ct);
}

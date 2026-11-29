using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Nutzung;

public sealed class BoardAlsBenutztMerken(string verbindung, TimeProvider uhr)
{
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly BoardnutzungRepository _nutzungen = new(verbindung);

    public async Task<Merkergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct = default)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Merkergebnis.BoardNichtSichtbar();
        }

        var jetzt = uhr.GetUtcNow();
        return await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => MerkeAsync(tx, benutzer, board, jetzt, ct), ct), ct);
    }

    private async Task<Merkergebnis> MerkeAsync(SqlTransaktion transaktion, AngemeldeterBenutzer benutzer, SichtbaresBoard board,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        await _nutzungen.MerkeAsync(transaktion, benutzer.Id, board.Id, jetzt, ct);
        return new Merkergebnis.Gemerkt(board.Id);
    }
}

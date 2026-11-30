using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Boards.Info;

public sealed class BoardInfoLesen(string verbindung)
{
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly BoardInfoRepository _info = new(verbindung);

    public async Task<Infostand?> LiesAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        var darfLesen = board is not null && RechteRepository.Darf(benutzer, board, Boardstufe.Eingeladen);
        if (!darfLesen || board is null)
        {
            return null;
        }

        return await _info.LiesAsync(board.Id, ct);
    }

    public async Task<int?> SichtbareBoardIdAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        return board?.Id;
    }
}

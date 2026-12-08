using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Transkripterfassung;

// Der geltende Wert eines Boards für den, der es lesen darf; wer es nicht lesen darf oder ein unbekanntes Board nennt, bekommt dieselbe Antwort „null“ (R00098 K4).
public sealed class BoardTranskriptLesen
{
    private readonly RechteRepository _rechte;
    private readonly TranskriptAuskunft _auskunft;

    public BoardTranskriptLesen(string verbindung) : this(new RechteRepository(verbindung), new TranskriptAuskunft(verbindung)) { }

    internal BoardTranskriptLesen(RechteRepository rechte, TranskriptAuskunft auskunft)
    {
        _rechte = rechte;
        _auskunft = auskunft;
    }

    public async Task<WirksamerTranskriptwert?> LiesAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct = default)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        var darfLesen = board is not null && RechteRepository.Darf(benutzer, board, Boardstufe.Eingeladen);
        if (!darfLesen || board is null)
        {
            return null;
        }

        var werte = await _auskunft.WirksamFuerBoardsAsync([board.Id], ct);
        return werte[board.Id];
    }
}

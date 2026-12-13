using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Termine;

// Die eine Lesestelle der Termine eines Boards (ADR-0084 Entscheidung 4): eine Anweisung, die eine Folge. Für einen Benutzer nur, wenn er das aktive Board sieht; wer es nicht sieht,
// bekommt dieselbe Antwort wie bei einem Board, das es nicht gibt (null).
public sealed class Boardtermine(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);

    public async Task<Terminliste> LiesAsync(int boardId, CancellationToken ct = default)
    {
        var termine = await _sql.MitVerbindungAsync(verbindung, sql => sql.LiesAsync(BoardTerminRepository.ListenAnweisung, [new("@BoardId", boardId)], BoardTerminRepository.LiesZeile, ct), ct);
        return new Terminliste(termine);
    }

    public async Task<Terminliste?> LiesFuerAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct = default)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        var darfLesen = board is not null && RechteRepository.Darf(benutzer, board, Boardstufe.Eingeladen);
        if (!darfLesen)
        {
            return null;
        }

        return await LiesAsync(board!.Id, ct);
    }
}

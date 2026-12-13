using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Anwendungen;

// Die eine Lesestelle der Anwendungen eines Boards (ADR-0083 Entscheidung 4): eine Anweisung, die eine Folge. Für einen Benutzer nur, wenn er das aktive Board sieht; wer es nicht sieht,
// bekommt dieselbe Antwort wie bei einem Board, das es nicht gibt (null). Auch ein Key liest, wo er das Board sieht.
public sealed class Anwendungsbindungen(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);

    public async Task<Anwendungsbindungsliste> LiesAsync(int boardId, CancellationToken ct = default)
    {
        var anwendungen = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(BoardAnwendungRepository.ListenAnweisung, [new("@BoardId", boardId)], BoardAnwendungRepository.LiesZeile, ct), ct);
        return new Anwendungsbindungsliste(anwendungen);
    }

    public async Task<Anwendungsbindungsliste?> LiesFuerAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct = default)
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

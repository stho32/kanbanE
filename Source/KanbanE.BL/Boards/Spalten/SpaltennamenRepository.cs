using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Spalten;

// Der Lesezugang des Topics Boards für die Namen der Spalten eines Boards, auch der entfernten (ADR-0111 Auflösung je Besitzer, ADR-0049): eine Abfrage je Board, gleich für jede Seitengröße.
// Die Id einer Spalte eines anderen Boards steht nie im Ergebnis, denn die Abfrage trägt die BoardId (Angriffsmatrix I0043 C5).
internal sealed class SpaltennamenRepository
{
    private const string LiesNamen = """
        SELECT s.Id, s.Name, CAST(CASE WHEN s.EntferntAm IS NULL THEN 0 ELSE 1 END AS BIT)
          FROM dbo.Spalte s
         WHERE s.BoardId = @BoardId;
        """;

    public async Task<IReadOnlyDictionary<int, Boardspaltenname>> LiesDesBoardsAsync(SqlVerbindung sql, int boardId, CancellationToken ct)
    {
        var spalten = await sql.LiesAsync(LiesNamen, [new("@BoardId", boardId)], leser => new Boardspaltenname(leser.GetInt32(0), leser.GetString(1), leser.GetBoolean(2)), ct);
        return spalten.ToDictionary(spalte => spalte.Id);
    }
}

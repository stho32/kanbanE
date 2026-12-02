namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public sealed class VerwaisteBoards(IEnumerable<VerwaistesBoard> boards)
{
    private readonly VerwaistesBoard[] _boards = boards.ToArray();

    public static VerwaisteBoards Keine { get; } = new([]);

    public int Anzahl => _boards.Length;

    public VerwaistesBoard this[int index] => _boards[index];

    public IEnumerator<VerwaistesBoard> GetEnumerator() => ((IEnumerable<VerwaistesBoard>)_boards).GetEnumerator();
}

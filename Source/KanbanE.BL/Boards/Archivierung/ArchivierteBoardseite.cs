namespace KanbanE.BL.Boards.Archivierung;

public sealed class ArchivierteBoardseite
{
    private readonly ArchiviertesBoard[] _boards;

    internal ArchivierteBoardseite(IEnumerable<ArchiviertesBoard> boards, bool hatWeitere)
    {
        _boards = boards.ToArray();
        HatWeitere = hatWeitere;
    }

    public bool HatWeitere { get; }
    public IEnumerator<ArchiviertesBoard> GetEnumerator() => ((IEnumerable<ArchiviertesBoard>)_boards).GetEnumerator();
}

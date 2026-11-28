namespace KanbanE.BL.Boards.Ansicht;

public sealed class Boardauswahl
{
    private readonly Boardeintrag[] _boards;

    internal Boardauswahl(IEnumerable<Boardeintrag> boards, bool hatWeitere)
    {
        _boards = boards.ToArray();
        HatWeitere = hatWeitere;
    }

    public int Boardanzahl => _boards.Length;

    public bool HatWeitere { get; }

    public Boardeintrag this[int index] => _boards[index];

    public IEnumerator<Boardeintrag> GetEnumerator() => ((IEnumerable<Boardeintrag>)_boards).GetEnumerator();
}

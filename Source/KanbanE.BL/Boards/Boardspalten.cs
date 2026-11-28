namespace KanbanE.BL.Boards;

public sealed class Boardspalten
{
    private readonly Boardspalte[] _spalten;

    internal Boardspalten(IEnumerable<Boardspalte> spalten)
    {
        _spalten = spalten.OrderBy(spalte => spalte.Position).ToArray();
    }

    public int Spaltenanzahl => _spalten.Length;

    public Boardspalte Abschlussspalte => _spalten[^1];

    public IEnumerator<Boardspalte> GetEnumerator() => ((IEnumerable<Boardspalte>)_spalten).GetEnumerator();
}

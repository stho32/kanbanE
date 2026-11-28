namespace KanbanE.BL.Boards.Ansicht;

public sealed class Spaltensichten
{
    private readonly Spaltensicht[] _spalten;

    internal Spaltensichten(IEnumerable<Spaltensicht> spalten)
    {
        _spalten = spalten.ToArray();
    }

    public int Spaltenanzahl => _spalten.Length;

    public Spaltensicht this[int index] => _spalten[index];

    public Spaltensicht Erste => _spalten[0];

    public Spaltensicht Letzte => _spalten[^1];

    public IEnumerator<Spaltensicht> GetEnumerator() => ((IEnumerable<Spaltensicht>)_spalten).GetEnumerator();
}

namespace KanbanE.BL.Boards.Ansicht;

public sealed class Karten
{
    private readonly Karte[] _karten;

    internal Karten(IEnumerable<Karte> karten)
    {
        _karten = karten.ToArray();
    }

    public int Kartenanzahl => _karten.Length;

    public Karte this[int index] => _karten[index];

    public IEnumerator<Karte> GetEnumerator() => ((IEnumerable<Karte>)_karten).GetEnumerator();
}

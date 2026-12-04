namespace KanbanE.BL.Boards.Ansicht;

public sealed class Kartenherkuenfte
{
    private readonly Kartenherkunft[] _herkuenfte;

    internal Kartenherkuenfte(IEnumerable<Kartenherkunft> herkuenfte)
    {
        _herkuenfte = herkuenfte.ToArray();
    }

    public int Herkunftsanzahl => _herkuenfte.Length;

    public IEnumerator<Kartenherkunft> GetEnumerator() => ((IEnumerable<Kartenherkunft>)_herkuenfte).GetEnumerator();
}

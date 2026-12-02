namespace KanbanE.BL.Aufgaben.Lesen;

public sealed class Zustaendigenliste
{
    private readonly Zustaendiger[] _zustaendige;

    internal Zustaendigenliste(IEnumerable<Zustaendiger> zustaendige)
    {
        _zustaendige = zustaendige.ToArray();
    }

    public int Zustaendigenanzahl => _zustaendige.Length;

    public Zustaendiger this[int index] => _zustaendige[index];

    public IEnumerator<Zustaendiger> GetEnumerator() => ((IEnumerable<Zustaendiger>)_zustaendige).GetEnumerator();
}

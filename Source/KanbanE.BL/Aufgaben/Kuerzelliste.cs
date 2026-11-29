namespace KanbanE.BL.Aufgaben;

public sealed class Kuerzelliste
{
    private readonly string[] _kuerzel;

    internal Kuerzelliste(IEnumerable<string> kuerzel)
    {
        _kuerzel = kuerzel.ToArray();
    }

    public int Kuerzelanzahl => _kuerzel.Length;

    public string this[int index] => _kuerzel[index];

    internal IReadOnlyList<string> AlsListe() => _kuerzel;

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_kuerzel).GetEnumerator();
}

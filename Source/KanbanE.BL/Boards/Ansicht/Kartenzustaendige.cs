namespace KanbanE.BL.Boards.Ansicht;

public sealed class Kartenzustaendige
{
    private readonly string[] _kuerzel;

    internal Kartenzustaendige(IEnumerable<string> kuerzel)
    {
        _kuerzel = kuerzel.ToArray();
    }

    public int Kuerzelanzahl => _kuerzel.Length;

    public string this[int index] => _kuerzel[index];

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_kuerzel).GetEnumerator();
}

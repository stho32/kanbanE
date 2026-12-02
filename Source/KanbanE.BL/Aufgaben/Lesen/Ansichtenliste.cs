namespace KanbanE.BL.Aufgaben.Lesen;

public sealed class Ansichtenliste
{
    private readonly string[] _namen;

    private Ansichtenliste(IEnumerable<string> namen)
    {
        _namen = namen.ToArray();
    }

    public int Ansichtenanzahl => _namen.Length;

    public string this[int index] => _namen[index];

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_namen).GetEnumerator();

    internal static Ansichtenliste Rechne() => new(["inhalt", "zeiten", "details", "verlauf"]);
}

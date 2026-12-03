namespace KanbanE.BL.Aufgaben.Kommentare;

// Kommentare einer Seite in Eingangsreihenfolge (aufsteigende Id).
public sealed class Kommentarliste
{
    private readonly Kommentar[] _kommentare;

    public Kommentarliste(IEnumerable<Kommentar> kommentare)
    {
        _kommentare = kommentare.ToArray();
    }

    public int Kommentaranzahl => _kommentare.Length;

    public Kommentar this[int index] => _kommentare[index];

    public IEnumerator<Kommentar> GetEnumerator() => ((IEnumerable<Kommentar>)_kommentare).GetEnumerator();
}

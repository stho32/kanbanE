namespace KanbanE.BL.Anwendungsregister;

public sealed class Anwendungsliste
{
    private readonly Anwendung[] _anwendungen;

    internal Anwendungsliste(IEnumerable<Anwendung> anwendungen) => _anwendungen = anwendungen.ToArray();

    public IEnumerator<Anwendung> GetEnumerator() => ((IEnumerable<Anwendung>)_anwendungen).GetEnumerator();
}

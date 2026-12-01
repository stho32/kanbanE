namespace KanbanE.BL.Klassenvorgabe;

public sealed class Klassenliste
{
    private readonly Klasse[] _klassen;

    internal Klassenliste(IEnumerable<Klasse> klassen)
    {
        _klassen = klassen.ToArray();
    }

    public IEnumerator<Klasse> GetEnumerator() => ((IEnumerable<Klasse>)_klassen).GetEnumerator();
}

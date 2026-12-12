namespace KanbanE.BL.Klassenvorgabe;

public sealed class Klassenliste
{
    private readonly Klasse[] _klassen;

    internal Klassenliste(IEnumerable<Klasse> klassen) : this(klassen, Klassenquelle.Vorgabe) { }

    internal Klassenliste(IEnumerable<Klasse> klassen, Klassenquelle quelle)
    {
        _klassen = klassen.ToArray();
        Quelle = quelle;
    }

    // Woher die Liste kommt; die Quelle steht in der Datenbank als Spalte, nie aus der Zeilenzahl abgeleitet (ADR-0082 N1).
    public Klassenquelle Quelle { get; }

    public int Anzahl => _klassen.Length;

    public IEnumerator<Klasse> GetEnumerator() => ((IEnumerable<Klasse>)_klassen).GetEnumerator();
}

namespace KanbanE.BL.Ereignisse;

public sealed class Benutzerverlaufszeilen
{
    private readonly Benutzerverlaufszeile[] _zeilen;

    public Benutzerverlaufszeilen(IEnumerable<Benutzerverlaufszeile> zeilen, long gelieferteZeilen, long abfragen)
    {
        _zeilen = zeilen.ToArray();
        GelieferteZeilen = gelieferteZeilen;
        Abfragen = abfragen;
    }

    public int Zeilenanzahl => _zeilen.Length;

    public long GelieferteZeilen { get; }

    public long Abfragen { get; }

    public IEnumerator<Benutzerverlaufszeile> GetEnumerator() => ((IEnumerable<Benutzerverlaufszeile>)_zeilen).GetEnumerator();
}

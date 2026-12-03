namespace KanbanE.BL.Aufgaben.Lesen;

// Herkünfte einer Aufgabe mit dem heutigen Kürzel der Anwendung, binär nach Kürzel, dann Verweis (R00047, B0538).
public sealed class Herkunftsliste
{
    private readonly Herkunftseintrag[] _eintraege;

    internal Herkunftsliste(IEnumerable<Herkunftseintrag> eintraege)
    {
        _eintraege = eintraege.ToArray();
    }

    public int Herkunftsanzahl => _eintraege.Length;

    public IEnumerator<Herkunftseintrag> GetEnumerator() => ((IEnumerable<Herkunftseintrag>)_eintraege).GetEnumerator();
}

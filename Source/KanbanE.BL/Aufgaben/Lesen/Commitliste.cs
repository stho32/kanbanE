namespace KanbanE.BL.Aufgaben.Lesen;

// Commit-Verweise einer Aufgabe in der Reihenfolge der Aufnahme (Nr), nie nach Hash (R00138, B1405).
public sealed class Commitliste
{
    private readonly Commiteintrag[] _eintraege;

    internal Commitliste(IEnumerable<Commiteintrag> eintraege)
    {
        _eintraege = eintraege.ToArray();
    }

    public int Commitanzahl => _eintraege.Length;

    public IEnumerator<Commiteintrag> GetEnumerator() => ((IEnumerable<Commiteintrag>)_eintraege).GetEnumerator();
}

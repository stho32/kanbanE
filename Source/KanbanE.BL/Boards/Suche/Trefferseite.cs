namespace KanbanE.BL.Boards.Suche;

internal sealed class Trefferseite(IReadOnlyList<Boardtreffer> geleseneZeilen, int proSeite)
{
    private readonly Boardtreffer[] _treffer = geleseneZeilen.Take(proSeite).ToArray();

    public long GelieferteZeilen { get; } = geleseneZeilen.Count;

    public bool HatWeitere { get; } = geleseneZeilen.Count > proSeite;

    public IEnumerator<Boardtreffer> GetEnumerator() => ((IEnumerable<Boardtreffer>)_treffer).GetEnumerator();
}

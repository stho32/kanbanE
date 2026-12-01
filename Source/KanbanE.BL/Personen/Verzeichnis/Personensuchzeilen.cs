namespace KanbanE.BL.Personen.Verzeichnis;

public sealed class Personensuchzeilen(IEnumerable<Personentreffer> treffer, Lesezaehlung lesezaehlung)
{
    private readonly Personentreffer[] _treffer = treffer.ToArray();

    public Lesezaehlung Lesezaehlung { get; } = lesezaehlung;

    public int Trefferanzahl => _treffer.Length;

    public Personentreffer this[int index] => _treffer[index];

    public IEnumerator<Personentreffer> GetEnumerator() => ((IEnumerable<Personentreffer>)_treffer).GetEnumerator();
}

using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public sealed class Rechteliste
{
    private readonly Rechteintrag[] _eintraege;

    internal Rechteliste(IEnumerable<Rechteintrag> eintraege, Lesemass lesemass)
    {
        _eintraege = Rechteordnung.Ordne(eintraege);
        Lesemass = lesemass;
    }

    public Lesemass Lesemass { get; }

    public int Eintragsanzahl => _eintraege.Length;

    public Rechteintrag this[int index] => _eintraege[index];

    public IEnumerator<Rechteintrag> GetEnumerator() => ((IEnumerable<Rechteintrag>)_eintraege).GetEnumerator();
}

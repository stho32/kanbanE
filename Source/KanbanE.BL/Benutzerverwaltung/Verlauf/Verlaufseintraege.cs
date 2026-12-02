using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung.Verlauf;

public sealed class Verlaufseintraege
{
    private readonly Verlaufseintrag[] _eintraege;

    public Verlaufseintraege(IEnumerable<Verlaufseintrag> eintraege, Lesemass lesemass)
    {
        _eintraege = eintraege.ToArray();
        Lesemass = lesemass;
    }

    public int Eintragsanzahl => _eintraege.Length;

    public Lesemass Lesemass { get; }

    public Verlaufseintrag this[int index] => _eintraege[index];

    public IEnumerator<Verlaufseintrag> GetEnumerator() => ((IEnumerable<Verlaufseintrag>)_eintraege).GetEnumerator();
}

using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung;

public sealed class Benutzerliste(IEnumerable<Benutzereintrag> eintraege, int gesamt, Lesemass lesemass)
{
    private readonly Benutzereintrag[] _eintraege = eintraege.ToArray();

    public int Gesamt { get; } = gesamt;

    public Lesemass Lesemass { get; } = lesemass;

    public int Eintragsanzahl => _eintraege.Length;

    public Benutzereintrag this[int index] => _eintraege[index];

    public IEnumerator<Benutzereintrag> GetEnumerator() => ((IEnumerable<Benutzereintrag>)_eintraege).GetEnumerator();
}

using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung;

public sealed class Benutzertreffer(IEnumerable<Suchzeile> treffer, Lesemass lesemass)
{
    private readonly Suchzeile[] _treffer = treffer.ToArray();

    public Lesemass Lesemass { get; } = lesemass;

    public int Trefferanzahl => _treffer.Length;

    public Suchzeile this[int index] => _treffer[index];

    public IEnumerator<Suchzeile> GetEnumerator() => ((IEnumerable<Suchzeile>)_treffer).GetEnumerator();
}

namespace KanbanE.BL.Benutzer.Verzeichnis;

public sealed class Benutzersuchzeilen(IEnumerable<Suchzeile> zeilen, Lesemass lesemass)
{
    private readonly Suchzeile[] _zeilen = zeilen.ToArray();

    public Lesemass Lesemass { get; } = lesemass;

    public int Zeilenanzahl => _zeilen.Length;

    public Suchzeile this[int index] => _zeilen[index];

    public IEnumerator<Suchzeile> GetEnumerator() => ((IEnumerable<Suchzeile>)_zeilen).GetEnumerator();
}

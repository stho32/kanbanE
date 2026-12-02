using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Boards.Rechte;

public sealed class Rechtzeilen(IEnumerable<Rechtzeile> zeilen, Lesemass lesemass)
{
    private readonly Rechtzeile[] _zeilen = zeilen.ToArray();

    public Lesemass Lesemass { get; } = lesemass;

    public int Zeilenanzahl => _zeilen.Length;

    public Rechtzeile this[int index] => _zeilen[index];

    public IEnumerator<Rechtzeile> GetEnumerator() => ((IEnumerable<Rechtzeile>)_zeilen).GetEnumerator();
}

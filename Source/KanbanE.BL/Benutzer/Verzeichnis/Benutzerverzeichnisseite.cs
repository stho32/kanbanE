namespace KanbanE.BL.Benutzer.Verzeichnis;

public sealed class Benutzerverzeichnisseite(IEnumerable<Verzeichniszeile> zeilen, int gesamt, Lesemass lesemass)
{
    private readonly Verzeichniszeile[] _zeilen = zeilen.ToArray();

    public int Gesamt { get; } = gesamt;

    public Lesemass Lesemass { get; } = lesemass;

    public int Zeilenanzahl => _zeilen.Length;

    public Verzeichniszeile this[int index] => _zeilen[index];

    public IEnumerator<Verzeichniszeile> GetEnumerator() => ((IEnumerable<Verzeichniszeile>)_zeilen).GetEnumerator();
}

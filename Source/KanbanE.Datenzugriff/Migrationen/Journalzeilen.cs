namespace KanbanE.Datenzugriff.Migrationen;

public sealed class Journalzeilen
{
    private readonly Journalzeile[] _zeilen;

    public Journalzeilen(IEnumerable<Journalzeile> zeilen)
    {
        _zeilen = zeilen.ToArray();
    }

    public int Anzahl => _zeilen.Length;

    public Journalzeile this[int index] => _zeilen[index];

    public IEnumerator<Journalzeile> GetEnumerator()
    {
        foreach (var zeile in _zeilen)
        {
            yield return zeile;
        }
    }
}

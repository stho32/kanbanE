namespace KanbanE.BL.Personen.Verzeichnis;

// Die Kennungen der Zeilen (je Zeile eine, gleiche Reihenfolge) bleiben in der Schicht: sie dienen nur dem Nachschlagen weiterer Angaben zur Seite
// und stehen in keiner Antwort.
public sealed class Personenseite(IEnumerable<Personenzeile> zeilen, IEnumerable<int> personIds, int gesamt, Lesezaehlung lesezaehlung)
{
    private readonly Personenzeile[] _zeilen = zeilen.ToArray();
    private readonly int[] _personIds = personIds.ToArray();

    public int Gesamt { get; } = gesamt;

    public Lesezaehlung Lesezaehlung { get; } = lesezaehlung;

    public int Zeilenanzahl => _zeilen.Length;

    public IReadOnlyList<int> PersonIds => _personIds;

    public Personenzeile this[int index] => _zeilen[index];

    public IEnumerator<Personenzeile> GetEnumerator() => ((IEnumerable<Personenzeile>)_zeilen).GetEnumerator();
}

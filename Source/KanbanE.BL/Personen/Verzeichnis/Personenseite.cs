namespace KanbanE.BL.Personen.Verzeichnis;

public sealed class Personenseite(IEnumerable<Personenzeile> zeilen, int gesamt, Lesezaehlung lesezaehlung)
{
    private readonly Personenzeile[] _zeilen = zeilen.ToArray();

    public int Gesamt { get; } = gesamt;

    public Lesezaehlung Lesezaehlung { get; } = lesezaehlung;

    public int Zeilenanzahl => _zeilen.Length;

    public Personenzeile this[int index] => _zeilen[index];

    public IEnumerator<Personenzeile> GetEnumerator() => ((IEnumerable<Personenzeile>)_zeilen).GetEnumerator();
}

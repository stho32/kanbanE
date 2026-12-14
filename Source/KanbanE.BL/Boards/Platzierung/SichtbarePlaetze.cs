namespace KanbanE.BL.Boards.Platzierung;

public sealed class SichtbarePlaetze
{
    private readonly SichtbarerPlatz[] _plaetze;

    internal SichtbarePlaetze(IEnumerable<SichtbarerPlatz> plaetze, bool istVerwaist = false)
    {
        _plaetze = plaetze.ToArray();
        IstVerwaist = istVerwaist;
    }

    public int Platzanzahl => _plaetze.Length;

    // Die Aufgabe gibt es, aber keine Platzzeile — auch keine auf einem gelöschten oder archivierten Board. Nur für den Superadmin gelesen (PO #93, Zeile 517).
    public bool IstVerwaist { get; }

    // Die eine Frage „sieht der Aufrufer die Aufgabe“ für Lesen und Schreiben: sie liegt auf einem Board, das er sieht (nie auf einem gelöschten oder archivierten),
    // oder sie ist für den Superadmin verwaist. Wer keine Aufgabe sieht, bekommt dieselbe Antwort wie für eine, die es nicht gibt.
    public bool SiehtDieAufgabe => Platzanzahl > 0 || IstVerwaist;

    public SichtbarerPlatz this[int index] => _plaetze[index];

    public IEnumerator<SichtbarerPlatz> GetEnumerator() => ((IEnumerable<SichtbarerPlatz>)_plaetze).GetEnumerator();
}

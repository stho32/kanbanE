namespace KanbanE.BL.Boards.Platzierung;

public sealed class SichtbarePlaetze
{
    private readonly SichtbarerPlatz[] _plaetze;

    internal SichtbarePlaetze(IEnumerable<SichtbarerPlatz> plaetze, bool istEigeneOhneBoard = false)
    {
        _plaetze = plaetze.ToArray();
        IstEigeneOhneBoard = istEigeneOhneBoard;
    }

    public int Platzanzahl => _plaetze.Length;

    // Die Aufgabe ist ohne Board (auf keinem nicht gelöschten Board) und für den Aufrufer sichtbar: er ist Superadmin oder ihr Anleger, bei nur gelöschten Boards mit verbliebenem Recht
    // auf einem davon (ADR-0123 Nachtrag, Angriffsmatrix I0128 Q1 = B). Eine Aufgabe nur auf einem archivierten Board ist nie ohne Board.
    public bool IstEigeneOhneBoard { get; }

    // Die eine Frage „sieht der Aufrufer die Aufgabe“ für Lesen und Schreiben: sie liegt auf einem Board, das er sieht (nie auf einem gelöschten oder archivierten),
    // oder sie ist ohne Board und gehört dem Aufrufer (oder er ist Superadmin). Wer keine Aufgabe sieht, bekommt dieselbe Antwort wie für eine, die es nicht gibt.
    public bool SiehtDieAufgabe => Platzanzahl > 0 || IstEigeneOhneBoard;

    public SichtbarerPlatz this[int index] => _plaetze[index];

    public IEnumerator<SichtbarerPlatz> GetEnumerator() => ((IEnumerable<SichtbarerPlatz>)_plaetze).GetEnumerator();
}

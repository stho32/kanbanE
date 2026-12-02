namespace KanbanE.BL.Boards.Platzierung;

public sealed class SichtbarePlaetze
{
    private readonly SichtbarerPlatz[] _plaetze;

    internal SichtbarePlaetze(IEnumerable<SichtbarerPlatz> plaetze)
    {
        _plaetze = plaetze.ToArray();
    }

    public int Platzanzahl => _plaetze.Length;

    public SichtbarerPlatz this[int index] => _plaetze[index];

    public IEnumerator<SichtbarerPlatz> GetEnumerator() => ((IEnumerable<SichtbarerPlatz>)_plaetze).GetEnumerator();
}

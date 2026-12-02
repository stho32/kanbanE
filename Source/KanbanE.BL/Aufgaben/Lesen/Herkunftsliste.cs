using KanbanE.BL.Aufgaben.Aufgabenherkunft;

namespace KanbanE.BL.Aufgaben.Lesen;

// Herkünfte einer Aufgabe mit dem heutigen Kürzel der Anwendung, binär nach Kürzel, dann Verweis (R00047, B0538).
public sealed class Herkunftsliste
{
    private readonly Aufgabenherkunftsangabe[] _angaben;

    internal Herkunftsliste(IEnumerable<Aufgabenherkunftsangabe> angaben)
    {
        _angaben = angaben.ToArray();
    }

    public int Herkunftsanzahl => _angaben.Length;

    public IEnumerator<Aufgabenherkunftsangabe> GetEnumerator() => ((IEnumerable<Aufgabenherkunftsangabe>)_angaben).GetEnumerator();
}

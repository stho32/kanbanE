using System.Collections;

namespace KanbanE.BL.Boards.Termine;

// Die Termine eines Boards in der einen Folge Datum, Name (binär), Id; leer ist eine Liste, nie null.
public sealed class Terminliste(IEnumerable<Termin> termine) : IEnumerable<Termin>
{
    private readonly Termin[] _termine = termine.ToArray();

    public int Anzahl => _termine.Length;

    public IEnumerator<Termin> GetEnumerator() => ((IEnumerable<Termin>)_termine).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

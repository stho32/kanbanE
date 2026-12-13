using System.Collections;

namespace KanbanE.BL.Boards.Anwendungen;

// Die Anwendungen eines Boards in der einen Folge nach Kürzel (binär); leer ist eine Liste, nie null.
public sealed class Anwendungsbindungsliste(IEnumerable<GebundeneAnwendung> anwendungen) : IEnumerable<GebundeneAnwendung>
{
    private readonly GebundeneAnwendung[] _anwendungen = anwendungen.ToArray();

    public int Anzahl => _anwendungen.Length;

    public IEnumerator<GebundeneAnwendung> GetEnumerator() => ((IEnumerable<GebundeneAnwendung>)_anwendungen).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

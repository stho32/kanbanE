using System.Collections.Concurrent;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BrowserEreignisse<T>
{
    private readonly ConcurrentQueue<T> _eintraege = new();

    internal void Erfasse(T eintrag) => _eintraege.Enqueue(eintrag);

    internal T[] Momentaufnahme() => _eintraege.ToArray();
}

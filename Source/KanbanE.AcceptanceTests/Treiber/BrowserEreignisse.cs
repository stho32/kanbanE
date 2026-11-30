namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BrowserEreignisse<T>
{
    private readonly List<T> _eintraege = [];

    internal void Erfasse(T eintrag) => _eintraege.Add(eintrag);

    internal IReadOnlyList<T> Lies() => _eintraege;
}

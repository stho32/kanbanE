using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Fortschritt;

public abstract record Fortschrittsergebnis
{
    private Fortschrittsergebnis() { }

    public sealed record Gesetzt(Fortschrittsbild Bild) : Fortschrittsergebnis;
    public sealed record Geloescht : Fortschrittsergebnis;
    public sealed record Unveraendert(Fortschrittsbild? Bild) : Fortschrittsergebnis;
    public sealed record NichtGefunden : Fortschrittsergebnis;
    public sealed record OhneBearbeitungsrecht : Fortschrittsergebnis;
}

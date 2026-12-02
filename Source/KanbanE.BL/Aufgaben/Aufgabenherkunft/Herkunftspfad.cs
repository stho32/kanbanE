namespace KanbanE.BL.Aufgaben.Aufgabenherkunft;

public abstract record Herkunftspfad
{
    private Herkunftspfad() { }

    // Kein Weg dieser Form (Punktsegment, zu viele oder zu wenige Segmente): wie eine unbekannte Adresse.
    public sealed record KeinWeg : Herkunftspfad;

    // Element null: nicht streng dekodierbar (herkunft.ungueltig).
    public sealed record Weg(string Kennung, string? Element) : Herkunftspfad;
}

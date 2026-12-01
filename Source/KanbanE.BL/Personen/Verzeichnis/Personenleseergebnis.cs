namespace KanbanE.BL.Personen.Verzeichnis;

public abstract record Personenleseergebnis
{
    public sealed record Gelesen(Personenseite Seite, Personenlistenform Form) : Personenleseergebnis;
    public sealed record Abgewiesen(Personenlistenformgrund Grund) : Personenleseergebnis;
}

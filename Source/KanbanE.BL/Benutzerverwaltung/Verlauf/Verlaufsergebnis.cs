namespace KanbanE.BL.Benutzerverwaltung.Verlauf;

public abstract record Verlaufsergebnis
{
    public sealed record Gelesen(Verlaufseintraege Eintraege) : Verlaufsergebnis;
    public sealed record OhneVerwaltungsrecht : Verlaufsergebnis;
    public sealed record LimitUngueltig : Verlaufsergebnis;
    public sealed record Unbekannt : Verlaufsergebnis;
}

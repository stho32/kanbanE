namespace KanbanE.BL.Vorlieben;

// Der vollständige Satz der Vorlieben eines Benutzers. Ohne Zeile gilt die Vorgabe.
public sealed record Anzeigevorlieben(Thema Thema, bool Tastenkuerzel = true)
{
    public static Anzeigevorlieben Vorgabe { get; } = new(Thema.System);
}

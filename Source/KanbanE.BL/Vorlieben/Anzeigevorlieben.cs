namespace KanbanE.BL.Vorlieben;

// Der vollständige Satz der Vorlieben eines Benutzers; heute nur das Thema. Ohne Zeile gilt die Vorgabe.
public sealed record Anzeigevorlieben(Thema Thema)
{
    public static Anzeigevorlieben Vorgabe { get; } = new(Thema.System);
}

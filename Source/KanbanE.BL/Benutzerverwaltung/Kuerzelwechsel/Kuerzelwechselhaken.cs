namespace KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;

// Haltepunkt zwischen Prüfung und Schreiben für Wettlaufproben (Angriffsmatrix I0199 F4–F6).
internal sealed record Kuerzelwechselhaken(Func<Task> VorDemSchreiben)
{
    public static Kuerzelwechselhaken Keiner { get; } = new(() => Task.CompletedTask);
}

namespace KanbanE.BL.Benutzerverwaltung.Loeschen;

// Haltepunkt nach jedem Schritt für Wettlauf- und Rollback-Proben.
internal sealed record Loeschhaken(Func<Loeschschritt, Task> NachDemSchritt)
{
    public static Loeschhaken Keiner { get; } = new(_ => Task.CompletedTask);
}

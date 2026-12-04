namespace KanbanE.BL.Benutzerverwaltung.Zustandswechsel;

// Haltepunkt nach dem Sperren der Person, vor jeder Entscheidung: für Wettlaufproben gegen das Löschen eines Benutzers (Angriffsmatrix I0134 W3).
internal sealed record Zustandshaken(Func<Task> NachDemSperren)
{
    public static Zustandshaken Keiner { get; } = new(() => Task.CompletedTask);
}

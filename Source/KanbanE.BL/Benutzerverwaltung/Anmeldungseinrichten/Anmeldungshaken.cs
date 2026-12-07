namespace KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;

// Haltepunkte für Wettlaufproben (Angriffsmatrix I0206 W1–W6): zwischen Vorprüfung und Transaktion, und nach dem Sperren der Person vor ihrer Entscheidung.
internal sealed record Anmeldungshaken(Func<Task> NachDerVorpruefung, Func<Task> NachDemSperren)
{
    public static Anmeldungshaken Keiner { get; } = new(() => Task.CompletedTask, () => Task.CompletedTask);
}

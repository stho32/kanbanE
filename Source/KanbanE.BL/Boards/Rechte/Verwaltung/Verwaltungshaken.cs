namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Haltepunkte für Wettlauf-Proben: zwischen Vorprüfung und Sperre, zwischen Schreiben der Zeile und dem Ereignis.
internal sealed record Verwaltungshaken(Func<Task> NachDerVorpruefung, Func<Task> NachDemSchreiben)
{
    public static Verwaltungshaken Keine { get; } = new(() => Task.CompletedTask, () => Task.CompletedTask);
}

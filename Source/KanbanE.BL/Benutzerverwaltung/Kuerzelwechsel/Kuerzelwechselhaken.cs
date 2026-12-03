namespace KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;

// Haltepunkte für Wettlaufproben: VorDemSchreiben zwischen Prüfung und Schreiben (Angriffsmatrix I0199 F4–F6),
// VorDemZaehlen zwischen den Vorprüfungen und der Zählung der Folgen (Zählung ohne Schreibsperre).
internal sealed record Kuerzelwechselhaken(Func<Task> VorDemSchreiben, Func<Task>? VorDemZaehlen = null)
{
    public static Kuerzelwechselhaken Keiner { get; } = new(() => Task.CompletedTask);

    public Task WarteVorDemZaehlenAsync() => VorDemZaehlen?.Invoke() ?? Task.CompletedTask;
}

namespace KanbanE.BL.Aufgaben.Reservierung;

// Nur für Tests: Prüfen-dann-Handeln wird deterministisch über Haken zwischen den Schritten geprüft, nicht über Threads.
internal sealed record Reservierungshaken(
    Func<CancellationToken, Task>? NachDemUpdate = null,
    Func<CancellationToken, Task>? NachDemGesperrtenLesen = null,
    Func<CancellationToken, Task>? VorDemCommit = null,
    Func<CancellationToken, Task>? VorDemVersuch = null)
{
    public static readonly Reservierungshaken Keine = new();
}

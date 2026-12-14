namespace KanbanE.BL.Aufgaben.Commits;

// Nur für Tests: Prüfen-dann-Handeln wird deterministisch über Haken zwischen den Schritten geprüft, nicht über Threads.
internal sealed record Commitshaken(
    Func<CancellationToken, Task>? NachDerAufloesung = null,
    Func<CancellationToken, Task>? NachDerErstenAnwendungssperre = null,
    Func<CancellationToken, Task>? NachDemLesenDesBestands = null,
    Func<CancellationToken, Task>? VorDerHistorie = null)
{
    public static readonly Commitshaken Keine = new();
}

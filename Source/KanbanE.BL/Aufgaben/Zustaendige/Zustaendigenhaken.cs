namespace KanbanE.BL.Aufgaben.Zustaendige;

// Nur für Tests: Prüfen-dann-Handeln wird deterministisch über Haken zwischen den Schritten geprüft, nicht über Threads.
internal sealed record Zustaendigenhaken(
    Func<CancellationToken, Task>? NachDerSperre = null,
    Func<CancellationToken, Task>? NachDerAufloesung = null,
    Func<CancellationToken, Task>? VorDemSchreiben = null)
{
    public static readonly Zustaendigenhaken Keine = new();
}

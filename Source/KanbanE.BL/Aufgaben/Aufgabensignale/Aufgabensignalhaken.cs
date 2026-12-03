namespace KanbanE.BL.Aufgaben.Aufgabensignale;

// Nur für Tests: Prüfen-dann-Handeln wird deterministisch über Haken zwischen den Schritten geprüft, nicht über Threads.
internal sealed record Aufgabensignalhaken(Func<CancellationToken, Task>? NachDerAufloesung = null, Func<CancellationToken, Task>? VorDemSchreiben = null)
{
    public static readonly Aufgabensignalhaken Keine = new();
}

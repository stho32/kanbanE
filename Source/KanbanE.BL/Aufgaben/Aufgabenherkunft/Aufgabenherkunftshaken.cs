namespace KanbanE.BL.Aufgaben.Aufgabenherkunft;

// Nur für Tests: Prüfen-dann-Handeln wird deterministisch über Haken zwischen den Schritten geprüft, nicht über Threads.
internal sealed record Aufgabenherkunftshaken(Func<CancellationToken, Task>? NachDerAufloesung = null, Func<CancellationToken, Task>? VorDemSchreiben = null)
{
    public static readonly Aufgabenherkunftshaken Keine = new();
}

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Nur für Tests: Prüfen-dann-Handeln wird deterministisch über Haken zwischen den Schritten geprüft, nicht über Threads.
internal sealed record Teilaufgabenhaken(Func<CancellationToken, Task>? NachDemSperren = null, Func<CancellationToken, Task>? VorDemSchreiben = null,
    Func<CancellationToken, Task>? NachDemSchreiben = null, Func<CancellationToken, Task>? NachDemErstenEreignis = null,
    Func<CancellationToken, Task>? NachJederEinfuegung = null)
{
    public static readonly Teilaufgabenhaken Keine = new();
}

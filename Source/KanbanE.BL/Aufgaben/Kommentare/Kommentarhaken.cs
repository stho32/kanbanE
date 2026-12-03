namespace KanbanE.BL.Aufgaben.Kommentare;

// Nur für Tests: Prüfen-dann-Handeln und Abbruch nach dem Einfügen werden deterministisch über Haken geprüft, nicht über Threads.
internal sealed record Kommentarhaken(Func<CancellationToken, Task>? NachDemSperren = null, Func<CancellationToken, Task>? NachDemEinfuegen = null)
{
    public static readonly Kommentarhaken Keine = new();
}

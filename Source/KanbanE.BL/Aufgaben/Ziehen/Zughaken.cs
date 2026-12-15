namespace KanbanE.BL.Aufgaben.Ziehen;

// Nur für Tests: Prüfen-dann-Handeln wird deterministisch über Haken zwischen den Schritten geprüft, nicht über Threads. Ein Haken, der wirft, bricht den Zug ab und rollt ihn zurück.
internal sealed record Zughaken(
    Func<CancellationToken, Task>? VorDerBoardsperre = null,
    Func<CancellationToken, Task>? NachDerBoardsperre = null,
    Func<CancellationToken, Task>? NachDemVorfilter = null,
    Func<int, CancellationToken, Task>? NachDerAufgabensperre = null,
    Func<CancellationToken, Task>? NachDenZustaendigen = null,
    Func<CancellationToken, Task>? NachDemPlatz = null,
    Func<CancellationToken, Task>? NachDerHistorie = null,
    Func<CancellationToken, Task>? VorDemCommit = null)
{
    public static readonly Zughaken Keine = new();

    public static async Task RufeAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }
}

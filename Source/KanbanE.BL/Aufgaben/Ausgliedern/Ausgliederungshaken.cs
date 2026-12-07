namespace KanbanE.BL.Aufgaben.Ausgliedern;

// Nur für Tests: Abbruch und Wettlauf werden deterministisch an den Nahtstellen der Transaktion geprüft (Angriffsmatrix I0229 S2, S9), nicht über Threads.
internal sealed record Ausgliederungshaken(Func<CancellationToken, Task>? NachDerPruefung = null, Func<CancellationToken, Task>? NachDemAnlegen = null,
    Func<CancellationToken, Task>? NachDemEntfernen = null, Func<CancellationToken, Task>? NachDerSpur = null, Func<CancellationToken, Task>? NachDerNummer = null)
{
    public static readonly Ausgliederungshaken Keine = new();
}

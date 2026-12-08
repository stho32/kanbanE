namespace KanbanE.BL.Instanz;

internal interface IEinrichtungsstand
{
    bool IstAbschlussGemerkt { get; }

    Task<Einrichtungsschritt> LiesAsync(CancellationToken ct);
}

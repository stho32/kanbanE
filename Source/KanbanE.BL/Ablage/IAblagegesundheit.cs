namespace KanbanE.BL.Ablage;

internal interface IAblagegesundheit
{
    Task<Ablagegesundheit> GesundheitAsync(CancellationToken ct);
}

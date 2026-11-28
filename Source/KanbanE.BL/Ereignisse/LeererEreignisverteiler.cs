namespace KanbanE.BL.Ereignisse;

public sealed class LeererEreignisverteiler : IEreignisverteiler
{
    public Task MeldenAsync(GeschriebenesEreignis ereignis) => Task.CompletedTask;
}

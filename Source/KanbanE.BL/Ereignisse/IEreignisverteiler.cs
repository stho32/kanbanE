namespace KanbanE.BL.Ereignisse;

public interface IEreignisverteiler
{
    Task MeldenAsync(GeschriebenesEreignis ereignis);
}

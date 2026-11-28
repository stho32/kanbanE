namespace KanbanE.BL.Start;

public sealed class Startvoraussetzungen(IPortprobe portprobe)
{
    public void Pruefe(string adresse, int port)
    {
        portprobe.Pruefe(adresse, port);
    }
}

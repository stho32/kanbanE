namespace KanbanE.BL.Start;

public sealed class Startvoraussetzungen(IPortprobe portprobe)
{
    public void Pruefe(Konfiguration.Konfiguration konfiguration)
    {
        portprobe.Pruefe(konfiguration.Adresse, konfiguration.Port);
    }
}

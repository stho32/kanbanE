using KanbanE.BL.Start;

namespace KanbanE.BL.Protokoll;

public static class Protokollordner
{
    public static void Sicherstellen(string ordner)
    {
        try
        {
            Directory.CreateDirectory(ordner);
            SchreibeProbe(ordner);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"Konfiguration: der Schlüssel log-ordner ({ordner}) lässt sich nicht anlegen oder beschreiben.", fehler);
        }
    }

    private static void SchreibeProbe(string ordner)
    {
        var probe = Path.Combine(ordner, $".schreibprobe-{Guid.NewGuid():N}");
        File.WriteAllText(probe, "probe");
        File.Delete(probe);
    }
}

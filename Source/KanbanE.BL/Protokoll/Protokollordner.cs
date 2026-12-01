using KanbanE.BL.Start;

namespace KanbanE.BL.Protokoll;

internal static class Protokollordner
{
    private const string Dateiname = "kanbanE-";

    public static string Tagesdatei(string ordner, DateTime jetzt)
    {
        return Path.Combine(ordner, $"{Dateiname}{jetzt:yyyyMMdd}.json");
    }

    public static string Dateimuster(string ordner)
    {
        return Path.Combine(ordner, $"{Dateiname}.json");
    }

    // Geprüft wird der Ordner (neue Dateien) und das Ziel, in das Serilog heute schreibt: Steht dort schon etwas, muss es beschreibbar sein.
    public static void Sicherstellen(string ordner)
    {
        try
        {
            LegeFehlendenOrdnerAn(ordner);
            SchreibeProbe(ordner);
            var tagesdatei = Tagesdatei(ordner, DateTime.Now);
            var zielBesteht = File.Exists(tagesdatei) || Directory.Exists(tagesdatei);
            if (zielBesteht)
            {
                PruefeVorhandenesZiel(tagesdatei);
            }
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"Konfiguration: der Schlüssel log-ordner ({ordner}) lässt sich nicht anlegen oder beschreiben.", fehler);
        }
    }

    private static void LegeFehlendenOrdnerAn(string ordner)
    {
        if (OperatingSystem.IsLinux())
        {
            const UnixFileMode besitzerUndGruppe =
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                UnixFileMode.GroupRead | UnixFileMode.GroupExecute;
            Directory.CreateDirectory(ordner, besitzerUndGruppe);
            return;
        }

        Directory.CreateDirectory(ordner);
    }

    private static void PruefeVorhandenesZiel(string tagesdatei)
    {
        using var datei = new FileStream(tagesdatei, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
    }

    private static void SchreibeProbe(string ordner)
    {
        var probe = Path.Combine(ordner, $".schreibprobe-{Guid.NewGuid():N}");
        File.WriteAllText(probe, "probe");
        File.Delete(probe);
    }
}

using KanbanE.BL.Konfiguration;
using KanbanE.BL.Start;

namespace KanbanE.Web.Start;

internal sealed record Startkonfiguration(string Pfad, Konfiguration Werte)
{
    public static Startkonfiguration Lies(string[] args)
    {
        try
        {
            var datei = new Konfigurationsdatei().Ermittle(args);
            var quelle = new ConfigurationBuilder()
                .AddJsonFile(datei, optional: false)
                .AddEnvironmentVariables("KANBANE_")
                .AddCommandLine(args)
                .Build();
            return new Startkonfiguration(datei, new KonfigurationLeser().Lies(quelle, datei));
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException or InvalidDataException or FormatException or ArgumentException)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, "Konfiguration: Datei oder Startargumente fehlen, sind nicht lesbar oder ungültig.", fehler);
        }
    }
}

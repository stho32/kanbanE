using KanbanE.BL.Konfiguration;
using Serilog;
using Serilog.Debugging;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.Protokoll;

public static class Protokollaufbau
{
    public static Logger BaueStartlogger()
    {
        return new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console(new Protokollzeilenformat())
            .CreateLogger();
    }

    public static Logger Baue(Protokolleinstellungen einstellungen)
    {
        Protokollordner.Sicherstellen(einstellungen.Ordner);
        SelfLog.Enable(Console.Error);
        var format = new Protokollzeilenformat();
        var dateiname = Protokollordner.Dateimuster(einstellungen.Ordner);
        return new LoggerConfiguration()
            .MinimumLevel.Is(Mindeststufe(einstellungen.Stufe))
            .Enrich.FromLogContext()
            .WriteTo.Console(format)
            .WriteTo.File(format, dateiname, rollingInterval: RollingInterval.Day)
            .CreateLogger();
    }

    private static LogEventLevel Mindeststufe(Protokollstufe stufe)
    {
        return stufe switch
        {
            Protokollstufe.Debug => LogEventLevel.Debug,
            Protokollstufe.Information => LogEventLevel.Information,
            Protokollstufe.Warning => LogEventLevel.Warning,
            Protokollstufe.Error => LogEventLevel.Error,
            _ => throw new ArgumentOutOfRangeException(nameof(stufe), stufe, "Unbekannte Protokollstufe.")
        };
    }
}

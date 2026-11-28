using Microsoft.Extensions.Configuration;

namespace KanbanE.Host.Konfiguration;

public static class Konfigurationsdatei
{
    public static string Ermittle(string[] argumente)
    {
        var ausArgumenten = new ConfigurationBuilder().AddCommandLine(argumente).Build()["konfiguration"];
        if (!string.IsNullOrWhiteSpace(ausArgumenten))
        {
            return Path.GetFullPath(ausArgumenten);
        }

        return Path.Combine(AppContext.BaseDirectory, "kanbanE.json");
    }
}

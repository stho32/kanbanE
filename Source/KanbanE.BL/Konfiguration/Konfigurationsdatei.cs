using Microsoft.Extensions.Configuration;

namespace KanbanE.BL.Konfiguration;

public sealed class Konfigurationsdatei : IKonfigurationsdatei
{
    public string Ermittle(string[] argumente)
    {
        var ausArgumenten = new ConfigurationBuilder().AddCommandLine(argumente).Build()["konfiguration"];
        if (!string.IsNullOrWhiteSpace(ausArgumenten))
        {
            return Path.GetFullPath(ausArgumenten);
        }

        return Path.Combine(AppContext.BaseDirectory, "kanbanE.json");
    }
}

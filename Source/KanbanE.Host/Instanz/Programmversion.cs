using System.Reflection;

namespace KanbanE.Host.Instanz;

public static class Programmversion
{
    public static string Lies()
    {
        var assembly = typeof(Programmversion).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(version))
        {
            throw new InvalidOperationException("Die Assembly trägt keine Informationsversion.");
        }

        return version;
    }
}

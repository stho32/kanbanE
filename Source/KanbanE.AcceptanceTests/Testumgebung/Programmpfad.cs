using System.Reflection;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Programmpfad
{
    public static string? Veroeffentlicht()
    {
        var pfad = Environment.GetEnvironmentVariable("KANBANE_PROGRAMM");
        if (pfad is null)
        {
            return null;
        }

        var vollstaendigerPfad = Path.GetFullPath(pfad);
        var fehlt = !File.Exists(vollstaendigerPfad);
        if (fehlt)
        {
            throw new FileNotFoundException("KANBANE_PROGRAMM muss auf eine Programmdatei zeigen.", vollstaendigerPfad);
        }

        return vollstaendigerPfad;
    }

    public static string EntwicklungsDll()
    {
        var verzeichnis = new DirectoryInfo(AppContext.BaseDirectory);
        while (verzeichnis is not null && verzeichnis.Name != "bin")
        {
            verzeichnis = verzeichnis.Parent;
        }

        if (verzeichnis is null)
        {
            throw new InvalidOperationException("Der Ausgabeordner bin wurde nicht gefunden.");
        }

        var konfiguration = typeof(Programmpfad).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration
            ?? throw new InvalidOperationException("Die Baukonfiguration des Tests fehlt.");
        var imArtefaktordner = Path.Combine(verzeichnis.FullName, "KanbanE.Web", konfiguration.ToLowerInvariant(), "KanbanE.Web.dll");
        if (File.Exists(imArtefaktordner))
        {
            return imArtefaktordner;
        }

        var imNachbarprojekt = Path.GetFullPath(Path.Combine(verzeichnis.FullName, $"../../KanbanE.Web/bin/{konfiguration}/net10.0/KanbanE.Web.dll"));
        if (File.Exists(imNachbarprojekt))
        {
            return imNachbarprojekt;
        }

        throw new FileNotFoundException($"Die KanbanE.Web.dll für {konfiguration} fehlt.", imArtefaktordner);
    }
}

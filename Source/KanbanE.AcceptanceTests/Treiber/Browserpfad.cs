using System.Runtime.CompilerServices;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class Browserpfad
{
    [ModuleInitializer]
    internal static void StelleSicher()
    {
        var gesetzt = Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH");
        if (!string.IsNullOrWhiteSpace(gesetzt))
        {
            return;
        }

        var pfadDerLaufumgebung = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".cache",
            "software-factory",
            "kanbanE",
            "pw-browser");
        if (Directory.Exists(pfadDerLaufumgebung))
        {
            Environment.SetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH", pfadDerLaufumgebung);
        }
    }
}

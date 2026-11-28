namespace KanbanE.Akzeptanztests.Testumgebung;

internal static class Programmpfad
{
    public static string Ermittle()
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

        var kandidaten = Directory.GetFiles(verzeichnis.FullName, "KanbanE.Host.dll", SearchOption.AllDirectories);
        var imHostOrdner = kandidaten
            .Where(pfad => pfad.Contains($"{Path.DirectorySeparatorChar}KanbanE.Host{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .ToList();

        if (imHostOrdner.Count == 0)
        {
            throw new InvalidOperationException($"KanbanE.Host.dll fehlt unter {verzeichnis.FullName}.");
        }

        return imHostOrdner[0];
    }
}

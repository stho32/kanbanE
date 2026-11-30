using System.Runtime.CompilerServices;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Auslieferung;

internal static class AusgeliefertesProgramm
{
    public static string ErwarteteVersion()
    {
        var startetPaket = Environment.GetEnvironmentVariable("KANBANE_PROGRAMM") is not null;
        if (startetPaket)
        {
            var version = Environment.GetEnvironmentVariable("KANBANE_ERWARTETE_VERSION");
            Assert.That(version, Is.Not.Null.And.Not.Empty, "Beim Paketstart muss KANBANE_ERWARTETE_VERSION gesetzt sein.");
            return version!;
        }

        return "0.1.0";
    }

    public static async Task DannNenntDieInstanzDieVersionAsync(Testinstanz instanz, string version)
    {
        var auskunft = await instanz.RufeInstanzAsync();
        var startzeile = await instanz.WarteAufStartzeileAsync();

        Assert.That(auskunft.Version, Is.EqualTo(version), "Version der Instanzauskunft");
        Assert.That(startzeile.Text("version"), Is.EqualTo(version), "Version der Startzeile");
        Assert.That(auskunft.Einrichtung, Is.EqualTo("offen"));
    }

    public static async Task DannKommtDieOberflaecheUnveraendertAsync(Testinstanz instanz)
    {
        var quellordner = Oberflaechenquellordner();
        var startseite = await File.ReadAllBytesAsync(Path.Combine(quellordner, "index.html"));
        var dateien = Directory.GetFiles(quellordner, "*", SearchOption.AllDirectories);
        Assert.That(dateien, Has.Length.GreaterThan(2));
        await Oberflaechenabruf.ErwarteStartseiteUndRueckfallAsync(instanz, startseite);

        foreach (var datei in dateien)
        {
            var name = Path.GetRelativePath(quellordner, datei);
            if (name is "index.html" or "LIZENZEN.md")
            {
                continue;
            }

            var inhalt = await File.ReadAllBytesAsync(datei);
            Assert.That(inhalt, Is.Not.EqualTo(startseite), name);
            await Oberflaechenabruf.ErwarteDateiAsync(instanz, name, inhalt);
        }
    }

    private static string Oberflaechenquellordner([CallerFilePath] string quelldatei = "")
    {
        var ausgang = Path.GetDirectoryName(quelldatei)!;
        return Path.GetFullPath(Path.Combine(ausgang, "../../../KanbanE.Web/wwwroot"));
    }
}

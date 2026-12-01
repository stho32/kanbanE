using System.Text;
using System.Text.Json;
using System.Xml;

namespace KanbanE.Tools.Lizenzen;

internal static class Lizenzbefehl
{
    public static async Task<int> AusfuehrenAsync(string[] argumente)
    {
        var nurPruefen = argumente is ["--pruefen"];
        var ungueltigerAufruf = argumente.Length > 0 && !nurPruefen;
        if (ungueltigerAufruf)
        {
            Console.Error.WriteLine("Aufruf: lizenzen [--pruefen]");
            return 2;
        }

        try
        {
            var repo = FindeRepository();
            var web = Path.Combine(repo, "Source", "KanbanE.Web");
            var wwwroot = Path.Combine(web, "wwwroot");
            var erzeugt = await ErzeugeAsync(repo, web, wwwroot);
            return SchreibeOderPruefe(Path.Combine(wwwroot, "LIZENZEN.md"), erzeugt, nurPruefen);
        }
        catch (Exception fehler) when (fehler is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or XmlException
            or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            Console.Error.WriteLine($"Lizenzhinweise: {fehler.Message}");
            return 1;
        }
    }

    private static async Task<byte[]> ErzeugeAsync(string repo, string web, string wwwroot)
    {
        using var sdk = Plattformbau.Beginne(web);
        var linux = await sdk.BaueAsync("linux-x64");
        var windows = await sdk.BaueAsync("win-x64");
        var standardtexte = Path.Combine(repo, "Source", "KanbanE.Tools", "Lizenztexte");
        var paketordner = linux.Paketordner.Concat(windows.Paketordner).Distinct(StringComparer.Ordinal).ToArray();
        var quelle = new Paketquelle(paketordner, standardtexte);
        var pakete = SortierePakete(linux.Pakete.Concat(windows.Pakete)).Select(quelle.LiesAngaben).ToArray();
        var laufzeit = SortierePakete(linux.Laufzeit.Concat(windows.Laufzeit)).Select(quelle.LiesLaufzeit).ToArray();

        var fonts = Path.Combine(wwwroot, "fonts");
        var schriftschnitte = Directory.EnumerateFiles(fonts).Where(IstSchriftschnitt).Select(datei => Path.GetFileName(datei));
        var schriftfamilien = Schriftfamilien.Lies(schriftschnitte);
        var schriftlizenz = await File.ReadAllTextAsync(Path.Combine(fonts, "LICENSE-OFL.txt"));
        var eigenlizenz = await File.ReadAllTextAsync(Path.Combine(repo, "LICENSE"));
        var uebernommen = await LiesUebernahmenAsync(wwwroot, standardtexte);
        var hinweise = Lizenzsatz.Setze(eigenlizenz, schriftlizenz, schriftfamilien, uebernommen, pakete, laufzeit);
        return Encoding.UTF8.GetBytes(hinweise);
    }

    private static async Task<string[]> LiesUebernahmenAsync(string wwwroot, string standardtexte)
    {
        var liste = await File.ReadAllTextAsync(Path.Combine(standardtexte, "kanbanD-uebernommen.txt"));
        var ersteZeilen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var datei in Directory.EnumerateFiles(wwwroot).Where(IstTextdatei))
        {
            ersteZeilen.Add(Path.GetFileName(datei), File.ReadLines(datei).FirstOrDefault() ?? "");
        }

        return Uebernahmen.Lies(liste, ersteZeilen);
    }

    private static bool IstTextdatei(string datei) =>
        Path.GetExtension(datei).ToLowerInvariant() is ".js" or ".css" or ".html" or ".svg";

    private static bool IstSchriftschnitt(string datei)
    {
        var endung = Path.GetExtension(datei).ToLowerInvariant();
        return endung is ".woff2" or ".woff" or ".ttf" or ".otf";
    }

    private static IOrderedEnumerable<NuGetPaket> SortierePakete(IEnumerable<NuGetPaket> pakete) =>
        pakete.Distinct().OrderBy(paket => paket.Name, StringComparer.Ordinal).ThenBy(paket => paket.Version, StringComparer.Ordinal);

    private static int SchreibeOderPruefe(string datei, byte[] erzeugt, bool nurPruefen)
    {
        if (!nurPruefen)
        {
            File.WriteAllBytes(datei, erzeugt);
            Console.WriteLine("LIZENZEN.md erzeugt.");
            return 0;
        }

        var stimmt = File.Exists(datei) && File.ReadAllBytes(datei).AsSpan().SequenceEqual(erzeugt);
        if (stimmt)
        {
            Console.WriteLine("LIZENZEN.md stimmt mit der Erzeugung überein.");
            return 0;
        }

        Console.Error.WriteLine("LIZENZEN.md fehlt oder weicht ab. Mit `lizenzen` neu erzeugen.");
        return 1;
    }

    private static string FindeRepository()
    {
        for (var ordner = new DirectoryInfo(Environment.CurrentDirectory); ordner is not null; ordner = ordner.Parent)
        {
            var istRepository = File.Exists(Path.Combine(ordner.FullName, "Source", "kanbanE.sln"));
            if (istRepository)
            {
                return ordner.FullName;
            }
        }

        throw new InvalidOperationException("Im Repository von kanbanE aufrufen.");
    }
}

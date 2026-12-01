using System.Diagnostics;
using System.Text.Json;

namespace KanbanE.Tools.Lizenzen;

internal sealed class Plattformbau : IDisposable
{
    private readonly string _web;
    private readonly string _ausgabe;

    private Plattformbau(string web, string ausgabe)
    {
        _web = web;
        _ausgabe = ausgabe;
    }

    public static Plattformbau Beginne(string web)
    {
        var bauziel = Environment.GetEnvironmentVariable("KANBANE_BUILD_ZIEL");
        if (string.IsNullOrWhiteSpace(bauziel))
        {
            bauziel = Path.GetTempPath();
        }

        var ausgabe = Path.GetFullPath(Path.Combine(bauziel, $"kanbanE-lizenzen-{Guid.NewGuid():N}"));
        return new Plattformbau(web, ausgabe);
    }

    public async Task<Plattformpakete> BaueAsync(string plattform)
    {
        var ausgabe = Path.Combine(_ausgabe, plattform);
        await BaueProgrammAsync(plattform, ausgabe);
        var programme = Path.Combine(ausgabe, "bin", "KanbanE.Web");
        var beschreibung = Directory.EnumerateFiles(programme, "KanbanE.Web.deps.json", SearchOption.AllDirectories).Single();
        var programmtext = await File.ReadAllTextAsync(beschreibung);
        var assets = Path.Combine(ausgabe, "obj", "KanbanE.Web", "project.assets.json");
        var assetstext = await File.ReadAllTextAsync(assets);
        return LiesPlattformpakete(programmtext, assetstext, plattform);
    }

    public void Dispose()
    {
        if (Directory.Exists(_ausgabe))
        {
            Directory.Delete(_ausgabe, recursive: true);
        }
    }

    private async Task BaueProgrammAsync(string plattform, string ausgabe)
    {
        var start = new ProcessStartInfo("dotnet") { UseShellExecute = false, WorkingDirectory = _web };
        var maxCpu = Environment.GetEnvironmentVariable("KANBANE_MSBUILD_MAXCPU");
        if (string.IsNullOrWhiteSpace(maxCpu))
        {
            maxCpu = "1";
        }

        string[] argumente = ["build", "-c", "Release", "-r", plattform, "--self-contained", "--artifacts-path", ausgabe, $"-m:{maxCpu}", "--nologo", "-v:q"];
        foreach (var argument in argumente)
        {
            start.ArgumentList.Add(argument);
        }

        using var prozess = Process.Start(start);
        if (prozess is null)
        {
            throw new InvalidOperationException("dotnet konnte nicht gestartet werden.");
        }

        await prozess.WaitForExitAsync();
        var fehlgeschlagen = prozess.ExitCode != 0;
        if (fehlgeschlagen)
        {
            throw new InvalidOperationException($"dotnet build {plattform}: Ausgang {prozess.ExitCode}.");
        }
    }

    private static Plattformpakete LiesPlattformpakete(string programmtext, string assetstext, string plattform)
    {
        using var assets = JsonDocument.Parse(assetstext);
        var frameworks = assets.RootElement.GetProperty("project").GetProperty("frameworks");
        var framework = frameworks.EnumerateObject().Single().Value;
        var downloads = framework.GetProperty("downloadDependencies").EnumerateArray();
        var heruntergeladenePakete = downloads.Select(LiesDownload);
        var laufzeit = heruntergeladenePakete.Where(paket => GehoertZurPlattform(paket, plattform)).ToArray();
        var laufzeitIstVollstaendig = laufzeit.Any(paket => paket.Name == $"Microsoft.NETCore.App.Runtime.{plattform}")
            && laufzeit.Any(paket => paket.Name == $"Microsoft.AspNetCore.App.Runtime.{plattform}");
        if (!laufzeitIstVollstaendig)
        {
            throw new InvalidDataException($"Laufzeitpakete in der Wiederherstellung für {plattform} fehlen.");
        }

        var pakete = Paketliste.Lies(programmtext);
        var cacheOrdner = assets.RootElement.GetProperty("packageFolders").EnumerateObject();
        var ordner = cacheOrdner.Select(eintrag => eintrag.Name).ToArray();
        return new Plattformpakete(pakete, laufzeit, ordner);
    }

    private static NuGetPaket LiesDownload(JsonElement eintrag)
    {
        var name = eintrag.GetProperty("name").GetString()!;
        var bereich = eintrag.GetProperty("version").GetString()!;
        var grenzen = bereich.Trim('[', ']').Split(',', StringSplitOptions.TrimEntries);
        var istExakt = bereich.StartsWith('[') && bereich.EndsWith(']') && grenzen.Length == 2 && grenzen[0] == grenzen[1];
        if (!istExakt)
        {
            throw new InvalidDataException($"Keine exakte Download-Version für {name}: [{bereich}].");
        }

        return new NuGetPaket(name, grenzen[0]);
    }

    private static bool GehoertZurPlattform(NuGetPaket paket, string plattform) =>
        paket.Name == $"Microsoft.NETCore.App.Runtime.{plattform}" ||
        paket.Name == $"Microsoft.AspNetCore.App.Runtime.{plattform}" ||
        paket.Name == $"Microsoft.NETCore.App.Host.{plattform}";
}

internal sealed record Plattformpakete(NuGetPaket[] Pakete, NuGetPaket[] Laufzeit, string[] Paketordner);

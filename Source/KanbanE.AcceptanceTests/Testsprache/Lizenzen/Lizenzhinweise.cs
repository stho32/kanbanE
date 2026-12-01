using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Lizenzen;

internal static class Lizenzhinweise
{
    public static async Task DannSindDieHinweiseLesbarAsync(Testinstanz instanz, string? sitzung = null)
    {
        var hinweise = await Lizenzabruf.LadeHinweiseAsync(instanz, sitzung);
        var schriftlizenz = await Lizenzabruf.LadeSchriftlizenzAsync(instanz, sitzung);

        Assert.That(new UTF8Encoding(false, true).GetString(hinweise.Span),
            Does.Contain("Oberfläche").And.Contain("MIT License").And.Contain("SIL Open Font License").And.Contain("Apache License"));
        Assert.That(new UTF8Encoding(false, true).GetString(schriftlizenz.Span), Does.Contain("SIL OPEN FONT LICENSE"));
    }

    public static async Task DannSindAlleBestandteileErfasstAsync(Testinstanz instanz)
    {
        var hinweise = await Lizenzabruf.LadeHinweiseAsync(instanz, null, pruefeInhaltstyp: false);
        var text = Encoding.UTF8.GetString(hinweise.Span);
        using var beschreibung = JsonDocument.Parse(File.ReadAllBytes(Path.ChangeExtension(Programmpfad.EntwicklungsDll(), ".deps.json")));
        var repo = Repository();
        var laufzeit = Regex.Match(File.ReadAllText(Path.Combine(repo, "Source/KanbanE.Web/KanbanE.Web.csproj")), "<KanbanELaufzeit>([^<]+)</KanbanELaufzeit>").Groups[1].Value;
        Assert.That(laufzeit, Is.Not.Empty, "Laufzeitversion der Pakete fehlt in KanbanE.Web.csproj");
        var vomFramework = FrameworkAssemblies();
        var pakete = beschreibung.RootElement.GetProperty("libraries").EnumerateObject()
            .Where(eintrag => eintrag.Value.GetProperty("type").GetString() == "package")
            .Where(eintrag => !LiefertDieLaufzeit(eintrag.Name, laufzeit, vomFramework)).ToArray();
        var fonts = Path.Combine(repo, "Source/KanbanE.Web/wwwroot/fonts");
        var schriften = Directory.GetFiles(fonts, "*", SearchOption.AllDirectories)
            .Where(datei => Path.GetExtension(datei).ToLowerInvariant() is ".woff2" or ".woff" or ".otf" or ".ttf").ToArray();

        Assert.That(pakete, Is.Not.Empty);
        Assert.That(schriften, Is.Not.Empty);
        using var pruefungen = Assert.EnterMultipleScope();
        foreach (var paket in pakete)
        {
            var nameUndVersion = paket.Name.Replace('/', ' ');
            var eintrag = Regex.Match(text, $@"(?m)^### {Regex.Escape(nameUndVersion)}\nLizenz: [^\n]+\n[^\n]*(?:\n(?!\n|### |## )[^\n]+)*");
            Assert.That(eintrag.Success, Is.True, $"NuGet-Paket fehlt oder hat keine Lizenz: {nameUndVersion}");
            if (eintrag.Success)
            {
                var volltext = Regex.Match(eintrag.Value, @"(?m)^Volltext: (?<titel>[^\n]+)$");
                Assert.That(volltext.Success, Is.True, $"Volltextverweis fehlt: {nameUndVersion}");
                if (volltext.Success)
                {
                    var titel = Regex.Escape(volltext.Groups["titel"].Value);
                    Assert.That(text, Does.Match($@"(?m)^### {titel}\n\n(?!#)\s*\S"), $"Volltext fehlt: {nameUndVersion}");
                }
            }
        }

        foreach (var schrift in schriften)
        {
            var dateiname = Path.GetFileName(schrift);
            var teile = Path.GetFileNameWithoutExtension(schrift).Split('-');
            var familie = string.Join(' ', teile.SkipLast(3));
            var urheberUndLizenz = @" \([^\n)]+\), SIL Open Font License 1\.1$";
            var zeile = Regex.IsMatch(text, $@"(?im)^- {Regex.Escape(familie)}{urheberUndLizenz}");
            Assert.That(zeile, Is.True, $"Schrift ohne Urheber oder Lizenz: {dateiname}");
        }

        var uebernommen = File.ReadAllLines(Path.Combine(repo, "Source/KanbanE.Tools/Lizenztexte/kanbanD-uebernommen.txt")).Where(name => name != "").ToArray();
        Assert.That(uebernommen, Does.Contain("markdown.js"));
        foreach (var datei in uebernommen)
        {
            Assert.That(text, Does.Contain($"`{datei}`"), $"Aus kanbanD übernommene Datei ohne Herkunftshinweis: {datei}");
        }

        Assert.That(text, Does.Contain(Normalisiere(File.ReadAllText(Path.Combine(repo, "LICENSE")))));
        Assert.That(text, Does.Contain(Normalisiere(File.ReadAllText(Path.Combine(fonts, "LICENSE-OFL.txt")))));
        var standardtexte = Path.Combine(repo, "Source/KanbanE.Tools/Lizenztexte");
        foreach (var datei in new[] { "MIT.txt", "Apache-2.0.txt" })
        {
            var volltext = Normalisiere(File.ReadAllText(Path.Combine(standardtexte, datei)));
            Assert.That(text.Split(volltext), Has.Length.EqualTo(2), $"Genau ein vollständiger Text: {datei}");
        }

        Assert.That(text, Does.Contain("MICROSOFT SOFTWARE LICENSE TERMS")
            .And.Contain("Dieses NuGet-Paket steht nicht unter der MIT-Lizenz, sondern unter den folgenden Bedingungen; Ziffer 3 regelt die Weitergabe."));
        Assert.That(text, Does.Contain("### Azure.Core 1.38.0\nLizenz: MIT\nUrheber: © Microsoft Corporation. All rights reserved."));
        Assert.That(text, Does.Contain("### Serilog 4.4.0\nLizenz: Apache-2.0"));
        foreach (var plattform in new[] { "win-x64", "linux-x64" })
        {
            foreach (var paket in new[] { "Microsoft.NETCore.App.Runtime", "Microsoft.AspNetCore.App.Runtime", "Microsoft.NETCore.App.Host" })
            {
                var name = Regex.Escape($"{paket}.{plattform}");
                var version = paket.EndsWith(".Host", StringComparison.Ordinal) ? @"[^\n]+" : Regex.Escape(laufzeit);
                Assert.That(text, Does.Match($@"(?m)^### (?<paket>{name} {version})\n(?:- [^\n]*\n)*- \k<paket>/THIRD-PARTY-NOTICES\.TXT"), $"{paket}: {plattform}");
            }
        }
    }

    // Ein Paket, das die selbstenthaltene Laufzeit mindestens in seinem Stand mitbringt, kommt aus der Laufzeit
    // und steht unter deren Hinweisen; nur ein neueres Paket liegt als eigener Bestandteil im Programm.
    private static bool LiefertDieLaufzeit(string paketUndVersion, string laufzeit, HashSet<string> frameworkAssemblies)
    {
        var teile = paketUndVersion.Split('/');
        return frameworkAssemblies.Contains(teile[0]) && Version.Parse(teile[1]) <= Version.Parse(laufzeit);
    }

    private static HashSet<string> FrameworkAssemblies()
    {
        var gemeinsam = Directory.GetParent(RuntimeEnvironment.GetRuntimeDirectory().TrimEnd('/', '\\'))!.Parent!.FullName;
        var beschreibungen = new[] { "Microsoft.NETCore.App", "Microsoft.AspNetCore.App" }
            .Select(name => Directory.GetFiles(Path.Combine(gemeinsam, name), $"{name}.deps.json", SearchOption.AllDirectories).First()).ToArray();
        Assert.That(beschreibungen, Has.Length.EqualTo(2));
        var assemblies = new HashSet<string>(StringComparer.Ordinal);
        foreach (var datei in beschreibungen)
        {
            using var inhalt = JsonDocument.Parse(File.ReadAllBytes(datei));
            var dateien = inhalt.RootElement.GetProperty("targets").EnumerateObject().SelectMany(ziel => ziel.Value.EnumerateObject())
                .Where(bibliothek => bibliothek.Value.TryGetProperty("runtime", out _))
                .SelectMany(bibliothek => bibliothek.Value.GetProperty("runtime").EnumerateObject());
            assemblies.UnionWith(dateien.Select(eintrag => Path.GetFileNameWithoutExtension(eintrag.Name)));
        }

        return assemblies;
    }

    private static string Normalisiere(string text) => text.ReplaceLineEndings("\n");

    private static string Repository([CallerFilePath] string quelldatei = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(quelldatei)!, "../../../.."));
}

using System.Runtime.CompilerServices;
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
        var pakete = beschreibung.RootElement.GetProperty("libraries").EnumerateObject()
            .Where(eintrag => eintrag.Value.GetProperty("type").GetString() == "package").ToArray();
        var repo = Repository();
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
            foreach (var runtime in new[] { "Microsoft.NETCore.App", "Microsoft.AspNetCore.App" })
            {
                var name = Regex.Escape($"{runtime}.Runtime.{plattform}");
                Assert.That(text, Does.Match($@"(?m)^### (?<paket>{name} [^\n]+)\n(?:- [^\n]*\n)*- \k<paket>/THIRD-PARTY-NOTICES\.TXT"), $"{runtime}: {plattform}");
            }
        }
    }

    private static string Normalisiere(string text) => text.ReplaceLineEndings("\n");

    private static string Repository([CallerFilePath] string quelldatei = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(quelldatei)!, "../../../.."));
}

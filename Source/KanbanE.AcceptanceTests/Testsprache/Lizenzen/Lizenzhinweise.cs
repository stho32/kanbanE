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
        var schriften = Directory.GetFiles(fonts, "*.woff2");

        Assert.That(pakete, Is.Not.Empty);
        Assert.That(schriften, Is.Not.Empty);
        using var pruefungen = Assert.EnterMultipleScope();
        foreach (var paket in pakete)
        {
            var nameUndVersion = paket.Name.Replace('/', ' ');
            var eintrag = Regex.Match(text, $@"(?m)^### {Regex.Escape(nameUndVersion)}\nLizenz: (?<lizenz>[^\n]+)$");
            Assert.That(eintrag.Success, Is.True, $"NuGet-Paket fehlt oder hat keine Lizenz: {nameUndVersion}");
            if (eintrag.Success)
            {
                var lizenz = eintrag.Groups["lizenz"].Value;
                Assert.That(text, Does.Contain($"\n### {lizenz}\n\n"), nameUndVersion);
            }
        }

        foreach (var schrift in schriften)
        {
            var dateiname = Path.GetFileName(schrift);
            var teile = Path.GetFileNameWithoutExtension(schrift).Split('-');
            var familie = string.Join(' ', teile.SkipLast(3));
            Assert.That(text, Does.Contain($"- {familie} (").IgnoreCase, $"Schrift fehlt: {dateiname}");
        }

        Assert.That(text, Does.Contain(Normalisiere(File.ReadAllText(Path.Combine(repo, "LICENSE")))));
        Assert.That(text, Does.Contain(Normalisiere(File.ReadAllText(Path.Combine(fonts, "LICENSE-OFL.txt")))));
        Assert.That(text, Does.Contain("MICROSOFT SOFTWARE LICENSE TERMS")
            .And.Contain("Dieses NuGet-Paket steht nicht unter der MIT-Lizenz, sondern unter den folgenden Bedingungen; Ziffer 3 regelt die Weitergabe."));
        Assert.That(text, Does.Contain("### Azure.Core 1.38.0\nLizenz: MIT\nUrheber: © Microsoft Corporation. All rights reserved."));
        Assert.That(text, Does.Contain("### Serilog 4.4.0\nLizenz: Apache-2.0"));
    }

    private static string Normalisiere(string text) => text.ReplaceLineEndings("\n");

    private static string Repository([CallerFilePath] string quelldatei = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(quelldatei)!, "../../../.."));
}

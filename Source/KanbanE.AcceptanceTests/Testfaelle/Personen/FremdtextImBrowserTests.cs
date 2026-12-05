using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.BL.Fremdtext;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

[TestFixture]
[Category("Akzeptanz")]
public sealed class FremdtextImBrowserTests
{
    [Test]
    public async Task Wenn_Namen_gelesen_werden_dann_beginnt_das_erste_Graphem_erst_nach_dem_unsichtbaren_Rand()
    {
        (string Name, string Graphem)[] faelle = [
            ("\u115FMira", "M"), ("\u1160Mira", "M"), ("\u3164Mira", "M"), ("\uFFA0Mira", "M"), ("\u2800Mira", "M"),
            ("\u3164\u2800\uFFA0Kai", "K"), ("\u3164 \u200B\u2800Kai", "K"),
            ("\u3164e\u0301mile", "e\u0301"), ("\u3164\U0001F1E9\U0001F1EA Team", "\U0001F1E9\U0001F1EA"),
            ("\u115F\uAE40\uBBFC\uC218", "\uAE40"), ("\u3164\u0301Mira", "M"),
            ("\u115F\u1160", ""), ("\u3164 \u2800", ""), ("\u0301Mira", "M"), ("\u200BMira", "M"),
            ("\u200B7Mira", "7"), ("\u0301!Mira", "!"), ("\u3164\u200B42", "4"), ("\u2800(Team)", "("),
            ("Jonas Bauer", "J"), ("mira Imhof", "m"), ("Ömer Kaya", "Ö"), (" jb", "j"), ("", ""), ("   ", "")
        ];
        await using var welt = await Fuellzeichenwelt.GegebenAsync();
        await using var browser = await welt.Instanz.StarteAnmeldeseiteAsync();
        await browser.OeffneAsync("/");

        var grapheme = await browser.ErsteSichtbareAsync(faelle.Select(fall => fall.Name).ToArray());

        Assert.That(grapheme, Is.EqualTo(faelle.Select(fall => fall.Graphem)));
    }

    [Test]
    public async Task Wenn_Segmenter_fehlt_dann_bleibt_der_erste_sichtbare_Codepunkt_ganz()
    {
        string[] namen = ["\u3164\U0001F525 Team", "\u3164e\u0301mile", "\u115F\uAE40", " jb", "   "];
        await using var welt = await Fuellzeichenwelt.GegebenAsync();
        await using var browser = await welt.Instanz.StarteAnmeldeseiteAsync();
        await browser.OhneSegmenterStartenAsync();
        await browser.OeffneAsync("/");

        var codepunkte = await browser.ErsteSichtbareAsync(namen);

        Assert.That(codepunkte, Is.EqualTo(new[] { "\U0001F525", "e", "\uAE40", "j", "" }));
    }

    [Test, Description("R00090 K6")]
    public async Task Wenn_Der_Browser_Fuellzeichen_erkennt_dann_entspricht_die_wirksame_Menge_genau_der_des_Servers()
    {
        var server = Enumerable.Range(0, 0x110000)
            .Where(codepunkt => Rune.TryCreate(codepunkt, out var zeichen) && Zeichenklasse.IstFuellzeichen(zeichen))
            .ToArray();
        await using var welt = await Fuellzeichenwelt.GegebenAsync();
        await using var browser = await welt.Instanz.StarteAnmeldeseiteAsync();
        await browser.OeffneAsync("/");

        var client = await browser.WirksameFuellzeichenAsync();

        Assert.That(client.Select(Hex), Is.EqualTo(server.Select(Hex)), "Client-Menge (links) und Server-Menge (rechts) müssen gleich sein.");
    }

    private static string Hex(int codepunkt) => $"U+{codepunkt:X4}";
}

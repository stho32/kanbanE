using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public sealed partial class FuellzeichenImClientTests
{
    [Test, Description("R00090 K6")]
    public void Wenn_Client_und_Server_Fuellzeichen_definieren_dann_sind_die_Listen_gleich_und_nur_an_einer_Stelle_im_Client()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;
        var wwwroot = Path.Combine(wurzel, "KanbanE.Web", "wwwroot");
        var modulpfad = Path.Combine(wwwroot, "fremdtext.js");
        Assert.That(File.Exists(modulpfad), Is.True, "Das Fremdtext-Modul muss vorhanden sein.");
        var modul = File.ReadAllText(modulpfad);
        var listen = Listendeklaration().Matches(modul);
        Assert.That(listen, Has.Count.EqualTo(1), "Genau eine Deklaration der Füllzeichenliste.");

        var listeninhalt = listen[0].Groups["liste"].Value;
        var client = LeseClientliste(listeninhalt);
        var server = Serverfuellzeichen().ToArray();

        Assert.That(client, Is.Not.Empty, "Die Client-Liste wurde tatsächlich gelesen.");
        Assert.That(client.Select(FormatiereCodepunkt), Is.EquivalentTo(server.Select(FormatiereCodepunkt)));
        Assert.That(LeseEscapes(modul).Where(server.Contains), Is.EquivalentTo(server),
            "Auch im Fremdtext-Modul stehen die Füllzeichen nur in der Liste.");
        Assert.That(DateienMitZweiterListe(wwwroot, modulpfad, server), Is.Empty);
    }

    private static int[] LeseClientliste(string listeninhalt)
    {
        var eintraege = listeninhalt.Split(',', StringSplitOptions.TrimEntries);
        Assert.That(eintraege, Has.All.Matches<string>(eintrag => Listeneintrag().IsMatch(eintrag)),
            "Jedes Element der Client-Liste muss ein einzelnes Unicode-Escape sein.");
        return LeseEscapes(listeninhalt).ToArray();
    }

    private static IEnumerable<int> LeseEscapes(string text)
    {
        foreach (Match escape in UnicodeEscape().Matches(text))
        {
            yield return int.Parse(escape.Groups["hex"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
    }

    private static IEnumerable<int> Serverfuellzeichen()
    {
        for (var codepunkt = 0; codepunkt <= 0x10FFFF; codepunkt++)
        {
            var istFuellzeichen = Rune.TryCreate(codepunkt, out var zeichen) && Zeichenklasse.IstFuellzeichen(zeichen);
            if (istFuellzeichen)
            {
                yield return codepunkt;
            }
        }
    }

    private static string FormatiereCodepunkt(int codepunkt) => $"U+{codepunkt:X4}";

    private static IEnumerable<string> DateienMitZweiterListe(string wwwroot, string modulpfad, int[] server)
    {
        foreach (var datei in Directory.EnumerateFiles(wwwroot, "*.js"))
        {
            var istAnderesModul = datei != modulpfad;
            if (!istAnderesModul)
            {
                continue;
            }

            var quelltext = File.ReadAllText(datei);
            var codepunkte = LeseEscapes(quelltext).Concat(quelltext.EnumerateRunes().Select(zeichen => zeichen.Value));
            var enthaeltFuellzeichen = codepunkte.Any(server.Contains);
            if (enthaeltFuellzeichen)
            {
                yield return Path.GetFileName(datei);
            }
        }
    }

    [GeneratedRegex(@"\bconst\s+fuellzeichen\s*=\s*new Set\(\[(?<liste>[^\]]*)\]\)", RegexOptions.CultureInvariant)]
    private static partial Regex Listendeklaration();

    [GeneratedRegex(@"\\u(?:\{(?<hex>[0-9a-fA-F]{1,6})\}|(?<hex>[0-9a-fA-F]{4}))", RegexOptions.CultureInvariant)]
    private static partial Regex UnicodeEscape();

    [GeneratedRegex("""^"\\u(?:\{[0-9a-fA-F]{1,6}\}|[0-9a-fA-F]{4})"$""", RegexOptions.CultureInvariant)]
    private static partial Regex Listeneintrag();
}

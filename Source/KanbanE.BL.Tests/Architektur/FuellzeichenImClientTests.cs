using System.Text;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Tests.Architektur;

// Schneller Vorab-Hinweis, kein Nachweis: Ob die wirksame Client-Liste dem Server entspricht, prüft allein
// FremdtextImBrowserTests (R00090 K6) zur Laufzeit im Browser. Dieser Test sichert nur, dass kein anderes Modul eine zweite Liste führt.
[TestFixture]
public sealed class FuellzeichenImClientTests
{
    [Test, Description("R00090 K6")]
    public void Wenn_Ein_anderes_Modul_ein_Fuellzeichen_enthaelt_dann_steht_es_dort_nicht_als_zweite_Liste()
    {
        var wwwroot = Path.Combine(Quelltext.Finde().Wurzel.FullName, "KanbanE.Web", "wwwroot");
        var modulpfad = Path.Combine(wwwroot, "fremdtext.js");
        Assert.That(File.Exists(modulpfad), Is.True, "Das Fremdtext-Modul muss vorhanden sein.");

        var mitFuellzeichen = Directory.EnumerateFiles(wwwroot, "*.js")
            .Where(datei => datei != modulpfad)
            .Where(datei => EnthaeltFuellzeichen(File.ReadAllText(datei)))
            .Select(Path.GetFileName);

        Assert.That(mitFuellzeichen, Is.Empty);
    }

    private static bool EnthaeltFuellzeichen(string quelltext)
    {
        var maskiert = quelltext.Replace("\\u{", "\\u").Replace("}", "");
        var inEscapes = System.Text.RegularExpressions.Regex.Matches(maskiert, @"\\u(?<hex>[0-9a-fA-F]{4,6})")
            .Select(treffer => Convert.ToInt32(treffer.Groups["hex"].Value, 16));
        var direkt = quelltext.EnumerateRunes().Select(zeichen => zeichen.Value);
        return inEscapes.Concat(direkt).Any(codepunkt => Rune.TryCreate(codepunkt, out var zeichen) && Zeichenklasse.IstFuellzeichen(zeichen));
    }
}

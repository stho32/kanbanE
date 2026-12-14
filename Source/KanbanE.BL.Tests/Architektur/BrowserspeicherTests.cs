using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// ADR-0095 Entscheidung 3 (I0255, B1439): jede Zugriffsstelle der Oberfläche auf den Browserspeicher meldet ihren Präfix beim Tor
// `sitzungsende.js` an oder steht mit Begründung auf der Ausnahmeliste. Die Gegenliste im Tor räumt zwar alles unter `kanbanE.`, aber ein Speicher
// ohne dieses Präfix (Cookie, IndexedDB, Cache, anderer Schlüssel) bliebe nach dem Sitzungsende; erst dieser Test hält die Aufzählung vollständig.
[TestFixture]
public sealed partial class BrowserspeicherTests
{
    private static readonly IReadOnlyDictionary<string, string> Ausnahmen = new Dictionary<string, string>
    {
        ["vorlieben.js"] = "schreibt nur den Spiegel kanbanE.anzeige (Thema, Gerätewahl ohne Inhalt, R00099, ADR-0060)",
        ["thema-start.js"] = "liest nur den Spiegel kanbanE.anzeige vor dem ersten Zeichnen (R00099, ADR-0060)",
        ["sitzungsende.js"] = "das Tor selbst: es räumt den Speicher"
    };

    [Test]
    public void B1439_jede_Zugriffsstelle_auf_den_Browserspeicher_meldet_ihren_Praefix_oder_steht_mit_Grund_auf_der_Ausnahmeliste()
    {
        var verstoesse = Verstoesse(LiesDieOberflaeche());

        Assert.That(verstoesse, Is.Empty, "ohne registriereSpeicher(\"kanbanE.…\") bliebe dort nach dem Sitzungsende ein Rest");
    }

    [Test]
    public void B1439_Positivkontrolle_die_drei_Lagemodule_greifen_zu_und_melden_ihren_Praefix()
    {
        var dateien = LiesDieOberflaeche().ToDictionary(datei => datei.Name, datei => datei.Text);

        Assert.Multiple(() =>
        {
            Assert.That(NutztBrowserspeicher(dateien["spaltenlage.js"]), Is.True);
            Assert.That(dateien["spaltenlage.js"], Does.Contain("registriereSpeicher(\"kanbanE.spalten.\")"));
            Assert.That(dateien["info-lage.js"], Does.Contain("registriereSpeicher(\"kanbanE.info.\")"));
            Assert.That(dateien["teilaufgaben-lage.js"], Does.Contain("registriereSpeicher(\"kanbanE.teilaufgaben.\")"));
        });
    }

    [Test]
    public void B1439_Mutant_ein_Lagemodul_ohne_Registrierung_wird_gefunden()
    {
        var spaltenlage = LiesDieOberflaeche().Single(datei => datei.Name == "spaltenlage.js");
        var ohneRegistrierung = spaltenlage.Text.Replace("registriereSpeicher(", "registriereNichts(", StringComparison.Ordinal);

        Assert.That(Verstoesse([(spaltenlage.Name, ohneRegistrierung)]), Is.EqualTo(new[] { "spaltenlage.js" }));
    }

    [TestCase("neu.js", "window.sessionStorage.setItem('a', 'b');")]
    [TestCase("neu.js", "window[\"localStorage\"].setItem('a', 'b');")]
    [TestCase("neu.js", "const speicher = window['sessionStorage'];")]
    [TestCase("neu.js", "document.cookie = 'a=b';")]
    [TestCase("neu.js", "indexedDB.open('x');")]
    [TestCase("neu.js", "await caches.open('x');")]
    [TestCase("neu.js", "navigator.serviceWorker.register('/sw.js');")]
    [TestCase("neu.js", "window.name = 'inhalt';")]
    [TestCase("neu.js", "window . name = 'inhalt';")]
    public void B1439_Mutant_eine_neue_Zugriffsstelle_ohne_Registrierung_wird_gefunden(string datei, string zeile)
    {
        Assert.That(Verstoesse([(datei, "(function () {\n" + zeile + "\n}());")]), Is.EqualTo(new[] { datei }));
    }

    [Test]
    public void B1439_eine_neue_Zugriffsstelle_mit_Registrierung_ist_sauber()
    {
        var quelle = "(function () {\nwindow.localStorage.setItem('kanbanE.neu.a', 'b');\nwindow.kanbanE.sitzungsende.registriereSpeicher(\"kanbanE.neu.\");\n}());";

        Assert.That(Verstoesse([("neu.js", quelle)]), Is.Empty);
    }

    [Test]
    public void B1439_jede_Ausnahme_hat_einen_Grund_und_trifft_eine_vorhandene_Datei()
    {
        var namen = LiesDieOberflaeche().Select(datei => datei.Name).ToHashSet();

        Assert.Multiple(() =>
        {
            foreach (var (datei, grund) in Ausnahmen)
            {
                Assert.That(grund, Is.Not.Empty, datei);
                Assert.That(namen, Does.Contain(datei));
            }
        });
    }

    private static IReadOnlyList<(string Name, string Text)> LiesDieOberflaeche()
    {
        var wwwroot = Path.Combine(Quelltext.Finde().Wurzel.FullName, "KanbanE.Web", "wwwroot");
        return Directory.EnumerateFiles(wwwroot, "*.js", SearchOption.AllDirectories)
            .Select(pfad => (Path.GetRelativePath(wwwroot, pfad), File.ReadAllText(pfad)))
            .ToList();
    }

    private static List<string> Verstoesse(IEnumerable<(string Name, string Text)> dateien)
    {
        return dateien
            .Where(datei => !Ausnahmen.ContainsKey(datei.Name))
            .Where(datei => NutztBrowserspeicher(datei.Text) && !datei.Text.Contains("registriereSpeicher(", StringComparison.Ordinal))
            .Select(datei => datei.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    }

    private static bool NutztBrowserspeicher(string text) => Speicherzugriff().IsMatch(text);

    [GeneratedRegex("""
        \b(?:localStorage|sessionStorage|indexedDB|caches|serviceWorker|cookieStore|openDatabase)\b|\bdocument\s*\.\s*cookie\b|\bwindow\s*\.\s*name\b|\bwindow\s*\[\s*["']name["']\s*\]
        """, RegexOptions.CultureInvariant)]
    private static partial Regex Speicherzugriff();
}

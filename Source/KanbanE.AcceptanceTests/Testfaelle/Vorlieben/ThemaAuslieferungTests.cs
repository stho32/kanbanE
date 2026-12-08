using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Vorlieben;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Vorlieben.ThemaJeBenutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0038 B0971 (R00099; Angriffsmatrix I0163 J1, J4): das Startskript ist eine echte Datei der Anwendung, ohne Anmeldung erreichbar, und die Richtlinie bleibt wie sie war.
[TestFixture, Category("Akzeptanz")]
public sealed class ThemaAuslieferungTests
{
    private const string Richtlinie = "content-security-policy: default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; img-src 'self'";

    [Test]
    public async Task Die_Richtlinie_ist_auf_Seite_Skripten_und_Wegen_byte_gleich_wie_zuvor_und_ohne_Lockerung()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var seite = await welt.Instanz.Instanz.RufeAsync("/");
        var skriptpfad = Regex.Match(seite.Inhalt, "<script src=\"(/thema-start\\.js\\?v=[0-9a-f]{12})\"></script>").Groups[1].Value;
        Assert.That(skriptpfad, Is.Not.Empty, "index.html nennt thema-start.js versioniert");

        string[] pfade = ["/", "/index.html", "/anmeldung", skriptpfad, "/vorlieben.js", "/anzeige.js", "/api/wer", "/api/instanz"];
        foreach (var pfad in pfade)
        {
            var antwort = await welt.Instanz.Instanz.RufeAsync(pfad);
            Assert.That(antwort.Kopfzeilen, Does.Contain(Richtlinie), pfad);
            Assert.That(antwort.Kopfzeilen, Does.Contain("x-content-type-options: nosniff"), pfad);
            var kopf = string.Join("\n", antwort.Kopfzeilen.Where(zeile => zeile.StartsWith("content-security-policy", StringComparison.Ordinal)));
            Assert.That(kopf, Does.Not.Contain("unsafe-inline").And.Not.Contain("unsafe-eval").And.Not.Contain("nonce-").And.Not.Contain("sha256-")
                .And.Not.Contain("strict-dynamic").And.Not.Contain("*"), pfad);
        }
    }

    [TestCase("/thema-start.js"), TestCase("/vorlieben.js"), TestCase("/anzeige.js")]
    public async Task Die_Skripte_sind_echte_Dateien_ohne_Anmeldung_erreichbar_als_javascript_und_ohne_Personenbezug(string pfad)
    {
        await using var welt = await GegebenMiUndJbAsync();
        await welt.SetzeAsync(welt.Mi, "dunkel");

        var antwort = await welt.Instanz.Instanz.RufeAsync(pfad);

        Assert.That(antwort.Status, Is.EqualTo(200));
        Assert.That(antwort.Kopfzeilen.Any(zeile => zeile.StartsWith("content-type: text/javascript", StringComparison.Ordinal)), Is.True, "nicht text/html: sonst ist es die Startseite");
        Assert.That(antwort.Kopfzeilen, Does.Contain("x-content-type-options: nosniff"));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
        Assert.That(antwort.Inhalt, Does.Not.Contain("<html").And.Not.Contain("\"jb\"").And.Not.Contain("\"mi\"").And.Not.Contain("anmeldename"), "kein Inhalt über eine Person");
        Assert.That(antwort.Inhalt, Does.Contain("kanbanE"));
    }

    [Test]
    public async Task Eine_Adresse_auf_js_ohne_Datei_liefert_wie_bisher_die_Startseite_als_html_und_nie_als_Skript()
    {
        await using var welt = await GegebenMiUndJbAsync();

        var antwort = await welt.Instanz.Instanz.RufeAsync("/thema-starts.js");

        Assert.That(antwort.Kopfzeilen.Any(zeile => zeile.StartsWith("content-type: text/html", StringComparison.Ordinal)), Is.True);
        Assert.That(antwort.Kopfzeilen, Does.Contain("x-content-type-options: nosniff"));
    }
}

using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// B1135 (R00112 K10): der Invariantenprüfer erkennt jede Verletzung von I1 bis I6 und lässt die erlaubten Antworten durch.
[TestFixture]
[Category("I0034")]
public class FehlerforminvariantenTests
{
    private const string Marke = "MARKE-7-3-xyz";
    private const string JsonTyp = "content-type: application/json; charset=utf-8";
    private const string KeinCache = "cache-control: no-store";

    [Test]
    public void Wenn_die_antwort_in_form_ist_dann_gibt_es_keinen_befund()
    {
        var antwort = Fehler(400, "{\"fehler\":\"spalte.ungueltig\"}");

        var befunde = Fehlerinvarianten.Pruefe(Probe(), antwort, "spalte.ungueltig", antwort);

        Assert.That(befunde, Is.Empty);
    }

    [TestCase(422, "{\"fehler\":\"x.y\"}", "I1")]
    [TestCase(500, "{\"fehler\":\"server.fehler\"}", "I1")]
    [TestCase(401, "Unauthorized", "I3")]
    [TestCase(400, "<html><body>Fehler</body></html>", "I3")]
    [TestCase(400, "", "I3")]
    [TestCase(400, "[\"x.y\"]", "I3")]
    [TestCase(400, "{\"details\":\"x\"}", "I3")]
    [TestCase(400, "{\"fehler\":\"x.y\",\"details\":\"x\"}", "I3")]
    [TestCase(400, "{\"fehler\":\"x.y\",\"fehler\":\"x.z\"}", "I3")]
    [TestCase(400, "{\"fehler\":\"X.Y\"}", "I3")]
    [TestCase(400, "{\"fehler\":\"mit leerzeichen\"}", "I3")]
    [TestCase(400, "{\"fehler\":\"\"}", "I3")]
    [TestCase(400, "{\"fehler\":5}", "I3")]
    [TestCase(400, "{\"fehler\":\"x.y\",\"slug\":\"a\"}", "I3")]
    [TestCase(400, "{\"fehler\":\"board.adresse-vergeben\",\"meldung\":\"a\"}", "I3")]
    public void Wenn_die_antwort_die_form_verletzt_dann_meldet_der_pruefer_die_invariante(int status, string koerper, string invariante)
    {
        var antwort = Fehler(status, koerper);

        var befunde = Fehlerinvarianten.Pruefe(Probe(), antwort, "x.y", antwort);

        Assert.That(befunde, Has.Some.StartsWith(invariante), string.Join(" | ", befunde));
    }

    [Test]
    public void Wenn_der_inhaltstyp_nicht_json_ist_dann_meldet_der_pruefer_i2()
    {
        foreach (var typ in new[] { "content-type: text/plain; charset=utf-8", "content-type: application/problem+json", "content-type: text/html" })
        {
            var antwort = new Rohantwort(400, [typ], Encoding.UTF8.GetBytes("{\"fehler\":\"x.y\"}"));

            var befunde = Fehlerinvarianten.Pruefe(Probe(), antwort, "x.y", antwort);

            Assert.That(befunde, Has.Some.StartsWith("I2"), typ);
        }
    }

    [Test]
    public void Wenn_der_cache_kopf_fehlt_oder_anders_ist_dann_meldet_der_pruefer_i2()
    {
        foreach (var kopf in new[] { "cache-control: public, max-age=60", "cache-control: no-cache" })
        {
            var antwort = new Rohantwort(409, [JsonTyp, kopf], Encoding.UTF8.GetBytes("{\"fehler\":\"einrichtung.offen\"}"));

            var befunde = Fehlerinvarianten.Pruefe(Probe(), antwort, "einrichtung.offen", antwort);

            Assert.That(befunde, Has.Some.StartsWith("I2").And.Some.Contain("Cache-Control"), kopf);
        }

        var ohneKopf = new Rohantwort(409, [JsonTyp], Encoding.UTF8.GetBytes("{\"fehler\":\"einrichtung.offen\"}"));
        Assert.That(Fehlerinvarianten.Pruefe(Probe(), ohneKopf, "einrichtung.offen", ohneKopf), Has.Some.Contain("Cache-Control"));
    }

    [Test]
    public void Wenn_der_code_nicht_dem_grund_der_zeile_gleicht_oder_die_zeile_fehlt_dann_meldet_der_pruefer_i4()
    {
        var antwort = Fehler(400, "{\"fehler\":\"x.y\"}");

        var anderer = Fehlerinvarianten.Pruefe(Probe(), antwort, "x.z", antwort);
        var ohneZeile = Fehlerinvarianten.Pruefe(Probe(), antwort, null, antwort);

        Assert.That(anderer, Has.Some.StartsWith("I4"));
        Assert.That(ohneZeile, Has.Some.StartsWith("I4"));
    }

    [TestCase("{\"fehler\":\"x.y\",\"meldung\":\"MARKE-7-3-xyz\"}")]
    [TestCase("{\"fehler\":\"x.y\"} MARKE-7-3-XYZ")]
    [TestCase("{\"fehler\":\"x.y\"} System.InvalidOperationException: Fehler bei C:\\x\\y.cs:12")]
    [TestCase("{\"fehler\":\"x.y\"} SELECT * FROM Boards")]
    [TestCase("{\"fehler\":\"x.y\"}    at KanbanE.Web.Foo()")]
    public void Wenn_der_koerper_marke_oder_ausnahmetext_traegt_dann_meldet_der_pruefer_i5(string koerper)
    {
        var antwort = Fehler(400, koerper);

        var befunde = Fehlerinvarianten.Pruefe(Probe(), antwort, "x.y", antwort);

        Assert.That(befunde, Has.Some.StartsWith("I5"), string.Join(" | ", befunde));
    }

    [Test]
    public void Wenn_ein_antwortkopf_die_marke_traegt_dann_meldet_der_pruefer_i5()
    {
        var antwort = new Rohantwort(400, [JsonTyp, KeinCache, $"location: https://x/{Marke}"], Encoding.UTF8.GetBytes("{\"fehler\":\"x.y\"}"));

        var befunde = Fehlerinvarianten.Pruefe(Probe(), antwort, "x.y", antwort);

        Assert.That(befunde, Has.Some.StartsWith("I5"));
    }

    [Test]
    public void Wenn_die_wiederholung_anders_antwortet_dann_meldet_der_pruefer_i6()
    {
        var erste = Fehler(400, "{\"fehler\":\"x.y\"}");

        var anderer = Fehlerinvarianten.Pruefe(Probe(), erste, "x.y", Fehler(400, "{\"fehler\":\"x.z\"}"));
        var anderesStatus = Fehlerinvarianten.Pruefe(Probe(), erste, "x.y", Fehler(404, "{\"fehler\":\"x.y\"}"));
        var andereKoepfe = Fehlerinvarianten.Pruefe(Probe(), erste, "x.y", new Rohantwort(400, [JsonTyp, KeinCache, "allow: GET"], erste.Koerper));

        Assert.That(anderer, Has.Some.StartsWith("I6"));
        Assert.That(anderesStatus, Has.Some.StartsWith("I6"));
        Assert.That(andereKoepfe, Has.Some.StartsWith("I6"));
    }

    [Test]
    public void Wenn_die_antwort_head_ohne_koerper_ist_dann_gibt_es_keinen_befund_zum_koerper()
    {
        var antwort = new Rohantwort(400, [JsonTyp, KeinCache], []);
        var head = Probe() with { Methode = "HEAD" };

        var befunde = Fehlerinvarianten.Pruefe(head, antwort, null, antwort);

        Assert.That(befunde, Is.Empty);
    }

    [Test]
    public void Wenn_die_antwort_429_mit_wartezeit_ist_dann_gibt_es_keinen_befund_auch_wenn_die_wiederholung_abweicht()
    {
        var antwort = Fehler(429, "{\"fehler\":\"anmeldung.warten\",\"wartezeitSekunden\":3}");
        var spaeter = Fehler(429, "{\"fehler\":\"anmeldung.warten\",\"wartezeitSekunden\":2}");

        var befunde = Fehlerinvarianten.Pruefe(Probe(), antwort, "anmeldung.warten", spaeter);

        Assert.That(befunde, Is.Empty);
    }

    [Test]
    public void Wenn_die_antwort_kein_fehler_ist_dann_prueft_der_pruefer_nichts()
    {
        var antwort = new Rohantwort(200, ["content-type: text/html"], Encoding.UTF8.GetBytes("<html>"));

        Assert.That(Fehlerinvarianten.Pruefe(Probe(), antwort, null, null), Is.Empty);
    }

    [TestCase("board.adresse-vergeben", "slug")]
    [TestCase("remote.verwendet", "anwendungen")]
    [TestCase("anwendung.verwendet", "aufgaben")]
    [TestCase("anwendung.gebunden", "boards")]
    [TestCase("anwendung.gebunden", "archiviert")]
    [TestCase("zustaendige.stillgelegt", "kuerzel")]
    [TestCase("remote.basis-zugangsdaten", "meldung")]
    [TestCase("anmeldung.warten", "wartezeitSekunden")]
    [TestCase("passwort.warten", "wartezeitSekunden")]
    [TestCase("spalte.nicht-leer", "karten")]
    public void Wenn_ein_zusatzfeld_an_seinem_code_steht_dann_ist_es_erlaubt(string code, string feld)
    {
        Assert.That(Zusatzfelder.Verstoss(code, feld), Is.Null);
    }

    [TestCase("board.adresse-vergeben", "details")]
    [TestCase("board.adresse-vergeben", "meldung")]
    [TestCase("board.titel-leer", "slug")]
    [TestCase("anmeldung.ungueltig", "wartezeitSekunden")]
    [TestCase("remote.verwendet", "aufgaben")]
    [TestCase("anwendung.verwendet", "boards")]
    [TestCase("anwendung.gebunden", "aufgaben")]
    [TestCase("spalte.letzte", "karten")]
    public void Wenn_ein_zusatzfeld_ausserhalb_der_liste_oder_an_einem_anderen_code_steht_dann_ist_es_ein_verstoss(string code, string feld)
    {
        Assert.That(Zusatzfelder.Verstoss(code, feld), Is.Not.Null);
    }

    private static Fehlerprobe Probe() =>
        new(new Fehlerweg("GET", "/api/probe", "auch-key", false, false, [], []), "Pfadwert abc", "GET", "/api/probe", null, null, Ausweisart.Sitzung, Marke);

    private static Rohantwort Fehler(int status, string koerper) => new(status, [JsonTyp, KeinCache], Encoding.UTF8.GetBytes(koerper));
}

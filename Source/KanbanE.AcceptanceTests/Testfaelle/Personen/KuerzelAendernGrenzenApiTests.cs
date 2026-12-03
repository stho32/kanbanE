using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// Angriffsmatrix I0199, Muss-Zeilen an der Grenze des Wegs: A3 (Passwortpflicht), A4 (Herkunft), A5 (Reihenfolge), A7 (Kopf und
// Abfrage sind kein Recht), A8 (Antwortköpfe), A9 (Methoden), N3/N7 (Körper), P4 (doppelt kodiert), H5 (Protokoll ohne Eingabe).
// Jede Abweisung prüft danach, dass pk weiter pk heißt; Positivkontrolle ist derselbe Weg für den Superadmin.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KuerzelAendernGrenzenApiTests
{
    // Review-Befund (Sollte): die Oberfläche liest das Recht zum Kürzelwechsel aus einem eigenen Feld, nicht aus darfSignalePflegen.
    [Test]
    public async Task Wenn_wer_gefragt_wird_dann_nennt_darfKuerzelAendern_den_Superadmin_mit_Sitzung_allein()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        var key = await welt.KeyDesSuperadminAsync();

        var superadmin = KuerzelApi.Felder(await welt.WerAsync(welt.Superadmin));
        var mi = KuerzelApi.Felder(await welt.WerAsync(welt.Mi));
        var mitKey = KuerzelApi.Felder(await welt.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/wer", Autorisierung: key, Accept: "application/json")));

        Assert.That(superadmin["darfKuerzelAendern"].ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.True));
        Assert.That(mi["darfKuerzelAendern"].ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.False));
        Assert.That(mitKey["darfKuerzelAendern"].ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.False), "ein Key ändert nie ein Kürzel");
    }

    [Test]
    public async Task A3_A4_A5_A7_Wenn_Pflicht_fremde_Herkunft_oder_vorgebliches_Recht_kommen_dann_403_vor_Koerper_und_Datenbank()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        var pflicht = await welt.SitzungUnterPasswortpflichtAsync("pw");
        var bestaetigt = KuerzelApi.Bestaetigt("pko");

        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(KuerzelApi.Wechsel("pk", bestaetigt, pflicht)), 403, "passwort.wechsel-erforderlich");
        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(KuerzelApi.Folgen("pk", "pko", pflicht)), 403, "passwort.wechsel-erforderlich");
        foreach (var herkunft in new[] { "https://boese.example", "null" })
        {
            KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(KuerzelApi.Wechsel("pk", bestaetigt, welt.Superadmin, herkunft: herkunft)), 403,
                "herkunft.unzulaessig");
        }

        var zuGross = new string(' ', 1024 * 1024);
        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(KuerzelApi.Wechsel("PK%20", zuGross, welt.Mi, inhaltstyp: "text/plain")), 403, "recht.fehlt");
        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(KuerzelApi.Wechsel("pk", """{"neu":"Ü","istSuperadmin":true}""", welt.Mi)), 403, "recht.fehlt");
        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(new Apianfrage(HttpMethod.Get, KuerzelApi.Folgenweg("pk", "pko") + "&superadmin=true",
            Cookie: welt.Mi, Zusatzkoepfe: [new("X-KanbanE-Wer", "sa"), new("X-Forwarded-User", "sa")])), 403, "recht.fehlt");

        Assert.That(await welt.PersonenMitKuerzelAsync("pk"), Has.Count.EqualTo(1));
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("pk", "pko", "Prüfagent");
    }

    [Test]
    public async Task A5_N3_N7_Wenn_der_Superadmin_falsche_Koerper_sendet_dann_415_413_oder_400_anfrage_ungueltig_und_nichts_aendert_sich()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");

        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(KuerzelApi.Wechsel("pk", KuerzelApi.Bestaetigt("pko"), welt.Superadmin, inhaltstyp: "text/plain")),
            415, "anfrage.kein-json");
        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(KuerzelApi.Wechsel("pk", new string(' ', 16385), welt.Superadmin)), 413, "anfrage.zu-gross");
        var falsche = new[]
        {
            """{"neu":5,"bestaetigt":true}""", """{"neu":["pq"],"bestaetigt":true}""", """{"neu":null,"bestaetigt":true}""", """{"bestaetigt":true}""",
            """{"neu":"pq","neu":"sa","bestaetigt":true}""", "[]", "kein json", """{"neu":"pq","bestaetigt":true,"personId":1}""",
            """{"neu":"pq","bestaetigt":true,"kuerzel":"sa"}""", """{"neu":"pq","bestaetigt":true,"name":"X","art":"human"}"""
        };
        foreach (var koerper in falsche)
        {
            KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("pk", koerper, welt.Superadmin), 400, "anfrage.ungueltig");
        }

        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/personen/pk/kuerzel-folgen?neu=pq&neu=sa",
            Cookie: welt.Superadmin, Accept: "application/json")), 400, "anfrage.ungueltig");
        KuerzelAendern.PruefeAbgewiesen(await welt.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/personen/pk/kuerzel-folgen",
            Cookie: welt.Superadmin, Accept: "application/json")), 400, "anfrage.ungueltig");
        Assert.That(await welt.PersonenMitKuerzelAsync("pk"), Has.Count.EqualTo(1));
        Assert.That(await welt.PersonenMitKuerzelAsync("pq"), Is.Empty);
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("pk", "pq", "Prüfagent");
    }

    [Test]
    public async Task A8_A9_P4_Wenn_Methoden_Pfade_und_Koepfe_abgetastet_werden_dann_schreibt_nur_PUT_und_jede_Antwort_ist_nicht_speicherbar()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");

        var antworten = new List<Rohantwort>();
        foreach (var methode in new[] { "GET", "POST", "PATCH", "DELETE" })
        {
            var antwort = await welt.SendeRohAsync(methode, "/api/personen/pk/kuerzel", welt.Superadmin, methode == "GET" ? null : KuerzelApi.Bestaetigt("pko"));
            Assert.That(antwort.Status, Is.AnyOf(404, 405), methode);
            antworten.Add(antwort);
        }

        foreach (var methode in new[] { "PUT", "POST" })
        {
            Assert.That((await welt.SendeRohAsync(methode, "/api/personen/pk/kuerzel-folgen?neu=pko", welt.Superadmin, KuerzelApi.Bestaetigt("pko"))).Status,
                Is.AnyOf(404, 405), methode);
        }

        var lesendMitBestaetigung = await welt.SendeRohAsync("GET", "/api/personen/pk/kuerzel-folgen?neu=pko&bestaetigt=true", welt.Superadmin);
        Assert.That(lesendMitBestaetigung.Status, Is.EqualTo(200), "ein GET liest nur");
        foreach (var ziel in new[] { "/api/personen/p%256b/kuerzel-folgen?neu=pko", "/api/personen/pk%2F/kuerzel-folgen?neu=pko",
                     "/api/personen/%EF%BD%90%EF%BD%8B/kuerzel-folgen?neu=pko", "/api/personen/pk%20/kuerzel-folgen?neu=pko" })
        {
            var antwort = await welt.SendeRohAsync("GET", ziel, welt.Superadmin);
            Assert.That(antwort.Status, Is.EqualTo(404), ziel);
            antworten.Add(antwort);
        }

        antworten.Add(lesendMitBestaetigung);
        antworten.Add(await welt.SendeRohAsync("PUT", "/api/personen/pk/kuerzel", welt.Mi, KuerzelApi.Bestaetigt("pko")));
        antworten.Add(await welt.SendeRohAsync("PUT", "/api/personen/pk/kuerzel", welt.Superadmin, KuerzelApi.Bestaetigt("mi")));
        foreach (var antwort in antworten.Where(antwort => antwort.Status != 405))
        {
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"), antwort.Status.ToString());
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff"), antwort.Status.ToString());
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("access-control-allow"), antwort.Status.ToString());
        }

        Assert.That(antworten.Select(antwort => antwort.Status), Does.Contain(403).And.Contain(409).And.Contain(200), "Positivkontrolle der Abtastung");
        Assert.That(await welt.PersonenMitKuerzelAsync("pk"), Has.Count.EqualTo(1), "keine Methode außer bestätigtem PUT schreibt");
    }

    [Test]
    public async Task H5_Wenn_eine_Marke_als_neues_Kuerzel_und_im_Pfad_gesendet_wird_dann_steht_sie_nie_im_Protokoll()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        const string marke = "Marke202x";
        var gesendet = new List<string>
        {
            KuerzelApi.Folgenweg("pk", marke), KuerzelApi.Folgenweg(marke, "pko"), KuerzelApi.Folgenweg("mark202x", marke)
        };

        KuerzelAendern.PruefeAbgewiesen(await welt.FolgenAsync("pk", marke, welt.Superadmin), 400, "kuerzel.ungueltig");
        KuerzelAendern.PruefeAbgewiesen(await welt.FolgenAsync(marke, "pko", welt.Superadmin), 404, "person.unbekannt");
        KuerzelAendern.PruefeAbgewiesen(await welt.FolgenAsync("mark202x", marke, welt.Mi), 403, "recht.fehlt");
        KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("pk", KuerzelApi.Bestaetigt(marke), welt.Superadmin), 400, "kuerzel.ungueltig");
        await welt.WennDerSuperadminAendertUndBestaetigtAsync("pk", "pko", "Prüfagent");
        var protokoll = await welt.ProtokollNachDemBeendenAsync();

        bool EnthaeltMarke(string zeile) => zeile.Contains("arke202x", StringComparison.Ordinal);
        Assert.That(protokoll.Where(EnthaeltMarke), Is.Empty);
        Assert.That(gesendet.Count(EnthaeltMarke), Is.EqualTo(3), "Positivkontrolle: die Marke stand in den gesendeten Wegen");
        Assert.That(protokoll.Count(zeile => zeile.Contains("person.kuerzel-geaendert", StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(1),
            "Positivkontrolle: das Protokoll wurde gelesen");
        Assert.That(Encoding.UTF8.GetByteCount(string.Concat(protokoll)), Is.GreaterThan(0));
    }
}

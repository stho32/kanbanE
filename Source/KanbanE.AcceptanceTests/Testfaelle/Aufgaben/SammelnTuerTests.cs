using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00144 (Angriffsmatrix I0036 A2–A9, B8, C10, J1–J4, K1–K3): die Tür des Sammelwegs über HTTP gegen das echte Programm — Methode, Pfadform, Kodierung, Herkunft, Ausweis und Key,
// Wer-Kopf, Antwortform, Protokoll und Endpunktbeschreibung. Wo der Einzelweg das Orakel ist, steht er daneben.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SammelnTuerTests
{
    private const string Marke = "ZZ-Marke-I0036-";
    private static readonly string Lang = new('x', 201);

    [Test]
    public async Task A2_Wenn_jb_unter_Passwortpflicht_sammelt_dann_antwortet_der_Sammelweg_byte_gleich_dem_Einzelweg_und_nichts_wird_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.GegebenJbStehtUnterPasswortpflichtAsync();
        var vorher = await fall.FelderbestandVonAsync(fall.Login);

        var einzel = await fall.WennFelderGesendetWerdenAsync(jb, fall.Login, new { titel = "Neu" });
        var sammel = await fall.WennSammelGesendetWirdAsync(jb, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Neu\"")));

        Assert.That(einzel.Inhalt, Does.Contain("passwort.wechsel-erforderlich"), "Positivkontrolle: der Einzelweg weist ab");
        Assert.That((sammel.Status, sammel.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)), "byte-gleich, ohne Index und ohne Kenntnis der Aufgaben");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo(vorher));
    }

    [Test]
    public async Task A4_Wenn_eine_andere_Methode_den_Pfad_trifft_dann_405_mit_Allow_GET_PATCH_POST_und_Override_Koepfe_wirken_nicht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""));

        foreach (var methode in new[] { HttpMethod.Put, HttpMethod.Delete })
        {
            var antwort = await fall.WennMitMethodeAufDenSammelpfadGerufenWirdAsync(methode, mi, koerper);
            var allow = antwort.Kopfzeilen.Single(zeile => zeile.StartsWith("allow:", StringComparison.OrdinalIgnoreCase))["allow:".Length..]
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Order(StringComparer.Ordinal);
            Assert.That(antwort.Status, Is.EqualTo(405), methode.Method);
            Assert.That(allow, Is.EqualTo(new[] { "GET", "PATCH", "POST" }), methode.Method);
        }

        var postMitOverride = await fall.WennMitMethodeAufDenSammelpfadGerufenWirdAsync(HttpMethod.Post, mi, koerper, zusatzkoepfe: [new("X-HTTP-Method-Override", "PATCH")]);
        var getMitOverride = await fall.WennMitMethodeAufDenSammelpfadGerufenWirdAsync(HttpMethod.Get, mi, null, zusatzkoepfe: [new("X-HTTP-Method-Override", "PATCH")]);
        var postMitAbfrage = await fall.WennMitMethodeAufDenSammelpfadGerufenWirdAsync(HttpMethod.Post, mi, koerper, ziel: "/api/aufgaben?_method=PATCH");

        Assert.That(postMitOverride.Status, Is.InRange(400, 499), "ein POST bleibt das Anlegen; sein Körper ist keine Anlage");
        Assert.That(getMitOverride.Status, Is.EqualTo(200), "ein GET bleibt die Liste");
        Assert.That(postMitAbfrage.Status, Is.InRange(400, 499));
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke), "nie als Sammelaufruf gelesen");
    }

    [TestCase("/api/aufgaben/")]
    [TestCase("//api/aufgaben")]
    [TestCase("/api/Aufgaben")]
    [TestCase("/api/AUFGABEN")]
    [TestCase("/api/aufgaben%2F")]
    [TestCase("/api/aufgaben%2f")]
    [TestCase("/api/aufgaben.json")]
    [TestCase("/api/aufgaben/.")]
    [TestCase("/api/aufgaben/%2e%2e/aufgaben")]
    [TestCase("/api/aufgaben;x=1")]
    [TestCase("/api/./aufgaben")]
    [TestCase("/api/x/../aufgaben/")]
    [TestCase("/api/%61ufgaben/")]
    [TestCase("/api/aufgaben%00")]
    [TestCase("/api/aufgaben%20")]
    public async Task A5_Wenn_der_Pfad_anders_geschrieben_ist_dann_gelten_dieselben_Regeln_oder_es_wird_abgewiesen_und_nichts_geschrieben(string ziel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var koerper = AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""));
        var vorher = await fall.FelderbestandVonAsync(fall.Login);
        var jbPlain = await fall.WennSammelGesendetWirdAsync(jb, koerper);
        var ohnePlain = await fall.WennSammelGesendetWirdAsync(null, koerper);

        var ohneAusweis = await fall.WennSammelRohGesendetWirdAsync(ziel, "", koerper, ohneCookie: true);
        var alsJb = await fall.WennSammelRohGesendetWirdAsync(ziel, jb, koerper);
        var alsMi = await fall.WennSammelRohGesendetWirdAsync(ziel, mi, koerper);

        Assert.That(new[] { ohneAusweis.Status, alsJb.Status, alsMi.Status }, Is.All.Not.EqualTo(500), ziel);
        if (alsMi.Status == 200)
        {
            Assert.That((ohneAusweis.Status, Encoding.UTF8.GetString(ohneAusweis.Koerper)), Is.EqualTo((ohnePlain.Status, ohnePlain.Inhalt)), $"{ziel}: dieselbe Regel ohne Ausweis");
            Assert.That((alsJb.Status, Encoding.UTF8.GetString(alsJb.Koerper)), Is.EqualTo((jbPlain.Status, jbPlain.Inhalt)), $"{ziel}: dieselbe Regel für jb");
        }
        else
        {
            Assert.That(new[] { ohneAusweis.Status, alsJb.Status }, Is.All.Not.EqualTo(200), ziel);
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo(vorher), $"{ziel}: nichts geschrieben (Status {alsMi.Status})");
        }
    }

    [Test]
    public async Task A5_Wenn_der_Pfad_eine_Abfrage_traegt_dann_wird_sie_ignoriert_und_wirkt_nicht_als_Eintrag()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.WennSammelRohGesendetWirdAsync($"/api/aufgaben?aenderungen=x&version=9&aufgabe={fall.Rechnung}", mi,
            AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\"")));

        Assert.That(antwort.Status, Is.EqualTo(200), Encoding.UTF8.GetString(antwort.Koerper));
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain(Marke));
        Assert.That(await fall.FelderbestandVonAsync(fall.Rechnung), Does.Not.Contain(Marke), "die Aufgabe der Abfrage ist unberührt");
    }

    [Test]
    public async Task A7_Wenn_der_Koerper_gzip_gepackt_ist_dann_wird_er_nie_entpackt_und_ist_kein_Json()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var klar = Encoding.UTF8.GetBytes(AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\"")));
        using var gepackt = new MemoryStream();
        await using (var gzip = new GZipStream(gepackt, CompressionLevel.Optimal, leaveOpen: true))
        {
            await gzip.WriteAsync(klar);
        }

        foreach (var kodierung in new[] { "gzip", "br", "deflate", "gzip, gzip" })
        {
            var antwort = await fall.WennSammelBytesMitKoepfenGesendetWirdAsync(mi, gepackt.ToArray(), [new("Content-Encoding", kodierung)]);
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 400, "anfrage.ungueltig");
        }

        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke));
    }

    [Test]
    public async Task A8_Wenn_die_Herkunft_fremd_ist_dann_antwortet_der_Sammelweg_wie_der_Einzelweg_und_schreibt_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.FelderbestandVonAsync(fall.Login);

        foreach (var herkunft in new[] { "https://boese.example", "null", "https://localhost:1" })
        {
            var einzel = await fall.WennGeaendertWirdAsync(mi, fall.Login.ToString(), $"{{\"titel\":\"{Marke}\"}}", herkunft: herkunft);
            var sammel = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\"")), herkunft: herkunft);

            Assert.That(einzel.Status, Is.EqualTo(403), $"{herkunft}: Positivkontrolle, der Einzelweg weist ab");
            Assert.That((sammel.Status, sammel.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)), herkunft);
        }

        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo(vorher));
    }

    [Test]
    public async Task B8_K2_Wenn_ein_Key_ohne_Bearbeitungsrecht_sammelt_dann_403_mit_Index_wie_die_Sitzung_und_der_Key_von_mi_schreibt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.JbAsync();
        var jbKey = await GegebenKeyVonAsync(fall, jb);
        var miKey = await fall.GegebenMiHatEinenKeyAsync();
        var koerper = AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""));

        var mitSitzung = await fall.WennSammelGesendetWirdAsync(jb, koerper);
        var mitKey = await fall.WennSammelGesendetWirdAsync(null, koerper, autorisierung: jbKey);
        var miMitKey = await fall.WennSammelGesendetWirdAsync(null, koerper, autorisierung: miKey);

        var einzel = await fall.WennGeaendertWirdAsync(jb, fall.Login.ToString(), $"{{\"titel\":\"{Marke}\"}}");

        Assert.That((einzel.Status, einzel.Inhalt), Is.EqualTo((403, """{"fehler":"recht.fehlt"}""")), "Positivkontrolle: jb ist auf Entwicklung nur eingeladen");
        Assert.That((mitSitzung.Status, mitSitzung.Inhalt), Is.EqualTo((403, """{"fehler":"recht.fehlt","eintrag":0}""")));
        Assert.That((mitKey.Status, mitKey.Inhalt), Is.EqualTo((mitSitzung.Status, mitSitzung.Inhalt)), "ein Key ohne Recht sieht dasselbe wie die Sitzung");
        Assert.That(miMitKey.Status, Is.EqualTo(200), miMitKey.Inhalt);
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain(Marke));
    }

    [Test]
    public async Task K2_Wenn_der_Key_von_mi_alles_oder_nichts_und_die_Grenzen_wiederholt_dann_antwortet_er_wie_die_Sitzung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var faelle = new Dictionary<string, string>
        {
            ["gültig"] = "{SUFFIX}",
            ["dritter ungültig"] = AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Neu\""), (fall.Rechnung, "\"titel\":\"B\""), (fall.Gehalt, $"\"titel\":\"{Lang}\"")),
            ["unbekannte Aufgabe"] = AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Neu\""), (Guid.NewGuid(), "\"titel\":\"B\"")),
            ["doppelt"] = AufgabeLesen.Sammelkoerper((fall.Login, ""), (fall.Login, "")),
            ["veraltet"] = AufgabeLesen.Sammelkoerper((fall.Login, "\"version\":99,\"titel\":\"X\"")),
            ["klasse unbekannt"] = AufgabeLesen.Sammelkoerper((fall.Login, "\"klasse\":\"gibt-es-nicht\"")),
            ["leer"] = "{\"aenderungen\":[]}",
            ["5001"] = "{\"aenderungen\":[" + string.Join(',', Enumerable.Repeat("{}", 5001)) + "]}",
            ["kein Objekt"] = "{\"aenderungen\":[1]}",
            ["kaputt"] = "{\"aenderungen\":["
        };

        foreach (var (name, koerper) in faelle)
        {
            string Gueltig(string suffix) => AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"Gleich {suffix}\""), (fall.Rechnung, $"\"labels\":[\"{suffix}\"]"));
            var mitSitzung = await fall.WennSammelGesendetWirdAsync(mi, koerper == "{SUFFIX}" ? Gueltig("sitzung") : koerper);
            var mitKey = await fall.WennSammelGesendetWirdAsync(null, koerper == "{SUFFIX}" ? Gueltig("key") : koerper, autorisierung: key);

            Assert.That(mitKey.Status, Is.EqualTo(mitSitzung.Status), name);
            Assert.That(Regex.Replace(mitKey.Inhalt, "\"version\":\\d+", "\"version\":N"), Is.EqualTo(Regex.Replace(mitSitzung.Inhalt, "\"version\":\\d+", "\"version\":N")), name);
        }
    }

    [Test]
    public async Task A9_K3_Wenn_ein_Agent_ueber_den_Key_von_mi_sammelt_dann_tragen_alle_Historienzeilen_den_Benutzer_mi_und_die_Person_entw()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var a = await LegeAnAsync(fall, "entw", "Eins");
        var b = await LegeAnAsync(fall, "entw", "Zwei");
        var koerper = AufgabeLesen.Sammelkoerper((a, "\"titel\":\"A neu\",\"labels\":[\"ui\"],\"faellig\":\"2026-12-24\""), (b, "\"titel\":\"B neu\",\"beschreibung\":\"Text\""));

        var antwort = await fall.RufeAsync("PATCH", "/api/aufgaben", koerper, "entw");

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var zeilen = await fall.LiesTextAsync($"""
            SELECT STRING_AGG(CAST(CONCAT(b.Anmeldename, '/', p.Kuerzel) AS NVARCHAR(MAX)), ',')
              FROM dbo.AufgabeEreignis e
              JOIN dbo.Benutzer        b ON b.Id = e.BenutzerId
              JOIN dbo.Person          p ON p.Id = e.PersonId
             WHERE e.AufgabeId IN ('{a}', '{b}')
               AND e.Art IN ('aufgabe.titel', 'aufgabe.labels', 'aufgabe.faellig', 'aufgabe.beschreibung');
            """);
        Assert.That(zeilen.Split(','), Has.Length.EqualTo(5).And.All.EqualTo("mi/entw"), "jede Zeile, nicht nur die erste: " + zeilen);
    }

    [Test]
    public async Task A9_Wenn_der_Wer_Kopf_falsch_ist_dann_weist_der_Sammelweg_wie_der_Einzelweg_ab_und_schreibt_nichts()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var a = await LegeAnAsync(fall, "entw", "Eins");
        var vorher = await fall.Keys.ZustandAsync();

        foreach (var kuerzel in new[] { "jb", "xyz", "ENTW", "entw,alt" })
        {
            var einzel = await fall.RufeAsync("PATCH", $"/api/aufgaben/{a}", "{\"titel\":\"Neu\"}", kuerzel);
            var sammel = await fall.RufeAsync("PATCH", "/api/aufgaben", AufgabeLesen.Sammelkoerper((a, "\"titel\":\"Neu\"")), kuerzel);

            Assert.That(einzel.Status, Is.InRange(400, 403), $"{kuerzel}: Positivkontrolle");
            Assert.That((sammel.Status, sammel.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)), kuerzel);
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task C10_J1_Wenn_gesammelt_und_abgewiesen_wird_dann_steht_kein_Wert_und_keine_Kennung_im_Protokoll_aber_Art_und_Zahlen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var fremd = Guid.NewGuid();

        var gut = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}Titel\",\"beschreibung\":\"{Marke}Text\",\"labels\":[\"{Marke}Label\"]"),
            (fall.Rechnung, $"\"titel\":\"{Marke}Zwei\"")));
        var ungueltig = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}{new string('x', 201)}\"")));
        var unbekannt = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fremd, $"\"titel\":\"{Marke}Fremd\"")));
        var ohneRecht = await fall.WennSammelGesendetWirdAsync(jb, AufgabeLesen.Sammelkoerper((fall.Gehalt, $"\"titel\":\"{Marke}Jb\"")));
        var kaputt = await fall.WennSammelGesendetWirdAsync(mi, $"{{\"aenderungen\":[{{\"aufgabe\":\"{fall.Login}\",\"titel\":\"{Marke}Kaputt\"");

        Assert.That((gut.Status, ungueltig.Status, unbekannt.Status, ohneRecht.Status, kaputt.Status), Is.EqualTo((200, 400, 404, 404, 400)));
        var alle = fall.GanzesProtokoll();
        var sammelzeilen = alle.Where(zeile => zeile.Contains("\"ereignis\":\"sammel.", StringComparison.Ordinal) || zeile.Contains("\"ereignis\":\"anfrage.", StringComparison.Ordinal)).ToList();
        Assert.That(alle.Any(zeile => zeile.Contains("sammel.geschrieben", StringComparison.Ordinal)), Is.True, "Positivkontrolle: das Protokoll nennt die Sammelzeile");
        Assert.That(alle.Any(zeile => zeile.Contains("sammel.abgewiesen", StringComparison.Ordinal)), Is.True, "Positivkontrolle: und die Abweisung");
        Assert.That(sammelzeilen, Has.Count.GreaterThanOrEqualTo(5), "Positivkontrolle: Sammel- und Anfragezeilen sind da");
        Assert.That(alle.Where(zeile => zeile.Contains(Marke, StringComparison.OrdinalIgnoreCase)), Is.Empty, "kein Wert aus dem Körper steht irgendwo im Protokoll");
        Assert.That(alle.Where(zeile => zeile.Contains(fremd.ToString(), StringComparison.OrdinalIgnoreCase)), Is.Empty, "die unbekannte Kennung steht nirgends");
        foreach (var verboten in new[] { fall.Login.ToString(), fall.Rechnung.ToString(), fall.Gehalt.ToString() })
        {
            Assert.That(sammelzeilen.Where(zeile => zeile.Contains(verboten, StringComparison.OrdinalIgnoreCase)), Is.Empty, $"'{verboten}' steht in keiner Sammel- oder Anfragezeile");
        }
    }

    [Test]
    public async Task J3_J4_Wenn_gesammelt_wird_dann_ist_die_Antwort_nur_aufgaben_mit_aufgabe_version_geaendert_und_kleingeschriebener_Kennung_und_Fehler_tragen_no_store()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var gross = fall.Login.ToString().ToUpperInvariant();

        var antwort = await fall.WennSammelGesendetWirdAsync(mi, $"{{\"aenderungen\":[{{\"aufgabe\":\"{gross}\",\"titel\":\"Neu\"}},{{\"aufgabe\":\"{fall.Rechnung.ToString().ToUpperInvariant()}\"}}]}}");
        var doppelt = await fall.WennSammelGesendetWirdAsync(mi, $"{{\"aenderungen\":[{{\"aufgabe\":\"{gross}\"}},{{\"aufgabe\":\"{fall.Login}\"}}]}}");
        var fehlt = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((Guid.NewGuid(), "\"titel\":\"x\"")));

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        AufgabeLesen.DannIstNichtZwischengespeichert(antwort);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartsWith("content-type: application/json"));
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(AufgabeLesen.Felder(json.RootElement), Is.EqualTo(new[] { "aufgaben" }));
        var zeilen = json.RootElement.GetProperty("aufgaben").EnumerateArray().ToArray();
        Assert.That(zeilen.Select(AufgabeLesen.Felder), Is.All.EqualTo(new[] { "aufgabe", "geaendert", "version" }));
        Assert.That(zeilen.Select(zeile => zeile.GetProperty("aufgabe").GetString()), Is.EqualTo(new[] { fall.Login.ToString("D"), fall.Rechnung.ToString("D") }), "kleingeschrieben, mit Bindestrichen");
        Assert.That(zeilen.Select(zeile => zeile.GetProperty("geaendert").GetBoolean()), Is.EqualTo(new[] { true, false }));
        Assert.That((doppelt.Status, doppelt.Inhalt), Is.EqualTo((400, """{"fehler":"sammel.doppelt","eintrag":1}""")), "dieselbe Kennung in zwei Schreibweisen ist doppelt");
        AufgabeLesen.DannIstNichtZwischengespeichert(doppelt);
        AufgabeLesen.DannIstNichtZwischengespeichert(fehlt);
        Assert.That(AufgabeLesen.Felder(JsonDocument.Parse(fehlt.Inhalt).RootElement), Is.EqualTo(new[] { "eintrag", "fehler" }));
    }

    [Test]
    public async Task I2_I7_Wenn_gesammelt_wird_dann_meldet_der_echte_Strom_je_Board_eine_Meldung_mit_Zahl_und_ohne_Kennung_und_Inhalt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        Stromrahmen? beiEntwicklung = null;
        Stromrahmen? beiPersonal = null;
        Apiantwort? antwort = null;

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                antwort = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}A\""), (fall.Rechnung, $"\"titel\":\"{Marke}B\"")));
                beiEntwicklung = await liesEntwicklung();
                beiPersonal = await liesPersonal();
            });
        });

        Assert.That(antwort!.Status, Is.EqualTo(200), antwort.Inhalt);
        foreach (var (rahmen, zahl) in new[] { (beiEntwicklung, 2), (beiPersonal, 1) })
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgaben.geaendert"));
            using var json = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(AufgabeLesen.Felder(json.RootElement), Is.EqualTo(new[] { "art", "board", "id", "zahl", "zeit" }), "nur Weckruf-Felder, keine Kennung");
            Assert.That(json.RootElement.GetProperty("zahl").GetInt32(), Is.EqualTo(zahl));
            Assert.That(rahmen.Daten, Does.Not.Contain(Marke).And.Not.Contain(fall.Login.ToString()).And.Not.Contain(fall.Rechnung.ToString()));
        }
    }

    [Test]
    public async Task K1_Wenn_die_Endpunkte_gelesen_werden_dann_steht_PATCH_aufgaben_mit_Zugang_Wirkung_Mindeststufe_und_kurzer_Zusammenfassung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var kurz = await fall.WennDieEndpunkteGelesenWerdenAsync();
        var voll = await fall.WennDieEndpunkteGelesenWerdenAsync("?format=voll");

        Assert.That((kurz.Status, voll.Status), Is.EqualTo((200, 200)));
        var kurzeintrag = Eintrag(kurz.Inhalt);
        var volleintrag = Eintrag(voll.Inhalt);
        Assert.That(kurzeintrag.GetProperty("anonym").GetString(), Is.EqualTo("nein"));
        Assert.That(kurzeintrag.GetProperty("zugangsgrenze").GetString(), Is.EqualTo("auch-key"));
        Assert.That(kurzeintrag.GetProperty("wirkung").GetString(), Is.EqualTo("aufgabe"));
        Assert.That(kurzeintrag.GetProperty("mindeststufe").GetString(), Is.EqualTo("bearbeiten"));
        var zusammenfassung = volleintrag.GetProperty("zusammenfassung").GetString()!;
        Assert.That(zusammenfassung, Does.Contain("5000").And.Contain("Transaktion"), zusammenfassung);
        Assert.That(zusammenfassung.Length, Is.LessThanOrEqualTo(170));
        TestContext.Out.WriteLine($"MASS K1 Kurzform {kurz.Koerperbytes.Length} B (Grenze 24576), Vollform {voll.Koerperbytes.Length} B (Grenze 49152)");
        Assert.That(kurz.Koerperbytes.Length, Is.InRange(1, 24_576));
        Assert.That(voll.Koerperbytes.Length, Is.InRange(1, 49_152));
    }

    [Test]
    public async Task K2_Wenn_das_Dokument_gelesen_wird_dann_beschreibt_es_Koerper_Antwort_und_Fehler_des_Sammelwegs_mit_Index()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var dokument = await LiesDokumentAsync(fall);

        var operation = dokument.GetProperty("paths").GetProperty("/api/aufgaben").GetProperty("patch");
        var text = operation.GetRawText();
        Assert.That(text, Does.Contain("aenderungen").And.Contain("sammel.doppelt").And.Contain("sammel.zu-gross").And.Contain("sammel.leer"));
        foreach (var status in new[] { "200", "400", "403", "404", "409", "413", "415" })
        {
            Assert.That(operation.GetProperty("responses").TryGetProperty(status, out _), Is.True, $"Antwort {status} ist beschrieben");
        }
    }

    private static async Task<JsonElement> LiesDokumentAsync(AufgabeLesen fall)
    {
        var antwort = await fall.WennMitMethodeAufDenSammelpfadGerufenWirdAsync(HttpMethod.Get, null, null, ziel: "/api/openapi.json");
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    private static JsonElement Eintrag(string inhalt) =>
        JsonDocument.Parse(inhalt).RootElement.GetProperty("endpunkte").EnumerateArray()
            .Single(eintrag => eintrag.GetProperty("methode").GetString() == "PATCH" && eintrag.GetProperty("pfad").GetString() == "/api/aufgaben").Clone();

    private static async Task<string> GegebenKeyVonAsync(AufgabeLesen fall, string cookie)
    {
        var angelegt = await new ApiKeyApi(fall.Instanz).LegeAnAsync("jbkey", cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        return "Bearer " + JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("schluessel").GetString();
    }

    private static async Task<Guid> LegeAnAsync(AlsAgent fall, string kuerzel, string titel)
    {
        var antwort = await fall.LegeAufgabeAnAsync(titel, kuerzel);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("id").GetGuid();
    }
}

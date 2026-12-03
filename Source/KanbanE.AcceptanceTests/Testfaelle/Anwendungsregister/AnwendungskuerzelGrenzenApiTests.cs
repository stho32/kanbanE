using System.Collections.Immutable;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// Angriffsmatrix I0201 an der Grenze der beiden neuen Wege (echtes Programm, rohes Request-Target): A1–A8 (Recht, Orakel, Reihenfolge,
// Methoden), P1–P5 und P7 (Kürzel im Pfad), P8/P9 (abgelöstes Kürzel an der Herkunft), Z2 (Zählung nur für den Superadmin).
// „Byte-gleich“ heißt: Status, Köpfe außer Date, Rumpf und Länge der Antwort sind für alle Ziele dieselben.
[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelGrenzenApiTests
{
    private const string Rumpf = """{"neu":"x1","bestaetigt":true}""";
    private const string KeinRecht = """{"fehler":"recht.fehlt"}""";
    private const string Unbekannt = """{"fehler":"anwendung.unbekannt"}""";
    private static readonly ImmutableArray<string> Ziele = ["kd", "gw", "zz", "KD", "kd%20", "5", "kx"];

    [Test]
    public async Task A1_A6_Z2_Wenn_kein_Superadmin_fragt_dann_antwortet_jedes_Ziel_byte_gleich_und_Geheimes_aendert_nichts()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var mi = await welt.MiAsync();
        var jb = await welt.JbAsync();
        var vorher = await welt.StandAsync();

        var abdruck = await ErwarteGleicheAbdruckeAsync(welt, [mi, jb], Ziele, 403, KeinRecht);
        var vorgeblich = await welt.RohAnwendungenAsync("PUT", "/api/anwendungen/kd/kuerzel", mi, """{"neu":"x1","bestaetigt":true,"istSuperadmin":true}""",
            "X-Forwarded-User: sa", "X-KanbanE-Wer: sa");
        var abfrage = await welt.RohAnwendungenAsync("GET", "/api/anwendungen/kd/kuerzel-folgen?neu=x1&superadmin=true", mi, null,
            "X-Forwarded-User: sa");
        Assert.That(AufgabeLesen.Abdruck(vorgeblich), Is.EqualTo(abdruck.Wechsel), "A6: Kopf, Abfrage und Körper sind kein Recht");
        Assert.That(AufgabeLesen.Abdruck(abfrage), Is.EqualTo(abdruck.Folgen), "A6");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));

        await welt.SetzeGeheimeAufgabeOhneKdAsync();
        var ohneGeheimes = await ErwarteGleicheAbdruckeAsync(welt, [mi, jb], Ziele, 403, KeinRecht);
        Assert.That(ohneGeheimes, Is.EqualTo(abdruck), "Z2: Erwähnung und Herkunft auf „Personal“ ändern die Antwort nicht");

        Assert.That((await welt.WechselAsync(welt.Superadmin, "kd", "kx")).Status, Is.EqualTo(200), "Positivkontrolle: derselbe Weg gelingt für den Superadmin");
        var abgeloest = await ErwarteGleicheAbdruckeAsync(welt, [mi, jb], ["kd", "kx"], 403, KeinRecht);
        Assert.That(abgeloest, Is.EqualTo(abdruck), "A1: auch das abgelöste Kürzel und das neue unterscheiden sich nicht");
    }

    [Test]
    public async Task A2_A3_Wenn_nur_ein_Key_keine_Anmeldung_oder_Passwortpflicht_vorliegt_dann_bleiben_beide_Wege_je_Ausweis_gleich_geschlossen()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var vorher = await welt.StandAsync();
        var superadminKey = await welt.KeyDesSuperadminAsync();
        var agentKey = await welt.GegebenMiHatEinenKeyAsync();
        var keyAbweisung = """{"fehler":"anmeldung.sitzung-erforderlich"}""";

        await ErwarteGleicheAbdruckeAsync(welt, [null], Ziele, 403, keyAbweisung, superadminKey);
        await ErwarteGleicheAbdruckeAsync(welt, [null], Ziele, 403, keyAbweisung, agentKey);
        await ErwarteGleicheAbdruckeAsync(welt, [null], Ziele, 401, """{"fehler":"anmeldung.erforderlich"}""");
        var pflichtJb = await welt.GegebenJbStehtUnterPasswortpflichtAsync();
        var pflicht = """{"fehler":"passwort.wechsel-erforderlich"}""";
        await ErwarteGleicheAbdruckeAsync(welt, [pflichtJb], Ziele, 403, pflicht);
        var pflichtSuperadmin = await welt.GegebenDerSuperadminStehtUnterPasswortpflichtAsync();
        await ErwarteGleicheAbdruckeAsync(welt, [pflichtSuperadmin], Ziele, 403, pflicht);
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "nie 200, nie eine Zahl, nichts geschrieben");
    }

    [Test]
    public async Task A4_Wenn_die_Herkunft_fremd_ist_dann_403_vor_Ausweis_und_Recht_und_nichts_wird_geschrieben()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var mi = await welt.MiAsync();
        var vorher = await welt.StandAsync();
        var fremd = """{"fehler":"herkunft.unzulaessig"}""";

        foreach (var kopf in new[] { "Origin: https://boese.example", "Origin: null", "Sec-Fetch-Site: cross-site" })
        {
            foreach (var cookie in new string?[] { welt.Superadmin, mi, null })
            {
                var antwort = await welt.RohAnwendungenAsync("PUT", "/api/anwendungen/kd/kuerzel", cookie, Rumpf, kopf);
                Assert.That((antwort.Status, AufgabeLesen.Text(antwort)), Is.EqualTo((403, fremd)), $"{kopf} / {cookie is null}");
            }
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
        var kontrolle = await welt.RohAnwendungenAsync("PUT", "/api/anwendungen/kd/kuerzel", welt.Superadmin, """{"neu":"kx","bestaetigt":true}""");
        Assert.That(kontrolle.Status, Is.EqualTo(200), "Positivkontrolle ohne Origin");
    }

    [Test]
    public async Task A5_Wenn_mehrere_Pruefungen_scheitern_dann_gilt_die_Reihenfolge_und_dem_Unberechtigten_wird_der_Koerper_nicht_gelesen()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var mi = await welt.MiAsync();
        var key = await welt.KeyDesSuperadminAsync();
        var vorher = await welt.StandAsync();
        const string unbekannt = "/api/anwendungen/KD%20/kuerzel";
        var zuGross = new string('x', 16385);

        foreach (var (cookie, autorisierung, status, code) in new (string? Cookie, string? Autorisierung, int Status, string Code)[]
                 {
                     (null, null, 401, "anmeldung.erforderlich"),
                     (null, key, 403, "anmeldung.sitzung-erforderlich"),
                     (mi, null, 403, "recht.fehlt")
                 })
        {
            var kopf = autorisierung is null ? Array.Empty<string>() : [$"Authorization: {autorisierung}"];
            foreach (var (typ, koerper) in new[] { ("application/json", zuGross), ("text/plain", "kein Json"), ("application/json", """{"neu":"Ü"}""") })
            {
                var antwort = await SendeMitTypAsync(welt, unbekannt, cookie, typ, koerper, kopf);
                Assert.That((antwort.Status, AufgabeLesen.Text(antwort)), Is.EqualTo((status, $"{{\"fehler\":\"{code}\"}}")), typ);
            }
        }

        Assert.That(await welt.NurKopfOhneRumpfAsync(mi, "/api/anwendungen/KD%20/kuerzel", 1000), Does.Contain("403"),
            "A5: dem Unberechtigten antwortet der Server, ohne den angekündigten Körper abzuwarten");
        Assert.CatchAsync<OperationCanceledException>(() => welt.NurKopfOhneRumpfAsync(welt.Superadmin, "/api/anwendungen/KD%20/kuerzel", 1000),
            "Positivkontrolle: dem Superadmin gegenüber wartet der Server auf den Körper");

        var sa = welt.Superadmin;
        foreach (var (pfad, typ, koerper, status, code) in new[]
                 {
                     (unbekannt, "application/json", zuGross, 413, "anfrage.zu-gross"),
                     (unbekannt, "text/plain", Rumpf, 415, "anfrage.kein-json"),
                     (unbekannt, "application/json", """{"neu":5,"bestaetigt":true}""", 400, "anfrage.ungueltig"),
                     (unbekannt, "application/json", """{"neu":"Ü","bestaetigt":true}""", 404, "anwendung.unbekannt"),
                     ("/api/anwendungen/kd/kuerzel", "application/json", """{"neu":"Ü","bestaetigt":true}""", 400, "anwendung.kuerzel-ungueltig"),
                     ("/api/anwendungen/kd/kuerzel", "application/json", """{"neu":"kd","bestaetigt":true}""", 400, "kuerzel.unveraendert"),
                     ("/api/anwendungen/kd/kuerzel", "application/json", """{"neu":"gw"}""", 409, "anwendung.kuerzel-vergeben"),
                     ("/api/anwendungen/kd/kuerzel", "application/json", """{"neu":"kx"}""", 400, "kuerzel.unbestaetigt")
                 })
        {
            var antwort = await SendeMitTypAsync(welt, pfad, sa, typ, koerper, []);
            Assert.That((antwort.Status, AufgabeLesen.Text(antwort)), Is.EqualTo((status, $"{{\"fehler\":\"{code}\"}}")), $"{pfad} {koerper.Length}");
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "nichts davon schreibt");
    }

    [Test]
    public async Task A8_Wenn_Methoden_Umleitungen_und_Abfragen_abgetastet_werden_dann_schreibt_nur_der_bestaetigte_PUT()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var vorher = await welt.StandAsync();
        var sa = welt.Superadmin;

        foreach (var methode in new[] { "GET", "HEAD", "POST", "PATCH", "DELETE" })
        {
            var antwort = await welt.RohAnwendungenAsync(methode, "/api/anwendungen/kd/kuerzel", sa, methode is "GET" or "HEAD" ? null : Rumpf);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), methode);
        }

        foreach (var ziel in new[] { "/api/anwendungen/kd/kuerzel", "/api/anwendungen/kd/kuerzel?_method=PUT" })
        {
            var umleitung = await welt.RohAnwendungenAsync("POST", ziel, sa, Rumpf, "X-HTTP-Method-Override: PUT");
            Assert.That(umleitung.Status, Is.AnyOf(404, 405), ziel);
        }

        foreach (var methode in new[] { "PUT", "POST" })
        {
            var antwort = await welt.RohAnwendungenAsync(methode, "/api/anwendungen/kd/kuerzel-folgen?neu=kx", sa, Rumpf);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), methode);
        }

        var lesend = await welt.RohAnwendungenAsync("GET", "/api/anwendungen/kd/kuerzel-folgen?neu=kx&bestaetigt=true", sa);
        Assert.That(lesend.Status, Is.EqualTo(200), "ein GET zählt nur");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "kein GET und keine umgeleitete Methode schreibt");
        Assert.That((await welt.RohAnwendungenAsync("PUT", "/api/anwendungen/kd/kuerzel", sa, """{"neu":"kx","bestaetigt":true}""")).Status,
            Is.EqualTo(200), "Positivkontrolle");
    }

    [Test]
    public async Task P1_bis_P5_P7_Wenn_das_Kuerzel_im_Pfad_nicht_genau_ein_gespeichertes_ist_dann_404_wie_unbekannt_und_nichts_aendert_sich()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var sa = welt.Superadmin;
        var vorher = await welt.StandAsync();
        var folgenOhne = await welt.RohAnwendungenAsync("GET", "/api/anwendungen/zz/kuerzel-folgen?neu=kx", sa);
        var wechselOhne = await welt.RohAnwendungenAsync("PUT", "/api/anwendungen/zz/kuerzel", sa, """{"neu":"kx","bestaetigt":true}""");
        Assert.That((folgenOhne.Status, AufgabeLesen.Text(folgenOhne)), Is.EqualTo((404, Unbekannt)));
        var kuerzelUnbekannt = new[]
        {
            "KD", "Kd", "kD", "kd%20", "%20kd", "kd+", "kd%09", "kd%0A", "kd%C2%A0", "kd%E2%80%8B", "%EF%BD%8B%EF%BD%84", "k%C4%91", "k%D0%B4",
            "kd%CC%81", "kdabcdefX", new string('k', 1000), "k%2564", "2", "3"
        };

        foreach (var ziel in kuerzelUnbekannt)
        {
            var folgen = await welt.RohAnwendungenAsync("GET", $"/api/anwendungen/{ziel}/kuerzel-folgen?neu=kx", sa);
            var wechsel = await welt.RohAnwendungenAsync("PUT", $"/api/anwendungen/{ziel}/kuerzel", sa, """{"neu":"kx","bestaetigt":true}""");
            Assert.That(AufgabeLesen.Abdruck(folgen), Is.EqualTo(AufgabeLesen.Abdruck(folgenOhne)), $"Folgen {ziel}");
            Assert.That(AufgabeLesen.Abdruck(wechsel), Is.EqualTo(AufgabeLesen.Abdruck(wechselOhne)), $"Wechsel {ziel}");
        }

        foreach (var ziel in new[] { "kd%00", "kd%2F", "kd%2Fx", "" })
        {
            foreach (var (methode, rumpf, weg) in new[] { ("GET", (string?)null, "kuerzel-folgen?neu=kx"), ("PUT", Rumpf, "kuerzel") })
            {
                var antwort = await welt.RohAnwendungenAsync(methode, $"/api/anwendungen/{ziel}/{weg}", sa, rumpf);
                Assert.That(antwort.Status, Is.AnyOf(400, 404), $"{methode} „{ziel}“");
            }
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "P1–P5: kein Pfadkürzel dieser Reihe trifft eine Anwendung");

        var fuenf = await welt.RohAnwendungenAsync("GET", "/api/anwendungen/5/kuerzel-folgen?neu=fuenf", sa);
        Assert.That(fuenf.Status, Is.EqualTo(200), "P7: „5“ ist das Kürzel der Anwendung mit Id 2");
        var umbenannt = await welt.RohAnwendungenAsync("PUT", "/api/anwendungen/5/kuerzel", sa, """{"neu":"fuenf","bestaetigt":true}""");
        Assert.That(umbenannt.Status, Is.EqualTo(200), AufgabeLesen.Text(umbenannt));
        Assert.That(await welt.AnwendungIdVonAsync("fuenf"), Is.EqualTo(2));
        Assert.That(await welt.AnwendungIdVonAsync("kd"), Is.EqualTo(3), "P7: weder 2 noch 3 lösten über die Id auf");
    }

    [Test]
    public async Task P8_P9_Wenn_ein_Agent_mit_Key_nach_dem_Wechsel_das_alte_Kuerzel_in_Varianten_sendet_dann_wird_nichts_geschrieben()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var agent = await welt.MiAsync(); // Herkunft setzen und entfernen verlangt heute eine Sitzung (kein Key-Weg bis I0031)
        Assert.That((await welt.WechselAsync(welt.Superadmin, "kd", "kx")).Status, Is.EqualTo(200));
        var vorher = await welt.HerkunftsbestandVonAsync(welt.Login);
        var abgewiesen = new[] { "herkunft.ungueltig", "herkunft.anwendung-unbekannt" };

        foreach (var element in new[] { "KD%3AI0008", "kd%20%3AI0008", "%EF%BD%8B%EF%BD%84%3AI0008", "kdabcdefX%3AI1", "kd%3AI0008", "kd%3AI0007" })
        {
            foreach (var methode in new[] { "PUT", "DELETE" })
            {
                var antwort = await welt.WennHerkunftGerufenWirdAsync(methode, agent, AufgabeLesen.Herkunftsweg(welt.Login, element));
                Assert.That(antwort.Status, Is.EqualTo(400), $"{methode} {element}");
                Assert.That(abgewiesen.Select(code => $"{{\"fehler\":\"{code}\"}}"), Does.Contain(AufgabeLesen.Text(antwort)), $"{methode} {element}");
            }
        }

        Assert.That(await welt.HerkunftsbestandVonAsync(welt.Login), Is.EqualTo(vorher), "P8/P9: nichts geschrieben");
        var gesetzt = await welt.WennHerkunftGerufenWirdAsync("PUT", agent, AufgabeLesen.Herkunftsweg(welt.Login, "kx%3AI0020"));
        var entfernt = await welt.WennHerkunftGerufenWirdAsync("DELETE", agent, AufgabeLesen.Herkunftsweg(welt.Login, "kx%3AI0020"));
        Assert.That((gesetzt.Status, entfernt.Status), Is.EqualTo((200, 200)), "Positivkontrolle: das aktuelle Kürzel gelingt dem Agenten");
    }

    private static async Task<(string Folgen, string Wechsel)> ErwarteGleicheAbdruckeAsync(AufgabeLesen welt, IReadOnlyList<string?> cookies,
        IReadOnlyList<string> ziele, int status, string rumpf, string? autorisierung = null)
    {
        var folgen = new HashSet<string>();
        var wechsel = new HashSet<string>();
        var kopf = autorisierung is null ? Array.Empty<string>() : [$"Authorization: {autorisierung}"];
        foreach (var cookie in cookies)
        {
            foreach (var ziel in ziele)
            {
                var lesen = await welt.RohAnwendungenAsync("GET", $"/api/anwendungen/{ziel}/kuerzel-folgen?neu=x1", cookie, null, kopf);
                var schreiben = await welt.RohAnwendungenAsync("PUT", $"/api/anwendungen/{ziel}/kuerzel", cookie, Rumpf, kopf);
                foreach (var antwort in new[] { lesen, schreiben })
                {
                    Assert.That((antwort.Status, AufgabeLesen.Text(antwort)), Is.EqualTo((status, rumpf)), $"{ziel}");
                    Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
                }

                folgen.Add(AufgabeLesen.Abdruck(lesen));
                wechsel.Add(AufgabeLesen.Abdruck(schreiben));
            }
        }

        Assert.That(folgen, Has.Count.EqualTo(1), "alle Ziele und Akteure antworten byte-gleich (Folgen)");
        Assert.That(wechsel, Has.Count.EqualTo(1), "alle Ziele und Akteure antworten byte-gleich (Wechsel)");
        return (folgen.Single(), wechsel.Single());
    }

    private static Task<Rohantwort> SendeMitTypAsync(AufgabeLesen welt, string pfad, string? cookie, string typ, string koerper, string[] kopf)
    {
        var zeilen = new List<string>(kopf) { $"Content-Type: {typ}" };
        if (cookie is not null)
        {
            zeilen.Add($"Cookie: {cookie}");
        }

        return welt.SendeRohAsync("PUT", pfad, zeilen, koerper);
    }
}

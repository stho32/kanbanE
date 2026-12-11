using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00059 über das echte Programm (B0678, B0681; Angriffsmatrix I0206 K1–K3, A1–A12, P1–P8, K4–K10, Z1–Z9, W1, W4, E1–E5, N2, N5, N6, H1–H3, F1, F3, F4, O8):
// jede Abweisung mit Positivkontrolle desselben Wegs und der Prüfung „Zustand unverändert“ (Zeilenzahl und Prüfsumme je Tabelle).
[TestFixture]
[Category("Akzeptanz")]
public sealed class AnmeldungEinrichtenApiTests
{
    private const string Art = "benutzer.anmeldung-eingerichtet";

    [Test]
    public async Task K1_US1_E5_H1_Wenn_der_Superadmin_pk_die_Anmeldung_pkoch_einrichtet_dann_antwortet_der_Weg_mit_drei_Feldern_und_die_Person_bleibt_dieselbe()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var personenVorher = await welt.AnzahlPersonenAsync();
        var zustaendigeErste = await welt.ZustaendigeAsync(AnmeldungEinrichten.ErsteAufgabe);

        var antwort = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        var felder = AnmeldungApi.Felder(antwort);
        Assert.That(felder.Keys, Is.EquivalentTo(new[] { "kuerzel", "anmeldename", "wiedereingerichtet" }), "weder Id noch Name noch Passwort noch Passwortpflicht");
        Assert.That((felder["kuerzel"].GetString(), felder["anmeldename"].GetString(), felder["wiedereingerichtet"].GetBoolean()), Is.EqualTo(("pk", "pkoch", false)));
        Assert.That(antwort.Inhalt, Does.Not.Contain(AnmeldungEinrichten.Erstpasswort));
        PruefeKoepfe(antwort);
        Assert.That(await welt.AnzahlPersonenAsync(), Is.EqualTo(personenVorher), "keine neue Person");
        Assert.That(await welt.BenutzerzeileAsync("pk"), Is.EqualTo("pkoch|0|1|offen"), "kein Superadmin, Passwortpflicht gesetzt");
        Assert.That(await welt.ZustaendigeAsync(AnmeldungEinrichten.ErsteAufgabe), Is.EqualTo(zustaendigeErste).And.EqualTo("mi,pk"));
        Assert.That(await welt.ZustaendigeAsync(AnmeldungEinrichten.ZweiteAufgabe), Is.EqualTo("mi,pk"));
        var ereignisse = (await welt.EreignisseAsync()).Split(';').Where(zeile => zeile.StartsWith(Art, StringComparison.Ordinal)).ToList();
        Assert.That(ereignisse, Is.EqualTo(new[] { $"{Art}|sa|pk|{{\"wiedereingerichtet\":false}}" }), "genau ein Ereignis, ohne Kürzel, Anmeldename oder Name im Wert");
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task US2_E1_E2_E4_Wenn_pkoch_sich_mit_dem_Erstpasswort_anmeldet_dann_muss_er_das_Passwort_wechseln_und_sieht_danach_nur_mit_Recht_seine_Aufgaben()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var cookie = await welt.RichtePkEinUndMeldeAnAsync("pkoch");
        var zweiteSitzung = await welt.MeldeAnAsync("pkoch", AnmeldungEinrichten.Erstpasswort);

        var wer = await welt.WerAsync(cookie);
        Assert.That(wer.Status, Is.EqualTo(200), wer.Inhalt);
        Assert.That(JsonDocument.Parse(wer.Inhalt).RootElement.GetProperty("mussPasswortAendern").GetBoolean(), Is.True);
        foreach (var (methode, pfad, koerper) in new[]
                 {
                     ("GET", "/api/personen", (string?)null), ("GET", "/api/boards/entwicklung", null), ("GET", "/api/boards", null),
                     ("POST", "/api/keys", """{"name":"Probe"}"""), ("POST", "/api/personen/qa/anmeldung", AnmeldungApi.Koerper("qaname", AnmeldungEinrichten.Erstpasswort))
                 })
        {
            var antwort = await welt.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, koerper, koerper is null ? null : "application/json", cookie));
            AnmeldungEinrichten.PruefeAbgewiesen(antwort, 403, "passwort.wechsel-erforderlich");
        }

        Assert.That(await welt.AnzahlBenutzerzeilenAsync("qa"), Is.EqualTo(0));
        var wechsel = await welt.WechselAsync(cookie, AnmeldungEinrichten.Erstpasswort, "eigenes-passwort-4711");
        Assert.That(wechsel.Status, Is.EqualTo(204), wechsel.Inhalt);
        Assert.That((await welt.AnmeldungAsync("pkoch", AnmeldungEinrichten.Erstpasswort)).Status, Is.EqualTo(401), "das Erstpasswort gilt nicht mehr");
        Assert.That((await welt.WerAsync(zweiteSitzung)).Status, Is.EqualTo(401), "der Wechsel beendet jede andere Sitzung, auch die mit dem Erstpasswort eröffnete");
        Assert.That((await welt.WerAsync(cookie)).Status, Is.EqualTo(200), "die wechselnde Sitzung bleibt");

        var ohneRecht = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards/entwicklung", Cookie: cookie));
        Assert.That(ohneRecht.Status, Is.AnyOf(403, 404), "zuständig ist kein Recht: pk sieht nichts, bevor mi ihm ein Recht gibt");
        var aufgabeOhneRecht = await welt.LiesAufgabeAsync(cookie, AnmeldungEinrichten.ErsteAufgabe);
        Assert.That(aufgabeOhneRecht.Status, Is.AnyOf(403, 404));
        await welt.GegebenMiGibtPkDasRechtBearbeitenAsync();
        Assert.That((await welt.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards/entwicklung", Cookie: cookie))).Status, Is.EqualTo(200));
        Assert.That(await welt.ZustaendigeAnAsync(cookie, AnmeldungEinrichten.ErsteAufgabe), Is.EquivalentTo(new[] { "pk", "mi" }));
        Assert.That(await welt.ZustaendigeAnAsync(cookie, AnmeldungEinrichten.ZweiteAufgabe), Is.EquivalentTo(new[] { "pk", "mi" }));
        Assert.That(await welt.BenutzerzeileAsync("pk"), Does.StartWith("pkoch|0|0|"), "nach dem Wechsel ohne Passwortpflicht");
    }

    [Test]
    public async Task A1_A2_A7_A11_Wenn_mi_den_Weg_ruft_dann_ist_die_Antwort_fuer_jedes_Ziel_und_jeden_Koerper_byte_gleich_403_und_der_Koerper_bleibt_ungelesen()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var vorher = await welt.StandAsync();
        var gueltig = AnmeldungApi.Koerper("pkoch", AnmeldungEinrichten.Erstpasswort);
        var antworten = new List<Rohantwort>();

        foreach (var ziel in new[] { "pk", "jb", "entw", "hk", "tk", "sa", "mi", "zz", "PK", "pk%20", "k1" })
        {
            antworten.Add(await welt.SendeRohAsync("POST", $"/api/personen/{ziel}/anmeldung", welt.Mi, gueltig));
        }

        foreach (var koerper in new[] { "kaputt{", "", "[]", new string(' ', 1024 * 1024) })
        {
            antworten.Add(await welt.SendeRohAsync("POST", "/api/personen/pk/anmeldung", welt.Mi, koerper));
        }

        antworten.Add(await welt.SendeRohAsync("POST", "/api/personen/pk/anmeldung", welt.Mi, new string(' ', 1024 * 1024), "Content-Type: text/plain"));
        var gestueckelt = await welt.SendeAsync(AnmeldungApi.Sende("pk", new string(' ', 1024 * 1024), welt.Mi) with { Gestueckelt = true });
        foreach (var kopf in new[] { "X-Superadmin: 1", "X-Forwarded-User: superadmin", "X-KanbanE-Wer: sa" })
        {
            antworten.Add(await welt.SendeRohAsync("POST", "/api/personen/pk/anmeldung?superadmin=true&istSuperadmin=true", welt.Mi, gueltig, kopf));
        }

        antworten.Add(await welt.SendeRohAsync("POST", "/api/personen/pk/anmeldung", welt.Mi, """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","istSuperadmin":true}"""));
        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(403));
        Assert.That(antworten.Select(antwort => System.Text.Encoding.UTF8.GetString(antwort.Koerper)).Distinct().ToArray(),
            Is.EqualTo(new[] { """{"fehler":"recht.fehlt"}""" }), "Recht vor Pfadkürzel, Person, Zustand und Körper: kein 404, 409, 413, 415 oder 400 für mi");
        Assert.That(antworten.Select(antwort => string.Join("\n", antwort.VergleichbareKopfzeilen)).Distinct().Count(), Is.EqualTo(1), "auch die Köpfe sind byte-gleich");
        Assert.That(gestueckelt.Status, Is.EqualTo(403), "1 MiB chunked: nie 413");
        AnmeldungEinrichten.PruefeAbgewiesen(gestueckelt, 403, "recht.fehlt");
        PruefeKoepfe(gestueckelt);
        Assert.That(antworten[0].Kopfzeilen, Has.None.StartWith("access-control-allow"));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));

        var kontrolle = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);
        Assert.That(kontrolle.Status, Is.EqualTo(201), "Positivkontrolle: derselbe Aufruf mit dem Recht");
    }

    [Test]
    public async Task A3_A4_A5_A6_Wenn_Key_Pflicht_fremde_Herkunft_oder_keine_Anmeldung_kommen_dann_401_oder_403_vor_Koerper_und_Datenbank()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var keyDesSuperadmins = await welt.KeyAsync(welt.Superadmin, "einrichten-probe");
        var keyVonMi = await welt.KeyAsync(welt.Mi, "einrichten-probe-mi");
        var pflicht = await welt.SitzungUnterPasswortpflichtAsync("pw");
        var vorher = await welt.StandAsync();

        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, null), 401, "anmeldung.erforderlich");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, "kanbanE-sitzung=kaputt"), 401, "anmeldung.erforderlich");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, null, keyDesSuperadmins), 403, "anmeldung.sitzung-erforderlich");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, null, keyVonMi), 403, "anmeldung.sitzung-erforderlich");
        var mitCookieMiUndKeySuperadmin = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Mi, keyDesSuperadmins);
        Assert.That(mitCookieMiUndKeySuperadmin.Status, Is.Not.EqualTo(201), "nie 201 für mi, auch wenn der Key dem Superadmin gehört");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, pflicht), 403, "passwort.wechsel-erforderlich");
        foreach (var herkunft in new[] { "https://boese.example", "null" })
        {
            AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin, herkunft: herkunft), 403, "herkunft.unzulaessig");
        }

        var nurSecFetch = await welt.SendeRohAsync("POST", "/api/personen/pk/anmeldung", welt.Superadmin, AnmeldungApi.Koerper("pkoch", AnmeldungEinrichten.Erstpasswort),
            "Sec-Fetch-Site: cross-site");
        Assert.That(nurSecFetch.Status, Is.EqualTo(403));
        var formular = await welt.SendeRohAsync("POST", "/api/personen/pk/anmeldung", welt.Superadmin, "anmeldename=pkoch&passwort=Erstpasswort-2026",
            "Content-Type: text/plain", "Origin: https://boese.example");
        Assert.That(formular.Status, Is.EqualTo(403));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "keine Abweisung schreibt");

        var eigeneHerkunft = await welt.RichteEinAsync("qa", "qaname", AnmeldungEinrichten.Erstpasswort, welt.Superadmin, herkunft: welt.Instanz.Adresse);
        Assert.That(eigeneHerkunft.Status, Is.EqualTo(201), "Positivkontrolle: Origin der eigenen Instanz");
        var ohneOrigin = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);
        Assert.That(ohneOrigin.Status, Is.EqualTo(201), "Positivkontrolle: ohne Origin und mit Sitzung");

        var pkSitzung = await welt.MeldeAnAsync("pkoch", AnmeldungEinrichten.Erstpasswort);
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("k1", "k1name", AnmeldungEinrichten.Erstpasswort, pkSitzung), 403, "passwort.wechsel-erforderlich");
        await welt.WechselAsync(pkSitzung, AnmeldungEinrichten.Erstpasswort, "eigenes-passwort-4711");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("k1", "k1name", AnmeldungEinrichten.Erstpasswort, pkSitzung), 403, "recht.fehlt");

        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(welt.Verbindung, "superadmin");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("k1", "k1name", AnmeldungEinrichten.Erstpasswort, welt.Superadmin), 403, "passwort.wechsel-erforderlich");
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("k1"), Is.EqualTo(0));
    }

    [Test]
    public async Task A4_Wenn_der_Benutzer_des_Cookies_geloescht_wurde_dann_ist_der_Aufruf_401_wie_ohne_Anmeldung()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var geloescht = await welt.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", welt.Superadmin));
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);

        var antwort = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Jb);

        AnmeldungEinrichten.PruefeAbgewiesen(antwort, 401, "anmeldung.erforderlich");
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("pk"), Is.EqualTo(0));
    }

    [Test]
    public async Task Z2_Z6_Z8_Wenn_die_Person_nicht_Zustand_1_ist_dann_antwortet_der_Weg_je_Code_byte_gleich_und_nichts_aendert_sich()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var vorher = await welt.StandAsync();
        var jbVorher = await welt.BenutzerzeileAsync("jb");
        var erwartet = new (string Ziel, int Status, string Code)[]
        {
            ("hk", 409, "person.stillgelegt"), ("jb", 409, "person.hat-benutzer"), ("sa", 409, "person.hat-benutzer"), ("mi", 409, "person.hat-benutzer"),
            ("tk", 409, "benutzer.geloescht"), ("entw", 409, "person.ist-agent"), ("arch", 409, "person.ist-agent"), ("7", 409, "person.ist-agent"),
            ("zz", 404, "person.unbekannt"), ("PK", 404, "person.unbekannt")
        };

        var antworten = new List<(string Ziel, Apiantwort Antwort)>();
        foreach (var (ziel, status, code) in erwartet)
        {
            var antwort = await welt.RichteEinAsync(ziel, "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);
            Assert.That((antwort.Status, AnmeldungApi.Fehlercode(antwort)), Is.EqualTo((status, code)), $"Ziel {ziel}: {antwort.Inhalt}");
            Assert.That(antwort.Inhalt, Is.EqualTo($$"""{"fehler":"{{code}}"}"""), "der Rumpf nennt nur den Code, kein Echo");
            PruefeKoepfe(antwort);
            antworten.Add((ziel, antwort));
        }

        Assert.That(antworten.Single(a => a.Ziel == "jb").Antwort.Inhalt, Is.EqualTo(antworten.Single(a => a.Ziel == "sa").Antwort.Inhalt), "kein Hinweis „Superadmin“ im Rumpf");
        Assert.That(antworten.Single(a => a.Ziel == "entw").Antwort.Inhalt, Is.EqualTo(antworten.Single(a => a.Ziel == "arch").Antwort.Inhalt), "kein Hinweis „stillgelegt“ im Rumpf");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "keine Benutzerzeile, kein Ereignis, keine Sitzung");
        Assert.That(await welt.BenutzerzeileAsync("jb"), Is.EqualTo(jbVorher), "das Passwort eines Bestehenden bleibt");
        var kontrolle = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);
        Assert.That(kontrolle.Status, Is.EqualTo(201), "Positivkontrolle");
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task A9_K4_K5_K6_K7_K8_K9_K10_Wenn_Koerper_oder_Form_verletzt_sind_dann_gilt_die_Reihenfolge_und_nichts_wird_geschrieben()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var vorher = await welt.StandAsync();
        var gueltigerKoerper = AnmeldungApi.Koerper("pkoch", AnmeldungEinrichten.Erstpasswort);

        foreach (var name in new[] { "p koch", " pkoch", "pkoch ", "-pkoch", "pkoch.", ".pkoch", new string('a', 65), "", "pkoch\n", "pköch", "рkoch", "ｐkoch", "p/koch", ".." })
        {
            var antwort = await welt.SendeAsync(AnmeldungApi.Richte("pk", name, AnmeldungEinrichten.Erstpasswort, welt.Superadmin));
            AnmeldungEinrichten.PruefeAbgewiesen(antwort, 400, "anmeldename.ungueltig");
            Assert.That(antwort.Inhalt, Is.EqualTo("""{"fehler":"anmeldename.ungueltig"}"""));
        }

        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch", new string('x', 11), welt.Superadmin), 400, "passwort.zu-kurz");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch", new string('x', 129), welt.Superadmin), 400, "passwort.zu-lang");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "p koch", "kurz", welt.Superadmin), 400, "anmeldename.ungueltig");
        foreach (var koerper in new[]
                 {
                     """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","istSuperadmin":true}""", """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","mussPasswortAendern":false}""",
                     """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","kuerzel":"jb"}""", """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","personId":4}""",
                     """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","name":"X"}""", """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","art":"agent"}""",
                     """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","benutzerId":2}""", """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","wiedereingerichtet":true}""",
                     """{"anmeldename":"pkoch","anmeldename":"jbauer","passwort":"Erstpasswort-2026"}""", """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","passwort":"anderes-passwort-12"}""",
                     """{"anmeldename":1,"passwort":"Erstpasswort-2026"}""", """{"anmeldename":true,"passwort":"Erstpasswort-2026"}""", """{"anmeldename":["pkoch"],"passwort":"Erstpasswort-2026"}""",
                     """{"anmeldename":{"a":1},"passwort":"Erstpasswort-2026"}""", """{"anmeldename":null,"passwort":"Erstpasswort-2026"}""", """{"passwort":"Erstpasswort-2026"}""",
                     """{"anmeldename":"pkoch","passwort":12345678901234}""", """{"anmeldename":"pkoch","passwort":null}""", """{"anmeldename":"pkoch"}""",
                     """{"anmeldename":"pkoch","passwort":"\ud83dabcdefghijkl"}""", """{"Anmeldename":"pkoch","Passwort":"Erstpasswort-2026"}""", "{}", "[]", "null", "\"x\"", "kein json", ""
                 })
        {
            var antwort = await welt.SendeAsync(AnmeldungApi.Sende("pk", koerper, welt.Superadmin));
            AnmeldungEinrichten.PruefeAbgewiesen(antwort, 400, "anfrage.ungueltig");
            Assert.That(antwort.Inhalt, Is.EqualTo("""{"fehler":"anfrage.ungueltig"}"""), koerper);
        }

        AnmeldungEinrichten.PruefeAbgewiesen(await welt.SendeAsync(AnmeldungApi.Sende("zz", gueltigerKoerper, welt.Superadmin, inhaltstyp: "text/plain")), 415, "anfrage.kein-json");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.SendeAsync(AnmeldungApi.Sende("PK", new string(' ', 16 * 1024 + 1), welt.Superadmin)), 413, "anfrage.zu-gross");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.SendeAsync(AnmeldungApi.Sende("PK", new string(' ', 1024 * 1024), welt.Superadmin) with { Gestueckelt = true }), 413, "anfrage.zu-gross");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.SendeAsync(AnmeldungApi.Sende("jb", """{"anmeldename":"pkoch","passwort":"Erstpasswort-2026","x":1}""", welt.Superadmin)), 400, "anfrage.ungueltig");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("tk", "pkoch", new string('x', 11), welt.Superadmin), 400, "passwort.zu-kurz");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("jb", "jb", AnmeldungEinrichten.Erstpasswort, welt.Superadmin), 409, "person.hat-benutzer");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "jede Abweisung lässt alles stehen");

        var aufgefuellt = gueltigerKoerper + new string(' ', 16 * 1024 - gueltigerKoerper.Length);
        Assert.That(aufgefuellt.Length, Is.EqualTo(16 * 1024));
        Assert.That((await welt.SendeAsync(AnmeldungApi.Sende("k1", aufgefuellt, welt.Superadmin))).Status, Is.EqualTo(201), "genau 16 384 Byte gelingen");
        Assert.That((await welt.RichteEinAsync("k2", new string('a', 64), new string('x', 12), welt.Superadmin)).Status, Is.EqualTo(201), "64 Zeichen Name, 12 Zeichen Passwort");
        Assert.That((await welt.RichteEinAsync("k3", "P_Koch.x-2", new string('x', 128), welt.Superadmin)).Status, Is.EqualTo(201), "128 Zeichen Passwort");
        var emoji = string.Concat(Enumerable.Repeat("\U0001F600", 12));
        Assert.That((await welt.RichteEinAsync("k4", "emoji", emoji, welt.Superadmin)).Status, Is.EqualTo(201), "12 Emoji sind 12 Zeichen");
        Assert.That((await welt.MeldeAnAsync("emoji", emoji)).Length, Is.GreaterThan(0), "das Emoji-Passwort meldet an");
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task P1_P4_P7_A12_Wenn_das_Kuerzel_im_Pfad_abgewandelt_wird_dann_trifft_es_nie_eine_andere_Person_und_nur_POST_schreibt()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var vorher = await welt.StandAsync();
        var gueltig = AnmeldungApi.Koerper("pkoch", AnmeldungEinrichten.Erstpasswort);
        var pkId = await Datenbankleser.LiesIntAsync(welt.Verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'pk';");
        var unbekannt = await welt.SendeRohAsync("POST", "/api/personen/zz/anmeldung", welt.Superadmin, gueltig);
        Assert.That(unbekannt.Status, Is.EqualTo(404));

        var abwandlungen = new[]
        {
            "PK", "Pk", "%50k", "pk%20", "%20pk", "pk+", "pk%09", "pk%0A", "pk%C2%A0", "pk%E2%80%8B", "%EF%BD%90%EF%BD%8B", "%D1%80k", "pk%CC%81",
            "p%256B", "pk%2F", "abcdefghi", new string('a', 1000), "3", pkId.ToString(System.Globalization.CultureInfo.InvariantCulture), "07"
        };
        foreach (var kuerzel in abwandlungen)
        {
            var antwort = await welt.SendeRohAsync("POST", $"/api/personen/{kuerzel}/anmeldung", welt.Superadmin, gueltig);
            Assert.That(antwort.Status, Is.EqualTo(404), kuerzel);
            Assert.That(antwort.Koerper, Is.EqualTo(unbekannt.Koerper), $"{kuerzel}: jede nicht auflösbare Form antwortet byte-gleich");
        }

        var kodierterSchraegstrich = await welt.SendeRohAsync("POST", "/api/personen/pk%2Fanmeldung", welt.Superadmin, gueltig);
        Assert.That(kodierterSchraegstrich.Status, Is.EqualTo(404), "pk%2Fanmeldung");
        var punktsegment = await welt.SendeRohAsync("POST", "/api/personen/%2e%2e/anmeldung", welt.Superadmin, gueltig);
        Assert.That(punktsegment.Status, Is.EqualTo(400), "%2e%2e/anmeldung: ein Punktsegment erreicht nie den Weg (R00118)");
        Assert.That(System.Text.Encoding.UTF8.GetString(punktsegment.Koerper), Is.EqualTo("{\"fehler\":\"pfad.ungueltig\"}"));

        var nullbyte = await welt.SendeRohAsync("POST", "/api/personen/pk%00/anmeldung", welt.Superadmin, gueltig);
        Assert.That(nullbyte.Status, Is.AnyOf(400, 404));
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "keine Abwandlung traf eine Person");

        var ziffernKuerzel = await welt.RichteEinAsync("7", "sieben", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);
        AnmeldungEinrichten.PruefeAbgewiesen(ziffernKuerzel, 409, "person.ist-agent");

        foreach (var methode in new[] { "GET", "HEAD", "PUT", "PATCH", "DELETE" })
        {
            var antwort = await welt.SendeRohAsync(methode, "/api/personen/pk/anmeldung", welt.Superadmin, gueltig);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), methode);
        }

        var ueberschrieben = await welt.SendeRohAsync("POST", "/api/personen/pk/anmeldung", welt.Superadmin, gueltig, "X-HTTP-Method-Override: PUT");
        Assert.That(ueberschrieben.Status, Is.EqualTo(201), "der Override ändert nichts: es bleibt ein POST");
        var lesend = await welt.SendeRohAsync("GET", "/api/personen/qa/anmeldung?anmeldename=qaname&passwort=Erstpasswort-2026", welt.Superadmin);
        Assert.That(lesend.Status, Is.AnyOf(404, 405));
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("qa"), Is.EqualTo(0), "kein GET schreibt");
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("pk"), Is.EqualTo(1), "Positivkontrolle: genau der POST schrieb");
    }

    [Test]
    public async Task A8_P8_Wenn_der_Superadmin_umbenannt_wird_dann_haengt_das_Recht_an_ihm_und_ein_abgeloestes_Kuerzel_ist_unbekannt()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var umbenennung = await welt.SendeAsync(KuerzelApi.Wechsel("sa", KuerzelApi.Bestaetigt("root"), welt.Superadmin));
        Assert.That(umbenennung.Status, Is.EqualTo(200), umbenennung.Inhalt);
        var pkUmbenannt = await welt.SendeAsync(KuerzelApi.Wechsel("qa", KuerzelApi.Bestaetigt("qx"), welt.Superadmin));
        Assert.That(pkUmbenannt.Status, Is.EqualTo(200), pkUmbenannt.Inhalt);

        var durchMi = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Mi);
        var altesKuerzel = await welt.RichteEinAsync("qa", "qaname", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);
        var neuesKuerzel = await welt.RichteEinAsync("qx", "qaname", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);
        var durchRoot = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);

        AnmeldungEinrichten.PruefeAbgewiesen(durchMi, 403, "recht.fehlt");
        AnmeldungEinrichten.PruefeAbgewiesen(altesKuerzel, 404, "person.unbekannt");
        Assert.That(neuesKuerzel.Status, Is.EqualTo(201), "Positivkontrolle: das neue Kürzel trifft dieselbe Person");
        Assert.That(durchRoot.Status, Is.EqualTo(201), "der Superadmin heißt jetzt root und darf weiter");
    }

    [Test]
    public async Task W1_W4_Wenn_zwanzig_gleichzeitig_einrichten_und_Benutzer_anlegen_denselben_Namen_will_dann_gelingt_je_einer_und_nie_ein_Fehler_500()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var personenVorher = await welt.AnzahlPersonenAsync();

        var zwanzig = await Task.WhenAll(Enumerable.Range(1, 20).Select(nummer =>
            Task.Run(() => welt.RichteEinAsync("pk", $"pk{nummer:D2}", AnmeldungEinrichten.Erstpasswort, welt.Superadmin))));

        Assert.That(zwanzig.Count(antwort => antwort.Status == 201), Is.EqualTo(1));
        Assert.That(zwanzig.Where(antwort => antwort.Status == 409).Select(AnmeldungApi.Fehlercode), Is.All.EqualTo("person.hat-benutzer"));
        Assert.That(zwanzig.Count(antwort => antwort.Status == 409), Is.EqualTo(19), "1 + 19 = 20");
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("pk"), Is.EqualTo(1));
        Assert.That(await welt.AnzahlPersonenAsync(), Is.EqualTo(personenVorher));

        foreach (var nummer in new[] { 1, 2, 3, 4 })
        {
            var einrichten = Task.Run(() => welt.RichteEinAsync($"k{nummer}", "pkoch" + nummer, AnmeldungEinrichten.Erstpasswort, welt.Superadmin));
            var anlegen = Task.Run(() => welt.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/benutzer",
                BenutzerAnlegen.AngabenAlsJson("PKOCH" + nummer, "z" + nummer, "Zoe " + nummer, AnmeldungEinrichten.Erstpasswort), "application/json", welt.Superadmin)));
            var antworten = new[] { await einrichten, await anlegen };

            Assert.That(antworten.Count(antwort => antwort.Status == 201), Is.EqualTo(1), $"Lauf {nummer}: genau einer gelingt");
            Assert.That(antworten.Single(antwort => antwort.Status != 201).Status, Is.EqualTo(409), $"Lauf {nummer}: der andere 409, nie 500");
            Assert.That(AnmeldungApi.Fehlercode(antworten.Single(antwort => antwort.Status != 201)), Is.EqualTo("benutzer.anmeldename-vergeben"));
        }

        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task H3_E5_Wenn_alle_Ausgaenge_durchlaufen_werden_dann_stehen_Anmeldename_Passwort_und_Name_nie_in_Protokoll_Antwort_und_Ereignis()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        const string anmeldename = "marke199anm";
        const string passwort = "Marke-199-Passwort-x";
        const string name = "Marke199";
        await welt.Welt.GegebenEinePersonAsync("mk199", $"{name} <img src=x onerror=\"window.__x=1\">", "human");

        var gesendet = new[]
        {
            await welt.RichteEinAsync("mk199", anmeldename, passwort, welt.Superadmin), await welt.RichteEinAsync("mk199", anmeldename + "2", passwort, welt.Superadmin),
            await welt.RichteEinAsync("pk", anmeldename, passwort, welt.Superadmin), await welt.RichteEinAsync("MK199", anmeldename, passwort, welt.Superadmin),
            await welt.RichteEinAsync("pk", "marke 199", passwort, welt.Superadmin), await welt.RichteEinAsync("pk", anmeldename + "x", "kurz", welt.Superadmin),
            await welt.RichteEinAsync("hk", anmeldename, passwort, welt.Superadmin), await welt.RichteEinAsync("pk", anmeldename, passwort, welt.Mi),
            await welt.SendeAsync(AnmeldungApi.Sende("pk", new string(' ', 16 * 1024 + 1), welt.Superadmin)),
            await welt.SendeAsync(AnmeldungApi.Sende("pk", $$"""{"anmeldename":"{{anmeldename}}","passwort":"{{passwort}}","x":1}""", welt.Superadmin))
        };

        Assert.That(gesendet.Select(antwort => antwort.Status), Is.EqualTo(new[] { 201, 409, 409, 404, 400, 400, 409, 403, 413, 400 }));
        Assert.That(gesendet.Select(antwort => antwort.Inhalt).Where(inhalt => inhalt.Contains(name) || inhalt.Contains(passwort) || inhalt.Contains("hash", StringComparison.OrdinalIgnoreCase)),
            Is.Empty, "Antworten tragen weder Name noch Passwort noch Hash");
        Assert.That(gesendet.Skip(1).Where(antwort => antwort.Inhalt.Contains(anmeldename)), Is.Empty, "Abweisungen tragen kein Echo");
        Assert.That((await welt.EreignisseAsync()), Does.Not.Contain(name).And.Not.Contain(anmeldename).And.Not.Contain(passwort));
        Assert.That(await welt.BenutzerzeileAsync("mk199"), Does.StartWith(anmeldename), "Positivkontrolle: die Marke steht in der Datenbank");
        var protokoll = await welt.ProtokollNachDemBeendenAsync();

        Assert.That(protokoll.Count(zeile => zeile.Contains(Art, StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(1), "Positivkontrolle: das Protokoll nennt die Einrichtung");
        Assert.That(protokoll.Any(zeile => zeile.Contains("benutzer.anmeldung-abgewiesen", StringComparison.Ordinal)), Is.True);
        Assert.That(protokoll.Where(zeile => zeile.Contains("arke199", StringComparison.OrdinalIgnoreCase) || zeile.Contains(name, StringComparison.OrdinalIgnoreCase)
                || zeile.Contains(passwort, StringComparison.Ordinal) || zeile.Contains("mk199", StringComparison.OrdinalIgnoreCase)
                && !zeile.Contains("person.angelegt", StringComparison.Ordinal)), Is.Empty);
        Assert.That(protokoll.Any(zeile => zeile.Contains("\"ereignis\":\"benutzer.anmeldung-eingerichtet\"", StringComparison.Ordinal)
            && zeile.Contains("\"nachricht\":\"benutzerId=", StringComparison.Ordinal) && zeile.Contains(" personId=", StringComparison.Ordinal)
            && zeile.Contains(" wieder=false\"", StringComparison.Ordinal)), Is.True, "benutzerId, personId, wieder=false");
        Assert.That(protokoll.Where(zeile => zeile.Contains("/api/personen/", StringComparison.Ordinal) && zeile.Contains("/anmeldung", StringComparison.Ordinal)
                && (zeile.Contains("/api/personen/pk/", StringComparison.Ordinal) || zeile.Contains("/api/personen/mk199/", StringComparison.OrdinalIgnoreCase))), Is.Empty,
            "der Pfad steht als Vorlage im Protokoll, nie mit Kürzel");
    }

    [Test]
    public async Task N2_N5_N6_F1_F3_O8_Wenn_pk_eingerichtet_ist_dann_zeigt_die_Liste_es_nur_dem_Superadmin_und_die_Verwaltung_bleibt_beim_Superadmin()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var keyDesSuperadmins = await welt.KeyAsync(welt.Superadmin, "listenprobe");
        var keyVonMi = await welt.KeyAsync(welt.Mi, "listenprobe-mi");
        var ohneVorher = await Zaehle(welt, "ohne-anmeldung", welt.Superadmin);
        var mitVorher = await Zaehle(welt, "mit-anmeldung", welt.Superadmin);
        var alleVorher = await Zaehle(welt, "alle", welt.Superadmin);
        var suchePkochVorher = await welt.SendeAsync(PersonenApi.Liste("?q=pkoch&filter=alle", welt.Mi));
        var sucheUnbekannt = await welt.SendeAsync(PersonenApi.Liste("?q=zzzzzz&filter=alle", welt.Mi));

        var werVorSa = await welt.WerAsync(welt.Superadmin);
        var werVorMi = await welt.WerAsync(welt.Mi);
        var werKey = await welt.WerAsync(null, keyDesSuperadmins);
        var werMitAbfrage = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/wer?darfBenutzerVerwalten=true", Cookie: welt.Mi, Zusatzkoepfe: [new("X-Superadmin", "1")]));
        Assert.That(PersonenApi.Wahrheit(werVorSa, "darfBenutzerVerwalten"), Is.True, "Superadmin mit Sitzung");
        Assert.That(PersonenApi.Wahrheit(werVorMi, "darfBenutzerVerwalten"), Is.False, "mi");
        Assert.That(PersonenApi.Wahrheit(werKey, "darfBenutzerVerwalten"), Is.False, "der Key des Superadmin sieht keine Aktion, die der Weg mit 403 abweist");
        Assert.That(PersonenApi.Wahrheit(werMitAbfrage, "darfBenutzerVerwalten"), Is.False, "Abfrage und Kopf sind kein Recht");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.WerAsync(null), 401, "anmeldung.erforderlich");

        var einrichten = await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);
        Assert.That(einrichten.Status, Is.EqualTo(201), einrichten.Inhalt);

        Assert.That(await Zaehle(welt, "ohne-anmeldung", welt.Superadmin), Is.EqualTo(ohneVorher - 1));
        Assert.That(await Zaehle(welt, "mit-anmeldung", welt.Superadmin), Is.EqualTo(mitVorher + 1));
        Assert.That(await Zaehle(welt, "alle", welt.Superadmin), Is.EqualTo(alleVorher), "keine neue Zeile");
        var summe = 0;
        foreach (var code in new[] { "mit-anmeldung", "ohne-anmeldung", "agenten", "stillgelegte" })
        {
            summe += await Zaehle(welt, code, welt.Superadmin);
        }

        Assert.That(summe, Is.EqualTo(alleVorher), "die vier zerlegenden Filter summieren sich nach dem Einrichten zu „alle“");

        var listeSa = await welt.SendeAsync(PersonenApi.Liste("?proSeite=100", welt.Superadmin));
        var pkSa = PersonenApi.Eintraege(listeSa).Single(eintrag => eintrag["kuerzel"].GetString() == "pk");
        Assert.That(pkSa["mitBenutzer"].GetBoolean(), Is.True);
        var anmeldung = pkSa["anmeldung"];
        Assert.That((anmeldung.GetProperty("anmeldename").GetString(), anmeldung.GetProperty("zustand").GetString(), anmeldung.GetProperty("istSuperadmin").GetBoolean()),
            Is.EqualTo(("pkoch", "muss-passwort-aendern", false)));
        Assert.That(anmeldung.TryGetProperty("verwaisteBoards", out _), Is.False, "nur bei Gelöschten");
        Assert.That(listeSa.Inhalt, Does.Not.Contain("Erstpasswort").And.Not.Contain("pbkdf2"));
        foreach (var (cookie, key) in new (string?, string?)[] { (welt.Mi, null), (null, keyVonMi), (null, keyDesSuperadmins) })
        {
            var liste = await welt.SendeAsync(PersonenApi.Liste("?proSeite=100", cookie, key));
            var pk = PersonenApi.Eintraege(liste).Single(eintrag => eintrag["kuerzel"].GetString() == "pk");
            Assert.That(pk.ContainsKey("anmeldung"), Is.False, "nur der Superadmin mit Sitzung sieht die Anmeldung");
            Assert.That(pk["mitBenutzer"].GetBoolean(), Is.True);
            Assert.That(pk.Keys, Is.EquivalentTo(new[] { "kuerzel", "name", "art", "mitBenutzer", "zustand" }));
            var suche = await welt.SendeAsync(PersonenApi.Liste("?q=pkoch&filter=alle", cookie, key));
            Assert.That(suche.Inhalt, Is.EqualTo(sucheUnbekannt.Inhalt).And.EqualTo(suchePkochVorher.Inhalt), "kein Orakel über Anmeldenamen");
        }

        var suchePkoch = await welt.SendeAsync(PersonenApi.Liste("?q=pkoch&filter=alle", welt.Superadmin));
        Assert.That(PersonenApi.Eintraege(suchePkoch).Select(eintrag => eintrag["kuerzel"].GetString()), Is.EqualTo(new[] { "pk" }));
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("qa", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin), 409, "benutzer.anmeldename-vergeben");

        var stand = await welt.StandAsync();
        foreach (var (cookie, key) in new (string?, string?)[] { (welt.Mi, null), (null, keyDesSuperadmins) })
        {
            var passwort = await welt.SendeAsync(BenutzerverwaltungApi.SetzePasswort("pk", """{"neues":"neu-gesetztes-passwort-42"}""", cookie, autorisierung: key));
            var loeschen = await welt.SendeAsync(BenutzerverwaltungApi.Loeschen("pk", cookie, key));
            var verlauf = await welt.SendeAsync(BenutzerverwaltungApi.Verlauf("pk", "", cookie, key));
            Assert.That(new[] { passwort.Status, loeschen.Status, verlauf.Status }, Is.All.EqualTo(403));
        }

        var passwortVonJb = await welt.SendeAsync(BenutzerverwaltungApi.SetzePasswort("jb", """{"neues":"neu-gesetztes-passwort-42"}""", welt.Mi));
        var passwortVonPk = await welt.SendeAsync(BenutzerverwaltungApi.SetzePasswort("pk", """{"neues":"neu-gesetztes-passwort-42"}""", welt.Mi));
        Assert.That(passwortVonPk.Inhalt, Is.EqualTo(passwortVonJb.Inhalt), "für mi ist pk keine Ausnahme von den Bestandsrechten");
        Assert.That(await welt.StandAsync(), Is.EqualTo(stand), "nichts geschrieben");
    }

    [Test]
    public async Task F4_N2_Z4_Wenn_die_neue_Anmeldung_gleich_geloescht_wird_dann_ist_verwaisteBoards_leer_die_Person_stillgelegt_und_der_Name_bleibt_vergeben()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        Assert.That((await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin)).Status, Is.EqualTo(201));

        var geloescht = await welt.SendeAsync(BenutzerverwaltungApi.Loeschen("pk", welt.Superadmin));

        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
        var dokument = JsonDocument.Parse(geloescht.Inhalt).RootElement;
        Assert.That(dokument.GetProperty("kuerzel").GetString(), Is.EqualTo("pk"));
        Assert.That(dokument.GetProperty("verwaisteBoards").GetArrayLength(), Is.EqualTo(0), "leer, nicht fehlend, nicht null: pk war nie Administrator");
        Assert.That(await welt.BenutzerzeileAsync("pk"), Does.StartWith("pkoch|0|1|20"), "die Zeile bleibt, geloescht markiert");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("pk", "pkoch2", AnmeldungEinrichten.Erstpasswort, welt.Superadmin), 409, "benutzer.geloescht");
        AnmeldungEinrichten.PruefeAbgewiesen(await welt.RichteEinAsync("qa", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin), 409, "benutzer.anmeldename-vergeben");

        var listeSa = await welt.SendeAsync(PersonenApi.Liste("?filter=alle&proSeite=100", welt.Superadmin));
        var pkSa = PersonenApi.Eintraege(listeSa).Single(eintrag => eintrag["kuerzel"].GetString() == "pk");
        var verwaist = pkSa["anmeldung"].GetProperty("verwaisteBoards");
        Assert.That((verwaist.ValueKind, verwaist.GetArrayLength()), Is.EqualTo((JsonValueKind.Array, 0)), "Liste: leer, nicht fehlend, nicht null");
        var miSa = PersonenApi.Eintraege(listeSa).Single(eintrag => eintrag["kuerzel"].GetString() == "mi");
        Assert.That(miSa["anmeldung"].TryGetProperty("verwaisteBoards", out _), Is.False, "nur bei Gelöschten");
        var keyDesSuperadmins = await welt.KeyAsync(welt.Superadmin, "f4-liste");
        foreach (var (cookie, key) in new (string?, string?)[] { (welt.Mi, null), (null, keyDesSuperadmins) })
        {
            var liste = await welt.SendeAsync(PersonenApi.Liste("?filter=alle&proSeite=100", cookie, key));
            var pk = PersonenApi.Eintraege(liste).Single(eintrag => eintrag["kuerzel"].GetString() == "pk");
            Assert.That(pk.ContainsKey("anmeldung"), Is.False, "ohne Superadmin-Sitzung fehlt der Schlüssel samt verwaisteBoards");
            Assert.That(liste.Inhalt, Does.Not.Contain("verwaisteBoards"));
        }

        await welt.PruefeInvariantenAsync();
    }

    private static async Task<int> Zaehle(AnmeldungEinrichten welt, string filter, string cookie)
    {
        var antwort = await welt.SendeAsync(PersonenApi.Liste($"?filter={filter}&proSeite=100", cookie));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return PersonenApi.Zahl(antwort, "gesamt");
    }

    private static void PruefeKoepfe(Apiantwort antwort)
    {
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("cache-control: no-store"));
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff"));
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("access-control-allow"));
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("location:"));
    }
}

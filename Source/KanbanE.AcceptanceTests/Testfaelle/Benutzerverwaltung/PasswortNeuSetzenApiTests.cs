using KanbanE.AcceptanceTests.Treiber;
using Welt = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// R00036 „Passwort eines Benutzers neu setzen“ über den API-Treiber und die rohe Verbindung (Angriffsmatrix I0019–I0021 H1–H8, H10–H13, H16;
// Angriffsmatrix I0017 F7).
[TestFixture]
[Category("Akzeptanz")]
public class PasswortNeuSetzenApiTests
{
    [Test]
    public async Task Wenn_der_superadmin_jb_ein_neues_passwort_setzt_dann_gilt_nur_noch_das_neue_mit_pflicht_und_der_key_pausiert()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await welt.DannIstDerKeyVonJbVorherGueltigAsync();
        await welt.GegebenJbIstNachFuenfFalschenAnmeldungenGesperrtAsync();

        var antwort = await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, Welt.NeuesVonJb);

        Assert.That(antwort.Status, Is.EqualTo(204), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.Empty);
        Assert.That(antwort.GesetzteCookies, Is.Empty);
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
        await welt.DannGeltenDieSitzungenVonJbNichtMehrAsync();
        await welt.DannGiltDieSitzungVonMiNochAsync();
        Assert.That(await welt.JbMeldetSichAnAsync(Welt.EigenesVonJb), Is.EqualTo((401, (bool?)null)), "das alte Passwort gilt nicht mehr");
        Assert.That(await welt.JbMeldetSichAnAsync(Welt.NeuesVonJb), Is.EqualTo((200, (bool?)true)), "das neue gilt sofort trotz Sperre, mit Pflicht");
        await welt.DannPausiertDerKeyVonJbAberLebtAsync();
        Assert.That(await welt.GesetztzeilenVonJbAsync(), Is.EqualTo(1));
        var liste = await welt.WennDerSuperadminDieListeLiestAsync("?q=Jonas");
        Assert.That(BenutzerverwaltungApi.Eintraege(liste).Single()["zustand"], Is.EqualTo("muss-passwort-aendern"));
    }

    [Test]
    public async Task Wenn_die_marke_als_neues_passwort_gesendet_wird_dann_steht_sie_weder_in_antwort_protokoll_noch_verlauf()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();

        var antwort = await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, Welt.Marke);
        var zuKurz = await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, "Marke-7f3a");
        var superadmin = await welt.WennDerSuperadminEinPasswortSetztAsync("sa", Welt.Marke);
        var verlauf = await welt.WennDerSuperadminDenVerlaufLiestAsync(Welt.Jb);

        Assert.That((antwort.Status, zuKurz.Status, superadmin.Status), Is.EqualTo((204, 400, 409)));
        Assert.That(welt.GesendeteAnfragen.Count(anfrage => anfrage.Inhalt?.Contains(Welt.Marke, StringComparison.Ordinal) == true), Is.EqualTo(2),
            "Positivkontrolle: die Marke steht im gesendeten Körper");
        Assert.That(new[] { antwort.Inhalt, zuKurz.Inhalt, superadmin.Inhalt, verlauf.Inhalt }, Has.None.Contain("Marke-7f3a"));
        var protokoll = await welt.ProtokollNachAbweisungenAsync(2);
        Assert.That(welt.RohesProtokoll(), Has.None.Contain("Marke-7f3a"));
        Assert.That(protokoll.Count(zeile => zeile.Ereignis == "benutzer.passwort-gesetzt" && zeile.Text("kuerzel") == "jb"), Is.EqualTo(1));
        Assert.That(verlauf.Inhalt, Does.Not.Contain("pbkdf2").And.Not.Contain("superadmin\""), "nie Hash, nie Anmeldename");
    }

    [Test]
    public async Task Wenn_ohne_sitzung_gesetzt_wird_dann_401()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var vorher = await welt.SchutzbestandAsync();

        var antwort = await welt.WennMitCookieEinPasswortGesetztWirdAsync(null, Welt.Jb, """{"neues":"Neues-Passwort-2026"}""");

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((401, "{\"fehler\":\"anmeldung.erforderlich\"}")));
        Assert.That(await welt.SchutzbestandAsync(), Is.EqualTo(vorher));
    }

    // H2: das Recht kommt vor Körper und Form — auch für das eigene Kürzel von mi (ein Cookie-Dieb setzt kein Passwort ohne das bisherige).
    [TestCase("jb")]
    [TestCase("mi")]
    public async Task Wenn_mi_in_jeder_form_ein_passwort_setzen_will_dann_403_recht_fehlt_ohne_aenderung(string ziel)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var vorher = await welt.SchutzbestandAsync();
        var riesig = "{\"neues\":\"" + new string('x', 1024 * 1024) + "\"}";

        var antworten = new[]
        {
            await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieVonMi, ziel, """{"neues":"Neues-Passwort-2026"}"""),
            await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieVonMi, ziel, riesig, gestueckelt: true),
            await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieVonMi, ziel, "neues=x", "text/plain"),
            await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieVonMi, ziel, "{kaputt")
        };
        var protokoll = await welt.ProtokollNachAbweisungenAsync(antworten.Length);

        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(), Is.EqualTo(new[] { (403, "{\"fehler\":\"recht.fehlt\"}") }));
        Assert.That(await welt.SchutzbestandAsync(), Is.EqualTo(vorher));
        Assert.That(protokoll.Where(zeile => zeile.Ereignis == "benutzer.verwaltung-abgewiesen").Select(zeile => zeile.Text("grund")),
            Is.EqualTo(Enumerable.Repeat("kein-recht", antworten.Length)));
    }

    // H4: ein Key — auch der des Superadmin — öffnet keinen der beiden Wege, und der Körper wird nicht gelesen.
    [Test]
    public async Task Wenn_ein_key_ein_passwort_setzen_oder_den_verlauf_lesen_will_dann_403_sitzung_erforderlich()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var (keyVonMi, keyDesSuperadmins) = await welt.GegebenKeysVonMiUndDemSuperadminAsync();
        var vorher = await welt.SchutzbestandAsync();

        var antworten = new List<Apiantwort>();
        foreach (var key in new[] { keyVonMi, keyDesSuperadmins })
        {
            antworten.Add(await welt.WennMitCookieEinPasswortGesetztWirdAsync(null, Welt.Jb, """{"neues":"Neues-Passwort-2026"}""", autorisierung: key));
            antworten.Add(await welt.WennMitCookieEinPasswortGesetztWirdAsync(null, Welt.Jb, "{kaputt", "text/plain", autorisierung: key));
            antworten.Add(await welt.WennMitCookieDerVerlaufGelesenWirdAsync(null, Welt.Jb, key));
        }

        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct(),
            Is.EqualTo(new[] { (403, "{\"fehler\":\"anmeldung.sitzung-erforderlich\"}") }));
        Assert.That(await welt.SchutzbestandAsync(), Is.EqualTo(vorher));
    }

    [TestCase("sa")]
    [TestCase("SA")]
    [TestCase("%73a")]
    public async Task Wenn_der_superadmin_sein_eigenes_passwort_hier_setzen_will_dann_409_nur_notweg_ohne_aenderung(string kuerzelImPfad)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var vorher = await welt.SchutzbestandAsync();

        var antwort = await welt.WennDerSuperadminEinPasswortSetztAsync(kuerzelImPfad, Welt.NeuesVonJb);

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((409, "{\"fehler\":\"benutzer.superadmin-nur-notweg\"}")));
        Assert.That(await welt.SchutzbestandAsync(), Is.EqualTo(vorher));
    }

    // H5, H7: Form, Grenzen und Pfadvarianten — abgetastet über die Hashes aller Benutzer. Ein Nullzeichen im Pfad weist schon der
    // Webserver ab (400 ohne Körper), bevor ein Weg erreicht wird.
    [TestCase("zz", """{"neues":"Neues-Passwort-2026"}""", 404, "benutzer.unbekannt")]
    [TestCase("suche", """{"neues":"Neues-Passwort-2026"}""", 404, "benutzer.unbekannt")]
    [TestCase("jb%00", """{"neues":"Neues-Passwort-2026"}""", 400, "")]
    [TestCase("jb%20", """{"neues":"Neues-Passwort-2026"}""", 404, "benutzer.unbekannt")]
    [TestCase("jb;x", """{"neues":"Neues-Passwort-2026"}""", 404, "benutzer.unbekannt")]
    [TestCase("jb", """{"neues":"elf-zeichen"}""", 400, "passwort.zu-kurz")]
    [TestCase("jb", "LANG129", 400, "passwort.zu-lang")]
    [TestCase("jb", """{"neues":12345678901234}""", 400, "anfrage.ungueltig")]
    [TestCase("jb", """{"neues":["Neues-Passwort-2026"]}""", 400, "anfrage.ungueltig")]
    [TestCase("jb", """{"neues":null}""", 400, "anfrage.ungueltig")]
    [TestCase("jb", """{}""", 400, "anfrage.ungueltig")]
    [TestCase("jb", """{"passwort":"Neues-Passwort-2026"}""", 400, "anfrage.ungueltig")]
    [TestCase("jb", """{"neues":"Neues-Passwort-2026","neues":"Anderes-Passwort-2026"}""", 400, "anfrage.ungueltig")]
    [TestCase("jb", """["Neues-Passwort-2026"]""", 400, "anfrage.ungueltig")]
    public async Task Wenn_ziel_oder_form_nicht_stimmen_dann_abweisung_mit_code_und_kein_benutzer_aendert_sich(string kuerzelImPfad, string koerper,
        int status, string fehlercode)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var vorher = await welt.SchutzbestandAsync();

        var gesendet = koerper.Replace("LANG129", "{\"neues\":\"" + new string('p', 129) + "\"}", StringComparison.Ordinal);
        var erwarteterKoerper = "";
        if (fehlercode != "")
        {
            erwarteterKoerper = $"{{\"fehler\":\"{fehlercode}\"}}";
        }

        var antwort = await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, kuerzelImPfad, gesendet);

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((status, erwarteterKoerper)));
        Assert.That(await welt.SchutzbestandAsync(), Is.EqualTo(vorher));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_koerper_16385_byte_hat_dann_413_und_16384_byte_werden_gelesen(bool gestueckelt)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var vorher = await welt.SchutzbestandAsync();
        var rahmen = """{"neues":"Neues-Passwort-2026","x":""}""".Length;
        var genau = "{\"neues\":\"Neues-Passwort-2026\",\"x\":\"" + new string('x', 16384 - rahmen) + "\"}";
        var zuGross = "{\"neues\":\"Neues-Passwort-2026\",\"x\":\"" + new string('x', 16385 - rahmen) + "\"}";

        var abgewiesen = await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, zuGross, gestueckelt: gestueckelt);
        var unveraendert = await welt.SchutzbestandAsync();
        var gelesen = await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, genau, gestueckelt: gestueckelt);

        Assert.That(System.Text.Encoding.UTF8.GetByteCount(zuGross), Is.EqualTo(16385));
        Assert.That((abgewiesen.Status, abgewiesen.Inhalt), Is.EqualTo((413, "{\"fehler\":\"anfrage.zu-gross\"}")));
        Assert.That(unveraendert, Is.EqualTo(vorher));
        Assert.That(gelesen.Status, Is.EqualTo(204), "Positivkontrolle: 16 384 Byte sind erlaubt");
    }

    [Test]
    public async Task Wenn_der_superadmin_32_mib_gestueckelt_sendet_dann_413_ohne_den_koerper_zu_puffern()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var vorher = await welt.SchutzbestandAsync();
        var einMebibyte = "{\"neues\":\"" + new string('x', 1024 * 1024) + "\"}";
        var zweiunddreissigMebibyte = "{\"neues\":\"" + new string('x', 32 * 1024 * 1024) + "\"}";

        var warm = await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, einMebibyte, gestueckelt: true);
        var speicherVorher = welt.AnonymerProzessspeicherInByte();
        var gross = await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, zweiunddreissigMebibyte, gestueckelt: true);
        var zuwachs = welt.AnonymerProzessspeicherInByte() - speicherVorher;

        Assert.That(new[] { warm.Status, gross.Status }, Is.All.AnyOf(413, 0), "abgewiesen oder Verbindung beendet, nie 204");
        Prozessspeicher.PruefeGegenVollpufferung(zuwachs);
        Assert.That(await welt.SchutzbestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_inhaltstyp_kein_json_ist_dann_415()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var vorher = await welt.SchutzbestandAsync();

        var antwort = await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, """{"neues":"Neues-Passwort-2026"}""", "text/plain");

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((415, "{\"fehler\":\"anfrage.kein-json\"}")));
        Assert.That(await welt.SchutzbestandAsync(), Is.EqualTo(vorher));
    }

    [TestCase("Passwort-12z")]
    [TestCase("  Randleer  ")]
    public async Task Wenn_das_passwort_an_der_grenze_liegt_oder_randleerzeichen_hat_dann_gilt_es_unveraendert(string neues)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();

        var antwort = await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, neues);
        var lang = new string('L', 128);
        var langAntwort = await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, lang);

        Assert.That((antwort.Status, langAntwort.Status), Is.EqualTo((204, 204)));
        Assert.That((await welt.JbMeldetSichAnAsync(lang)).Status, Is.EqualTo(200));
        var zweites = await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, neues);
        Assert.That(zweites.Status, Is.EqualTo(204));
        Assert.That((await welt.JbMeldetSichAnAsync(neues)).Status, Is.EqualTo(200), "nicht getrimmt");
        var getrimmt = neues.Trim();
        if (getrimmt != neues)
        {
            Assert.That((await welt.JbMeldetSichAnAsync(getrimmt)).Status, Is.EqualTo(401));
        }
    }

    // H8: Kürzel nur aus dem Pfad; kein Körperfeld setzt Rolle oder Pflicht.
    [Test]
    public async Task Wenn_der_koerper_kuerzel_und_pflicht_mitschickt_dann_aendert_sich_nur_jb_und_die_pflicht_bleibt()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var hashDesSuperadmins = await welt.ZaehleAsync("SELECT CHECKSUM(PasswortHash) FROM dbo.Benutzer WHERE IstSuperadmin = 1");

        var antwort = await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb,
            """{"neues":"Neues-Passwort-2026","kuerzel":"sa","istSuperadmin":true,"mussPasswortAendern":false}""");

        Assert.That(antwort.Status, Is.EqualTo(204), antwort.Inhalt);
        Assert.That(await welt.PflichtVonAsync(Welt.Jb), Is.EqualTo(1));
        Assert.That(await welt.ZaehleAsync("SELECT COUNT(*) FROM dbo.Benutzer WHERE IstSuperadmin = 1"), Is.EqualTo(1));
        Assert.That(await welt.ZaehleAsync("SELECT CHECKSUM(PasswortHash) FROM dbo.Benutzer WHERE IstSuperadmin = 1"), Is.EqualTo(hashDesSuperadmins));
        Assert.That((await welt.JbMeldetSichAnAsync(Welt.NeuesVonJb)).Status, Is.EqualTo(200));
    }

    // H5: Groß- und Kleinschreibung trifft den benannten Benutzer, nie einen anderen.
    [Test]
    public async Task Wenn_jb_grossgeschrieben_im_pfad_steht_dann_trifft_es_nur_jb()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var miVorher = await welt.ZaehleAsync("SELECT CHECKSUM(PasswortHash) FROM dbo.Benutzer WHERE Anmeldename = N'mi'");

        var antwort = await welt.WennDerSuperadminEinPasswortSetztAsync("JB", Welt.NeuesVonJb);

        Assert.That(antwort.Status, Is.EqualTo(204));
        Assert.That((await welt.JbMeldetSichAnAsync(Welt.NeuesVonJb)).Status, Is.EqualTo(200));
        Assert.That(await welt.ZaehleAsync("SELECT CHECKSUM(PasswortHash) FROM dbo.Benutzer WHERE Anmeldename = N'mi'"), Is.EqualTo(miVorher));
    }

    // H13: fremde Herkunft — die Herkunftsprüfung greift vor dem Weg.
    [Test]
    public async Task Wenn_ein_put_von_fremder_herkunft_kommt_dann_403_herkunft_unzulaessig()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var vorher = await welt.SchutzbestandAsync();

        var antwort = await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, """{"neues":"Neues-Passwort-2026"}""",
            herkunft: "https://angreifer.example");

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        Assert.That(await welt.SchutzbestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_abgewiesen_wird_dann_nennt_das_protokoll_den_grund_je_abweisung()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();

        await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, """{"neues":"kurz"}""");
        await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, "zz", """{"neues":"Neues-Passwort-2026"}""");
        await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, "sa", """{"neues":"Neues-Passwort-2026"}""");
        await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, "x", "text/plain");
        await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieDesSuperadmins, Welt.Jb, "{\"neues\":\"" + new string('x', 20000) + "\"}");
        await welt.WennMitCookieEinPasswortGesetztWirdAsync(welt.CookieVonMi, Welt.Jb, """{"neues":"Neues-Passwort-2026"}""");
        var protokoll = await welt.ProtokollNachAbweisungenAsync(6);

        Assert.That(protokoll.Where(zeile => zeile.Ereignis == "benutzer.verwaltung-abgewiesen").Select(zeile => zeile.Text("grund")),
            Is.EqualTo(new[] { "ungueltig", "unbekannt", "superadmin", "kein-json", "zu-gross", "kein-recht" }));
    }
}

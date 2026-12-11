using System.Text;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Category("Akzeptanz")]
public class SuperadminFestlegenTests
{
    private const string EinrichtungOffen = "einrichtung.offen";
    private const string EinrichtungAbgeschlossen = "einrichtung.abgeschlossen";

    [Test]
    public async Task Wenn_auf_leerer_datenbank_die_instanz_gerufen_wird_dann_meldet_sie_die_einrichtung_offen_und_die_api_beschreibung_ist_nicht_gesperrt()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var instanz = await einrichtung.WennEinClientRuftAsync("GET", "/api/instanz");
        var zustand = await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync();
        var beschreibungen = new[]
        {
            await einrichtung.WennEinClientRuftAsync("GET", "/api"),
            await einrichtung.WennEinClientRuftAsync("GET", "/api/openapi.json"),
            await einrichtung.WennEinClientRuftAsync("GET", "/api/endpunkte")
        };

        Assert.That(instanz.Status, Is.EqualTo(200));
        Assert.That(instanz.Inhalt, Does.Contain("\"adresse\"").And.Contain("\"version\""));
        Assert.That(zustand, Is.EqualTo("offen"));
        foreach (var antwort in beschreibungen)
        {
            Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
            Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"));
        }
    }

    [Test]
    public async Task Wenn_auf_leerer_datenbank_die_abtastung_unter_api_gerufen_wird_dann_antwortet_jede_mit_409_einrichtung_offen_und_die_oberflaeche_kommt()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var freigegeben = new[]
        {
            "GET /api/instanz", "POST /api/einrichtung/superadmin", "GET /api", "GET /api/openapi.json",
            "GET /api/endpunkte", "GET /api/zertifikat"
        };
        var registrierte = einrichtung.RegistrierteApiWege();
        var abtastung = new List<string>
        {
            "GET /api/boards", "POST /api/aufgaben", "DELETE /api/boards/entwicklung", "GET /api/wer",
            "GET /api/gibt-es-nicht", "GET /API/boards", "POST /api/instanz",
            "GET /api/einrichtung/superadmin", "GET /api/instanz/", "PUT /api/einrichtung/superadmin"
        };
        abtastung.AddRange(registrierte.Except(freigegeben).Select(SetzeBeispielwerteEin));

        var startseite = await einrichtung.WennEinClientRuftAsync("GET", "/");
        Assert.That(registrierte, Does.Contain("GET /api/instanz").And.Contain("GET /api/wer"), string.Join(" | ", einrichtung.Konsolenausgabe()));
        foreach (var weg in abtastung)
        {
            var teile = weg.Split(' ');
            var antwort = await einrichtung.WennEinClientRuftAsync(teile[0], teile[1]);

            Assert.That(antwort.Status, Is.EqualTo(409), weg);
            Assert.That(antwort.Inhalt, Is.EqualTo("{\"fehler\":\"einrichtung.offen\"}"), weg);
        }

        var punktziel = await einrichtung.WennEinClientRuftAsync("GET", "/api/instanz/../boards");
        Assert.That(punktziel.Status, Is.EqualTo(400), "ein Punktsegment gilt auch vor der Einrichtung: dieselbe Antwort, nicht 409");
        Assert.That(punktziel.Inhalt, Is.EqualTo("{\"fehler\":\"pfad.ungueltig\"}"));
        Assert.That(startseite.Status, Is.EqualTo(200));
        Assert.That(startseite.Inhalt, Does.Contain("<title>kanbanE</title>"));
    }

    [Test]
    public async Task Wenn_der_superadmin_sein_passwort_festlegt_dann_ist_er_angemeldet_und_die_ablage_fehlt()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var festgelegt = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(SuperadminFestlegen.Beispielpasswort);
        var cookie = SuperadminFestlegen.SitzungscookieAus(festgelegt);
        var werMitCookie = await einrichtung.WerBinIchAsync(cookie);
        var werOhneCookie = await einrichtung.WerBinIchAsync(null);
        var werMitFremdemCookie = await einrichtung.WerBinIchAsync("__Host-kanbanE-sitzung=erfunden");
        var zustand = await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync();
        var boards = await einrichtung.WennEinClientRuftAsync("GET", "/api/boards", cookie);

        Assert.That(festgelegt.Status, Is.EqualTo(200), festgelegt.Inhalt);
        Assert.That(cookie, Is.Not.Null);
        Assert.That(cookie, Does.Match("^__Host-kanbanE-sitzung=[A-Za-z0-9_-]{43}$"));
        var attribute = SuperadminFestlegen.CookieattributeAus(festgelegt);
        Assert.That(attribute, Does.Contain("secure").And.Contain("httponly").And.Contain("samesite=lax").And.Contain("path=/"));
        Assert.That(attribute.Any(attribut => attribut.StartsWith("domain", StringComparison.Ordinal)), Is.False);
        Assert.That(werMitCookie.Status, Is.EqualTo(200));
        Assert.That(SuperadminFestlegen.AnmeldenameAus(werMitCookie), Is.EqualTo("superadmin"));
        Assert.That(werOhneCookie.Status, Is.EqualTo(401));
        Assert.That(werMitFremdemCookie.Status, Is.EqualTo(401));
        Assert.That(zustand, Is.EqualTo("ablage"));
        Assert.That(SuperadminFestlegen.FehlercodeAus(boards), Is.EqualTo("einrichtung.ablage-fehlt"));
        Assert.That(boards.Status, Is.EqualTo(409));
        Assert.That(await einrichtung.AnzahlSuperadminsAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_das_passwort_zu_kurz_oder_zu_lang_ist_dann_400_mit_grund_und_die_einrichtung_bleibt_offen_bis_12_zeichen_angenommen_werden()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var elfEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 11));

        var elf = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("kurz-pferd1");
        var hundertneunundzwanzig = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(new string('x', 129));
        var emoji = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(elfEmoji);
        var zustandNachAbweisung = await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync();
        var superadminsNachAbweisung = await einrichtung.AnzahlSuperadminsAsync();
        var zwoelf = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("aaaaaaaaaaaa");

        Assert.That(elfEmoji, Has.Length.EqualTo(22));
        Assert.That(elf.Status, Is.EqualTo(400));
        Assert.That(SuperadminFestlegen.FehlercodeAus(elf), Is.EqualTo("passwort.zu-kurz"));
        Assert.That(hundertneunundzwanzig.Status, Is.EqualTo(400));
        Assert.That(SuperadminFestlegen.FehlercodeAus(hundertneunundzwanzig), Is.EqualTo("passwort.zu-lang"));
        Assert.That(emoji.Status, Is.EqualTo(400));
        Assert.That(SuperadminFestlegen.FehlercodeAus(emoji), Is.EqualTo("passwort.zu-kurz"));
        Assert.That(SuperadminFestlegen.SitzungscookieAus(elf), Is.Null);
        Assert.That(zustandNachAbweisung, Is.EqualTo("offen"));
        Assert.That(superadminsNachAbweisung, Is.EqualTo(0));
        Assert.That(zwoelf.Status, Is.EqualTo(200), zwoelf.Inhalt);
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
    }

    [Test]
    public async Task Wenn_das_passwort_128_zeichen_hat_dann_wird_es_angenommen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var antwort = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(new string('x', 128));

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(await einrichtung.AnzahlSuperadminsAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_superadmin_festgelegt_ist_dann_wird_ein_zweites_festlegen_mit_cookie_409_ohne_cookie_401_abgewiesen_und_das_passwort_bleibt()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var erste = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(SuperadminFestlegen.Beispielpasswort);
        var ersterCookie = SuperadminFestlegen.SitzungscookieAus(erste);
        var hashVorher = await einrichtung.PasswortHashDesSuperadminsAsync();
        var sitzungenVorher = await einrichtung.AnzahlSitzungenAsync();

        var ohneCookie = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("anderes-passwort-99");
        var mitCookie = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("anderes-passwort-99", ersterCookie);
        var zuKurzNachDerEinrichtung = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("kurz", ersterCookie);
        var wer = await einrichtung.WerBinIchAsync(ersterCookie);

        Assert.That(erste.Status, Is.EqualTo(200));
        Assert.That(ohneCookie.Status, Is.EqualTo(401), "ADR-0012: nach der Einrichtung ist der Weg nicht mehr anonym");
        Assert.That(ohneCookie.Inhalt, Is.EqualTo("{\"fehler\":\"anmeldung.erforderlich\"}"));
        Assert.That(ohneCookie.GesetzteCookies, Is.Empty);
        foreach (var antwort in new[] { mitCookie, zuKurzNachDerEinrichtung })
        {
            Assert.That(antwort.Status, Is.EqualTo(409));
            Assert.That(antwort.Inhalt, Is.EqualTo("{\"fehler\":\"einrichtung.abgeschlossen\"}"));
            Assert.That(antwort.GesetzteCookies, Is.Empty);
        }

        Assert.That(SuperadminFestlegen.AnmeldenameAus(wer), Is.EqualTo("superadmin"));
        Assert.That(await einrichtung.PasswortHashDesSuperadminsAsync(), Is.EqualTo(hashVorher));
        Assert.That(await einrichtung.AnzahlSitzungenAsync(), Is.EqualTo(sitzungenVorher));
        Assert.That(await einrichtung.AnzahlSuperadminsAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_zwei_einrichtungen_gleichzeitig_ankommen_dann_eine_200_eine_409_und_genau_ein_superadmin()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var erste = einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("erstes-passwort-11");
        var zweite = einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("zweites-passwort-22");
        var antworten = await Task.WhenAll(erste, zweite);

        var status = antworten.Select(antwort => antwort.Status).OrderBy(wert => wert).ToArray();
        Assert.That(status, Is.EqualTo(new[] { 200, 409 }), string.Join(" | ", antworten.Select(antwort => antwort.Inhalt)));
        Assert.That(antworten.Single(antwort => antwort.Status == 409).Inhalt, Is.EqualTo("{\"fehler\":\"einrichtung.abgeschlossen\"}"));
        Assert.That(await einrichtung.AnzahlSuperadminsAsync(), Is.EqualTo(1));
        Assert.That(await einrichtung.AnzahlSitzungenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_marke_als_passwort_festgelegt_wird_dann_steht_keine_marke_in_ausgabe_antwort_oder_datenbank()
    {
        const string marke = "Kanbane-Marke-7391";
        const string zweiteMarke = "Kanbane-Marke-7392";
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var festgelegt = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(marke);
        var zweiterVersuch = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(zweiteMarke, SuperadminFestlegen.SitzungscookieAus(festgelegt));
        var hash = await einrichtung.PasswortHashDesSuperadminsAsync();

        Assert.That(festgelegt.Status, Is.EqualTo(200));
        Assert.That(zweiterVersuch.Status, Is.EqualTo(409));
        Assert.That(einrichtung.AlleGesendetenInhalte, Has.Some.Contains(marke), "Positivkontrolle: die Marke ging hinaus");
        Assert.That(einrichtung.AlleGesendetenInhalte, Has.Some.Contains(zweiteMarke), "Positivkontrolle: die zweite Marke ging hinaus");
        Assert.That(einrichtung.Konsolenausgabe(), Has.Some.Contains("einrichtung."), "Positivkontrolle: die Einrichtung schreibt ins Protokoll");
        Assert.That(await einrichtung.AnzahlTextspaltenAsync(), Is.GreaterThan(5), "Positivkontrolle: die Datenbank hat Textspalten");
        foreach (var gesucht in new[] { marke, zweiteMarke, "Marke-739" })
        {
            Assert.That(einrichtung.Konsolenausgabe(), Has.None.Contains(gesucht), gesucht);
            Assert.That(einrichtung.AlleAntworten.Select(antwort => antwort.Inhalt + string.Join(";", antwort.GesetzteCookies)), Has.None.Contains(gesucht), gesucht);
            Assert.That(await einrichtung.DatenbankspaltenMitAsync(gesucht), Is.Empty, gesucht);
        }

        Assert.That(hash, Does.Match("^pbkdf2-sha512\\$210000\\$[A-Za-z0-9+/=]+\\$[A-Za-z0-9+/=]+$"));
        var teile = hash.Split('$');
        Assert.That(Convert.FromBase64String(teile[2]), Has.Length.EqualTo(16));
        Assert.That(Convert.FromBase64String(teile[3]), Has.Length.EqualTo(32));
    }

    [TestCase("text/plain")]
    [TestCase("application/x-www-form-urlencoded")]
    [TestCase("multipart/form-data; boundary=x")]
    [TestCase("application/json-patch+json")]
    [TestCase("application/jsonx")]
    [TestCase("text/json")]
    [TestCase("application/json; charset=iso-8859-1")]
    [TestCase(null)]
    public async Task Wenn_die_einrichtung_nicht_als_json_kommt_dann_415_und_die_einrichtung_bleibt_offen(string? inhaltstyp)
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var antwort = await einrichtung.WennDieEinrichtungMitInhaltstypGesendetWirdAsync(inhaltstyp, "{\"passwort\":\"korrekt-pferd-42\"}");

        Assert.That(antwort.Status, Is.EqualTo(415));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("offen"));
    }

    [TestCase("Application/JSON")]
    [TestCase("application/json; charset=utf-8")]
    [TestCase("application/json; charset=\"utf-8\"")]
    public async Task Wenn_der_inhaltstyp_json_in_anderer_schreibweise_ist_dann_wird_festgelegt(string inhaltstyp)
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var antwort = await einrichtung.WennDieEinrichtungMitInhaltstypGesendetWirdAsync(inhaltstyp, "{\"passwort\":\"korrekt-pferd-42\"}");

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    [TestCase("{\"passwort\":", "anfrage.ungueltig")]
    [TestCase("{}", "anfrage.ungueltig")]
    [TestCase("{\"passwort\":42}", "anfrage.ungueltig")]
    [TestCase("[]", "anfrage.ungueltig")]
    [TestCase("{\"passwort\":\"\\ud83d\"}", "anfrage.ungueltig")]
    [TestCase("{\"passwort\":\"abcdefghijkl\\ude00\"}", "anfrage.ungueltig")]
    public async Task Wenn_der_json_inhalt_kein_passwort_traegt_dann_400_und_die_einrichtung_bleibt_offen(string inhalt, string fehlercode)
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var antwort = await einrichtung.WennDieEinrichtungMitInhaltstypGesendetWirdAsync("application/json", inhalt);

        Assert.That(antwort.Status, Is.EqualTo(400));
        Assert.That(SuperadminFestlegen.FehlercodeAus(antwort), Is.EqualTo(fehlercode));
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("offen"));
    }

    [Test]
    public async Task Wenn_eine_schreibende_anfrage_von_fremder_herkunft_kommt_dann_403_mit_und_ohne_sitzungscookie()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var festgelegt = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(SuperadminFestlegen.Beispielpasswort);
        var cookie = SuperadminFestlegen.SitzungscookieAus(festgelegt);
        var eigeneHerkunft = einrichtung.Instanz.Adresse;

        var fremd = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("anderes-passwort-99", cookie, "https://fremd.example");
        var fremdOhneCookie = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("anderes-passwort-99", null, "https://fremd.example");
        var eigen = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("anderes-passwort-99", cookie, eigeneHerkunft);

        Assert.That(fremd.Status, Is.EqualTo(403));
        Assert.That(SuperadminFestlegen.FehlercodeAus(fremd), Is.EqualTo("herkunft.unzulaessig"));
        Assert.That(fremdOhneCookie.Status, Is.EqualTo(403), "ADR-0012: die Herkunft zählt auch ohne Cookie");
        Assert.That(SuperadminFestlegen.FehlercodeAus(fremdOhneCookie), Is.EqualTo("herkunft.unzulaessig"));
        Assert.That(eigen.Status, Is.EqualTo(409));
    }

    [Test]
    public async Task Wenn_das_passwort_128_emoji_hat_dann_wird_es_angenommen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();

        var antwort = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(string.Concat(Enumerable.Repeat("\U0001F600", 128)));

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    [Test]
    public async Task Wenn_der_inhalt_genau_16_kib_gross_ist_dann_wird_er_noch_gelesen_und_ein_byte_mehr_wird_mit_413_abgewiesen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var genau = InhaltMitGroesse(16 * 1024);
        var eineMehr = InhaltMitGroesse(16 * 1024 + 1);

        var zuGross = await einrichtung.WennDieEinrichtungMitInhaltstypGesendetWirdAsync("application/json", eineMehr);
        var zustandNachAbweisung = await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync();
        var gelesen = await einrichtung.WennDieEinrichtungMitInhaltstypGesendetWirdAsync("application/json", genau);

        Assert.That(Encoding.UTF8.GetByteCount(genau), Is.EqualTo(16 * 1024));
        Assert.That(Encoding.UTF8.GetByteCount(eineMehr), Is.EqualTo(16 * 1024 + 1));
        Assert.That(zuGross.Status, Is.EqualTo(413));
        Assert.That(SuperadminFestlegen.FehlercodeAus(zuGross), Is.EqualTo("anfrage.zu-gross"));
        Assert.That(zustandNachAbweisung, Is.EqualTo("offen"));
        Assert.That(gelesen.Status, Is.EqualTo(400), "gelesen und als zu lang geprüft: " + gelesen.Inhalt);
        Assert.That(SuperadminFestlegen.FehlercodeAus(gelesen), Is.EqualTo("passwort.zu-lang"));
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public async Task Wenn_ein_28_mib_grosser_inhalt_kommt_dann_413_vor_und_nach_der_einrichtung_gestueckelt_oder_nicht(bool gestueckelt, bool nachDerEinrichtung)
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        string? cookie = null;
        if (nachDerEinrichtung)
        {
            var festgelegt = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(SuperadminFestlegen.Beispielpasswort);
            Assert.That(festgelegt.Status, Is.EqualTo(200));
            cookie = SuperadminFestlegen.SitzungscookieAus(festgelegt);
        }

        var antwort = await einrichtung.WennDieEinrichtungMitInhaltstypGesendetWirdAsync("application/json", InhaltMitGroesse(28 * 1024 * 1024), gestueckelt, cookie);

        var abweisungImProtokoll = await einrichtung.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "einrichtung.abgewiesen" && zeile.Stufe == "Warning" && zeile.Text("grund") == "inhalt-zu-gross", 10);
        Assert.That(abweisungImProtokoll, Is.True, "der Server hat den Inhalt wegen seiner Größe abgewiesen");
        Assert.That(antwort.GesetzteCookies, Is.Empty);
        Assert.That(await einrichtung.AnzahlSuperadminsAsync(), Is.EqualTo(nachDerEinrichtung ? 1 : 0));
        if (gestueckelt)
        {
            // Ein Server, der einen laufenden Upload abbricht, kann die Antwort verlieren (Verbindung zurückgesetzt).
            Assert.That(antwort.Status, Is.EqualTo(413).Or.EqualTo(0));
            return;
        }

        Assert.That(antwort.Status, Is.EqualTo(413));
        Assert.That(SuperadminFestlegen.FehlercodeAus(antwort), Is.EqualTo("anfrage.zu-gross"));
    }

    [Test]
    public async Task Wenn_die_einrichtung_abgeschlossen_ist_dann_wird_ein_kleiner_inhalt_mit_409_beantwortet_ohne_ihn_zu_deuten()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var festgelegt = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(SuperadminFestlegen.Beispielpasswort);

        var kaputt = await einrichtung.WennDieEinrichtungMitInhaltstypGesendetWirdAsync("application/json", "{\"passwort\":", cookie: SuperadminFestlegen.SitzungscookieAus(festgelegt));

        Assert.That(kaputt.Status, Is.EqualTo(409));
        Assert.That(SuperadminFestlegen.FehlercodeAus(kaputt), Is.EqualTo(EinrichtungAbgeschlossen));
    }

    [Test]
    public async Task Wenn_beim_festlegen_etwas_unerwartetes_scheitert_dann_500_und_eine_errorzeile_mit_pfad_aber_ohne_eingabe()
    {
        const string marke = "Kanbane-Marke-8421";
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await einrichtung.WennDieDatenbankWegbrichtAsync();

        var antwort = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync(marke);

        var fremd = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("egal-egal-egal", herkunft: "https://fremd.example");
        await einrichtung.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen", 10);
        var fehlerzeilen = einrichtung.Konsolenprotokoll().Where(zeile => zeile.Stufe == "Error" && zeile.Ereignis != "herkunft.abgewiesen").ToList();
        Assert.That(antwort.Status, Is.EqualTo(500));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
        Assert.That(fehlerzeilen, Has.Count.EqualTo(1), string.Join(" | ", einrichtung.Konsolenausgabe()));
        Assert.That(fehlerzeilen[0].Ereignis, Is.EqualTo("anfrage.fehlgeschlagen"));
        Assert.That(fehlerzeilen[0].Text("pfad"), Is.EqualTo(SuperadminFestlegen.Einrichtungspfad));
        Assert.That(fehlerzeilen[0].Text("ausnahme"), Is.Not.Empty);
        Assert.That(fehlerzeilen[0].Text("ausnahme"), Is.EqualTo("SqlException"), "Positivkontrolle: der Fehler kommt aus der Datenbank");
        Assert.That(fehlerzeilen[0].Zahl("sql_nummer"), Is.Not.Null, "die Fehlernummer des Servers steht in der Zeile");
        Assert.That(fremd.Status, Is.EqualTo(403));
        var abweisungen = einrichtung.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").ToList();
        Assert.That(abweisungen.Select(zeile => zeile.Zahl("status")), Is.EqualTo(new int?[] { 403 }), "die 500 ist keine Abweisung, nur die 403 der Nachlaufmarke");
        Assert.That(einrichtung.Konsolenausgabe(), Has.None.Contains("Marke-8421"));
    }

    private static string InhaltMitGroesse(int bytes)
    {
        const string rahmen = "{\"passwort\":\"\"}";
        return "{\"passwort\":\"" + new string('x', bytes - rahmen.Length) + "\"}";
    }

    private static string SetzeBeispielwerteEin(string weg)
    {
        var mitBeispielwerten = Regex.Replace(weg, "\\{[^}]+\\}", "beispiel");
        var giltFuerJedeMethode = mitBeispielwerten.StartsWith("* ", StringComparison.Ordinal);
        if (giltFuerJedeMethode)
        {
            return "GET" + mitBeispielwerten[1..];
        }

        return mitBeispielwerten;
    }
}

using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Category("Akzeptanz")]
public class AnmeldenUndAbmeldenTests
{
    private const string AnmeldungErforderlich = "{\"fehler\":\"anmeldung.erforderlich\"}";
    private const string AnmeldungFehlgeschlagen = "{\"fehler\":\"anmeldung.fehlgeschlagen\"}";
    private const string HerkunftUnzulaessig = "{\"fehler\":\"herkunft.unzulaessig\"}";

    [Test]
    public async Task Wenn_mi_sich_anmeldet_dann_200_mit_neuem_sitzungscookie_und_eine_neue_anmeldung_im_selben_browser_beendet_nur_dessen_alte_sitzung()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var browserA = await anmelden.GegebenMiIstAngemeldetAsync();
        var geraetB = await anmelden.GegebenMiIstAngemeldetAsync();

        var antwort = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, browserA);
        var neuInA = SuperadminFestlegen.SitzungscookieAus(antwort);
        var werMitNeuemWert = await anmelden.WerBinIchAsync(neuInA);
        var werMitAltemWert = await anmelden.WerBinIchAsync(browserA);
        var werAufGeraetB = await anmelden.WerBinIchAsync(geraetB);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo("{\"anmeldename\":\"mi\"}"));
        Assert.That(neuInA, Does.Match("^__Host-kanbanE-sitzung=[A-Za-z0-9_-]{43}$"));
        Assert.That(neuInA, Is.Not.EqualTo(browserA).And.Not.EqualTo(geraetB));
        var attribute = SuperadminFestlegen.CookieattributeAus(antwort);
        Assert.That(attribute, Does.Contain("secure").And.Contain("httponly").And.Contain("samesite=lax").And.Contain("path=/"));
        Assert.That(attribute.Any(attribut => attribut.StartsWith("domain", StringComparison.Ordinal)), Is.False);
        Assert.That(werMitNeuemWert.Status, Is.EqualTo(200));
        Assert.That(SuperadminFestlegen.AnmeldenameAus(werMitNeuemWert), Is.EqualTo("mi"));
        Assert.That(werMitNeuemWert.Kopfzeilen, Does.Contain("cache-control: no-store"));
        Assert.That(werMitAltemWert.Status, Is.EqualTo(401));
        Assert.That(werMitAltemWert.Inhalt, Is.EqualTo(AnmeldungErforderlich));
        Assert.That(werAufGeraetB.Status, Is.EqualTo(200));
        Assert.That(SuperadminFestlegen.AnmeldenameAus(werAufGeraetB), Is.EqualTo("mi"));
    }

    [Test]
    public async Task Wenn_das_passwort_falsch_oder_der_name_unbekannt_ist_dann_dieselbe_antwort_401_ohne_cookie()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var falschesPasswort = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, "mi-passwort-0816");
        var unbekannterName = await anmelden.WennSichEinClientAnmeldetAsync("xy", AnmeldenUndAbmelden.PasswortVonMi);
        var richtig = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

        foreach (var antwort in new[] { falschesPasswort, unbekannterName })
        {
            Assert.That(antwort.Status, Is.EqualTo(401));
            Assert.That(antwort.Inhalt, Is.EqualTo(AnmeldungFehlgeschlagen));
            Assert.That(antwort.GesetzteCookies, Is.Empty);
        }

        Assert.That(OhneDatum(unbekannterName.Kopfzeilen), Is.EqualTo(OhneDatum(falschesPasswort.Kopfzeilen)));
        Assert.That(OhneDatum(falschesPasswort.Kopfzeilen), Has.Some.StartWith("content-type: "), "Positivkontrolle: die Köpfe wurden gelesen");
        Assert.That(richtig.Status, Is.EqualTo(200), "Positivkontrolle: dieselbe Lage mit richtigem Passwort meldet an");
    }

    [Test]
    [Explicit("Zeit-Rauchprobe, kein Gate (R00005): von Hand mit --filter \"TestCategory=Zeitprobe\"")]
    [Category("Zeitprobe")]
    public async Task Wenn_unbekannter_name_und_falsches_passwort_abwechselnd_gemessen_werden_dann_brauchen_beide_vergleichbar_lange()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await anmelden.MissDieAnmeldungAsync("xy", "aufwaermen-00000");
        var falschesPasswort = new List<TimeSpan>();
        var unbekannterName = new List<TimeSpan>();

        for (var lauf = 0; lauf < 7; lauf++)
        {
            falschesPasswort.Add(await anmelden.MissDieAnmeldungAsync(AnmeldenUndAbmelden.Mi, "mi-passwort-0816"));
            unbekannterName.Add(await anmelden.MissDieAnmeldungAsync("xy", "mi-passwort-0816"));
        }

        var medianFalsch = Median(falschesPasswort);
        var medianUnbekannt = Median(unbekannterName);
        var verhaeltnis = Math.Max(medianFalsch, medianUnbekannt) / Math.Min(medianFalsch, medianUnbekannt);
        Assert.That(verhaeltnis, Is.LessThan(2.0), $"falsches Passwort {medianFalsch:F0} ms, unbekannter Name {medianUnbekannt:F0} ms");
        Assert.That(medianUnbekannt, Is.GreaterThan(40.0), "Rauchprobe: auch der unbekannte Name kostet einen Hash");
    }

    [TestCase("text/plain")]
    [TestCase(null)]
    public async Task Wenn_die_anmeldung_nicht_als_json_kommt_dann_415_ohne_cookie(string? inhaltstyp)
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var antwort = await anmelden.WennDieAnmeldungMitInhaltGesendetWirdAsync(inhaltstyp, "{\"anmeldename\":\"mi\",\"passwort\":\"mi-passwort-0815\"}");

        Assert.That(antwort.Status, Is.EqualTo(415));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }

    [TestCase("{\"anmeldename\":\"mi\"}")]
    [TestCase("{\"passwort\":\"mi-passwort-0815\"}")]
    [TestCase("{\"anmeldename\":\"mi\",\"passwort\":42}")]
    [TestCase("{\"anmeldename\":")]
    [TestCase("[]")]
    public async Task Wenn_ein_feld_fehlt_dann_400_anfrage_ungueltig(string inhalt)
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var antwort = await anmelden.WennDieAnmeldungMitInhaltGesendetWirdAsync("application/json", inhalt);

        Assert.That(antwort.Status, Is.EqualTo(400));
        Assert.That(antwort.Inhalt, Is.EqualTo("{\"fehler\":\"anfrage.ungueltig\"}"));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_anmeldung_groesser_als_16_kib_ist_dann_413_ohne_cookie_und_ein_einzelnes_surrogat_ist_400()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var fuellung = new string('x', 16 * 1024);

        var zuGross = await anmelden.WennDieAnmeldungMitInhaltGesendetWirdAsync("application/json", "{\"anmeldename\":\"mi\",\"passwort\":\"" + fuellung + "\"}");
        var surrogat = await anmelden.WennDieAnmeldungMitInhaltGesendetWirdAsync("application/json", "{\"anmeldename\":\"mi\",\"passwort\":\"\\ud83d\"}");

        Assert.That(await anmelden.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anmeldung.abgewiesen" && zeile.Stufe == "Warning" && zeile.Text("grund") == "inhalt-zu-gross", 10), Is.True, string.Join(" | ", anmelden.Konsolenausgabe()));
        Assert.That(zuGross.Status, Is.EqualTo(413));
        Assert.That(zuGross.Inhalt, Is.EqualTo("{\"fehler\":\"anfrage.zu-gross\"}"));
        Assert.That(zuGross.GesetzteCookies, Is.Empty);
        Assert.That(surrogat.Status, Is.EqualTo(400));
        Assert.That(surrogat.Inhalt, Is.EqualTo("{\"fehler\":\"anfrage.ungueltig\"}"));
    }

    [TestCase("mi", "")]
    [TestCase("", "mi-passwort-0815")]
    public async Task Wenn_ein_feld_leer_ist_dann_401_anmeldung_fehlgeschlagen(string anmeldename, string passwort)
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var antwort = await anmelden.WennSichEinClientAnmeldetAsync(anmeldename, passwort);

        Assert.That(antwort.Status, Is.EqualTo(401));
        Assert.That(antwort.Inhalt, Is.EqualTo(AnmeldungFehlgeschlagen));
    }

    [Test]
    public async Task Wenn_der_anmeldename_in_anderer_schreibweise_kommt_dann_meldet_er_mi_an()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var antwort = await anmelden.WennSichEinClientAnmeldetAsync("MI", AnmeldenUndAbmelden.PasswortVonMi);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo("{\"anmeldename\":\"mi\"}"));
    }

    [Test]
    public async Task Wenn_die_startseite_geladen_wird_dann_tragen_alle_eigenen_skripte_und_stile_eine_versionsangabe_und_index_html_gibt_es_nicht_unversioniert()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var startseite = await anmelden.WennEinClientRuftAsync("GET", "/");
        var index = await anmelden.WennEinClientRuftAsync("GET", "/index.html");
        var verweise = Regex.Matches(startseite.Inhalt, "(?:src|href)=\"(/[A-Za-z0-9_.-]+\\.(?:js|css))(\\?v=[0-9a-f]{12})?\"").ToList();

        Assert.That(startseite.Status, Is.EqualTo(200));
        Assert.That(startseite.Kopfzeilen, Does.Contain("cache-control: no-cache"));
        Assert.That(verweise.Select(treffer => treffer.Groups[1].Value), Is.SupersetOf(new[] { "/seite.js", "/einrichtung.js", "/anmeldung.js", "/kd-base.css", "/anmeldung.css" }));
        foreach (var verweis in verweise)
        {
            Assert.That(verweis.Groups[2].Success, Is.True, verweis.Value);
            var datei = await anmelden.WennEinClientRuftAsync("GET", verweis.Groups[1].Value + verweis.Groups[2].Value);
            Assert.That(datei.Status, Is.EqualTo(200), verweis.Value);
            Assert.That(datei.Kopfzeilen, Does.Contain("cache-control: public, max-age=3600"), verweis.Value);
        }

        Assert.That(index.Status, Is.EqualTo(200));
        Assert.That(index.Inhalt, Is.EqualTo(startseite.Inhalt), "auch /index.html kommt versioniert aus derselben Quelle");
    }

    [Test]
    public async Task Wenn_abgemeldet_wird_dann_unterscheidet_das_protokoll_eine_beendete_sitzung_von_keiner()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var cookie = await anmelden.GegebenMiIstAngemeldetAsync();

        await anmelden.WennSichEinClientAbmeldetAsync(cookie);
        var beendet = await anmelden.ProtokollEnthaeltBinnenSekundenAsync(zeile => IstAbmeldung(zeile, "beendet"), 10);
        await anmelden.WennSichEinClientAbmeldetAsync(cookie);
        await anmelden.WennSichEinClientAbmeldetAsync(null);
        await anmelden.WennSichEinClientAbmeldetAsync("__Host-kanbanE-sitzung=erfunden");
        var keine = await anmelden.ProtokollEnthaeltBinnenSekundenAsync(zeile => IstAbmeldung(zeile, "keine"), 10);

        var abmeldezeilen = anmelden.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anmeldung.abgemeldet").ToList();
        Assert.That(beendet, Is.True, string.Join(" | ", anmelden.Konsolenausgabe()));
        Assert.That(keine, Is.True);
        Assert.That(abmeldezeilen.Count(zeile => zeile.Text("sitzung") == "beendet"), Is.EqualTo(1), string.Join(" | ", abmeldezeilen));
        Assert.That(abmeldezeilen.Count(zeile => zeile.Text("sitzung") == "keine"), Is.EqualTo(3), string.Join(" | ", abmeldezeilen));
        Assert.That(abmeldezeilen.Select(zeile => zeile.Roh), Has.None.Contains("erfunden").And.None.Contains(cookie.Split('=')[1]));
    }

    [Test]
    public async Task Wenn_eine_fremde_herkunft_schreibt_dann_steht_im_protokoll_eine_warnzeile_mit_methode_und_pfad_aber_ohne_eingabe()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var cookie = await anmelden.GegebenMiIstAngemeldetAsync();

        var abmelden = await anmelden.WennSichEinClientAbmeldetAsync(cookie, AnmeldenUndAbmelden.FremdeHerkunft);
        var fremdeAnmeldung = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, herkunft: AnmeldenUndAbmelden.FremdeHerkunft);
        var ersteZeile = await anmelden.ProtokollEnthaeltBinnenSekundenAsync(zeile => IstHerkunftsabweisung(zeile, "DELETE"), 10);
        var zweiteZeile = await anmelden.ProtokollEnthaeltBinnenSekundenAsync(zeile => IstHerkunftsabweisung(zeile, "POST"), 10);

        Assert.That(abmelden.Status, Is.EqualTo(403));
        Assert.That(fremdeAnmeldung.Status, Is.EqualTo(403));
        Assert.That(ersteZeile, Is.True, string.Join(" | ", anmelden.Konsolenausgabe()));
        Assert.That(zweiteZeile, Is.True, string.Join(" | ", anmelden.Konsolenausgabe()));
        Assert.That(anmelden.Konsolenausgabe(), Has.None.Contains(AnmeldenUndAbmelden.PasswortVonMi).And.None.Contains(AnmeldenUndAbmelden.FremdeHerkunft));
    }

    [Test]
    public async Task Wenn_mi_sich_abmeldet_dann_204_mit_abgelaufenem_cookie_und_der_alte_wert_bekommt_401_auch_ohne_cookie_204()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var w1 = await anmelden.GegebenMiIstAngemeldetAsync();
        var werVorher = await anmelden.WerBinIchAsync(w1);

        var abgemeldet = await anmelden.WennSichEinClientAbmeldetAsync(w1);
        var werNachher = await anmelden.WerBinIchAsync(w1);
        var ohneCookie = await anmelden.WennSichEinClientAbmeldetAsync(null);
        var mitUnbekanntemCookie = await anmelden.WennSichEinClientAbmeldetAsync("__Host-kanbanE-sitzung=erfunden");

        Assert.That(werVorher.Status, Is.EqualTo(200));
        Assert.That(abgemeldet.Status, Is.EqualTo(204));
        var gesetzt = abgemeldet.GesetzteCookies.Single(zeile => zeile.StartsWith("__Host-kanbanE-sitzung=", StringComparison.Ordinal));
        var attribute = gesetzt.Split(';').Select(teil => teil.Trim().ToLowerInvariant()).ToList();
        Assert.That(attribute[0], Is.EqualTo("__host-kanbane-sitzung="));
        Assert.That(attribute, Does.Contain("max-age=0").And.Contain("secure").And.Contain("httponly").And.Contain("path=/"));
        Assert.That(werNachher.Status, Is.EqualTo(401));
        Assert.That(werNachher.Inhalt, Is.EqualTo(AnmeldungErforderlich));
        Assert.That(ohneCookie.Status, Is.EqualTo(204));
        Assert.That(mitUnbekanntemCookie.Status, Is.EqualTo(204));
    }

    [Test]
    public async Task Wenn_ein_client_ohne_sitzung_jeden_registrierten_endpunkt_abtastet_dann_401_ausser_an_den_anonymen_wegen()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var registrierte = anmelden.RegistrierteApiWege();
        string[] anonymErwartet =
        [
            "DELETE /api/sitzung immer", "GET /api immer", "GET /api/endpunkte immer", "GET /api/instanz immer", "GET /api/openapi.json immer",
            "GET /api/zertifikat immer", "POST /api/einrichtung/superadmin einrichtung", "POST /api/sitzung immer"
        ];

        var anonymRegistriert = registrierte.Where(weg => weg.Anonym != "nein").Select(weg => $"{weg} {weg.Anonym}").Order(StringComparer.Ordinal).ToList();
        Assert.That(anonymRegistriert, Is.EqualTo(anonymErwartet), string.Join(" | ", anmelden.Konsolenausgabe()));
        Assert.That(registrierte.Select(weg => weg.ToString()), Does.Contain("GET /api/wer"));

        var abgetastet = 0;
        foreach (var weg in registrierte.Where(weg => weg.Anonym != "immer"))
        {
            var methode = MethodeFuerDieAbtastung(weg.Methode);
            var pfad = Regex.Replace(weg.Pfad, "\\{[^}]+\\}", "beispiel");
            var antwort = await anmelden.WennEinClientRuftAsync(methode, pfad);

            Assert.That(antwort.Status, Is.EqualTo(401), weg.ToString());
            Assert.That(antwort.Inhalt, Is.EqualTo(AnmeldungErforderlich), weg.ToString());
            abgetastet++;
        }

        foreach (var weg in new[] { "GET /api/gibt-es-nicht", "GET /API/wer", "POST /api/instanz", "PUT /api/sitzung", "GET /api/sitzung" })
        {
            var teile = weg.Split(' ');
            var antwort = await anmelden.WennEinClientRuftAsync(teile[0], teile[1]);
            Assert.That(antwort.Status, Is.EqualTo(401), weg);
            Assert.That(antwort.Inhalt, Is.EqualTo(AnmeldungErforderlich), weg);
        }

        var instanz = await anmelden.WennEinClientRuftAsync("GET", "/api/instanz");
        Assert.That(abgetastet, Is.GreaterThanOrEqualTo(3), "Positivkontrolle: die Abtastung lief über mehrere Wege");
        Assert.That(instanz.Status, Is.EqualTo(200), "Positivkontrolle: ein anonymer Weg antwortet ohne Sitzung");
    }

    [Test]
    public async Task Wenn_sich_eine_fremde_herkunft_anmeldet_dann_403_ohne_cookie_eigene_und_fehlende_herkunft_melden_an()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var fremd = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, herkunft: AnmeldenUndAbmelden.FremdeHerkunft);
        var fremdeStelleOhneHerkunft = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, abrufStelle: "cross-site");
        var eigen = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, herkunft: anmelden.EigeneHerkunft);
        var agent = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

        Assert.That(fremd.Status, Is.EqualTo(403));
        Assert.That(fremd.Inhalt, Is.EqualTo(HerkunftUnzulaessig));
        Assert.That(fremd.GesetzteCookies, Is.Empty);
        Assert.That(fremdeStelleOhneHerkunft.Status, Is.EqualTo(403));
        Assert.That(fremdeStelleOhneHerkunft.GesetzteCookies, Is.Empty);
        Assert.That(eigen.Status, Is.EqualTo(200));
        Assert.That(SuperadminFestlegen.SitzungscookieAus(eigen), Is.Not.Null);
        Assert.That(agent.Status, Is.EqualTo(200));
    }

    [Test]
    public async Task Wenn_eine_fremde_herkunft_abmeldet_dann_403_und_die_sitzung_bleibt()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var cookie = await anmelden.GegebenMiIstAngemeldetAsync();

        var fremd = await anmelden.WennSichEinClientAbmeldetAsync(cookie, AnmeldenUndAbmelden.FremdeHerkunft);
        var wer = await anmelden.WerBinIchAsync(cookie);

        Assert.That(fremd.Status, Is.EqualTo(403));
        Assert.That(fremd.Inhalt, Is.EqualTo(HerkunftUnzulaessig));
        Assert.That(wer.Status, Is.EqualTo(200));
        Assert.That(SuperadminFestlegen.AnmeldenameAus(wer), Is.EqualTo("mi"));
    }

    [Test]
    public async Task Wenn_mi_mit_der_marke_scheitert_und_dann_anmeldet_dann_steht_kein_passwort_in_ausgabe_oder_antwort_und_kein_name_beim_fehlschlag()
    {
        const string marke = "Kanbane-Marke-5517";
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();

        var vergeblich = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, marke);
        var erfolgreich = await anmelden.WennSichEinClientAnmeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        var ausgabe = anmelden.Konsolenausgabe();

        Assert.That(vergeblich.Status, Is.EqualTo(401));
        Assert.That(erfolgreich.Status, Is.EqualTo(200));
        Assert.That(anmelden.AlleGesendetenInhalte, Has.Some.Contains(marke), "Positivkontrolle: die Marke ging hinaus");
        Assert.That(anmelden.AlleGesendetenInhalte, Has.Some.Contains(AnmeldenUndAbmelden.PasswortVonMi), "Positivkontrolle: das Passwort ging hinaus");
        var fehlschlagszeilen = anmelden.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anmeldung.fehlgeschlagen").Select(zeile => zeile.Roh).ToList();
        Assert.That(fehlschlagszeilen, Is.Not.Empty, "Positivkontrolle: der Fehlschlag steht im Protokoll");
        Assert.That(ausgabe, Has.Some.Contains("anmeldung.angemeldet"), "Positivkontrolle: die Anmeldung steht im Protokoll");
        foreach (var gesucht in new[] { marke, AnmeldenUndAbmelden.PasswortVonMi, "Marke-55", "passwort-08" })
        {
            Assert.That(ausgabe, Has.None.Contains(gesucht), gesucht);
            Assert.That(anmelden.AlleAntworten.Select(antwort => antwort.Inhalt + string.Join(";", antwort.Kopfzeilen)), Has.None.Contains(gesucht), gesucht);
        }

        foreach (var zeile in fehlschlagszeilen)
        {
            Assert.That(Regex.IsMatch(zeile, "\\bmi\\b"), Is.False, zeile);
        }
    }

    private static bool IstAbmeldung(Protokollzeile zeile, string sitzung)
    {
        return zeile.Ereignis == "anmeldung.abgemeldet" && zeile.Text("sitzung") == sitzung;
    }

    private static bool IstHerkunftsabweisung(Protokollzeile zeile, string methode)
    {
        return zeile.Ereignis == "herkunft.abgewiesen" && zeile.Stufe == "Warning" && zeile.Text("methode") == methode && zeile.Text("pfad") == "/api/sitzung";
    }

    private static string MethodeFuerDieAbtastung(string methode)
    {
        if (methode == "*")
        {
            return "GET";
        }

        return methode;
    }

    private static List<string> OhneDatum(string[] kopfzeilen)
    {
        return kopfzeilen.Where(zeile => !zeile.StartsWith("date: ", StringComparison.Ordinal)).ToList();
    }

    private static double Median(List<TimeSpan> dauern)
    {
        var sortiert = dauern.Select(dauer => dauer.TotalMilliseconds).Order().ToList();
        return sortiert[sortiert.Count / 2];
    }
}

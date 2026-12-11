using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00088 K1–K10 (F0028, B0860, B0861) über den API-Treiber gegen das echte Programm; Zeilen der Angriffsmatrix I0229 im Namen.
// „Rechnung“ liegt auf „Entwicklung“ und „Personal“ (T1), „Login“ nur auf „Entwicklung“ (T2), „Gehalt“ nur auf „Personal“ (T3, für mi unsichtbar).
[TestFixture]
[Category("Akzeptanz")]
public sealed class TeilaufgabeAusgliedernUeberDieApiTests
{
    private const string Marke = "Marke-Teilaufgabe-234";

    [Test]
    public async Task K1_Wenn_mi_B_ausgliedert_dann_antwortet_201_mit_der_neuen_Aufgabe_und_A_C_bleiben_die_Historie_nennt_sie_und_je_Board_geht_eine_Meldung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"));
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var c = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"));
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, b, "{\"erledigt\":false,\"text\":\"B\"}"), 200, "B", false, 1);
        var stand = JsonDocument.Parse((await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).Inhalt).RootElement.GetProperty("version").GetInt32();
        var beiEntwicklung = new List<Stromrahmen?>();
        var beiPersonal = new List<Stromrahmen?>();
        Apiantwort? antwort = null;

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                antwort = await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1);
                beiEntwicklung.Add(await liesEntwicklung());
                beiEntwicklung.Add(await liesEntwicklung());
                beiPersonal.Add(await liesPersonal());
            });
        });

        var neu = AufgabeLesen.DannIstAusgegliedert(antwort!, "B", "entwicklung", "Zu erledigen");
        Assert.That(neu.GetProperty("nummer").GetProperty("anzeige").GetString(), Is.EqualTo("entwicklung#3"));
        Assert.That((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]), Is.EqualTo(new[] { "A", "C" }));
        var historie = (await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung)).Split('~').Last(zeile => zeile.StartsWith("teilaufgabe.entfernt|", StringComparison.Ordinal));
        Assert.That(historie, Is.EqualTo($"teilaufgabe.entfernt|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\",\"erledigt\":false,\"version\":1,\"nach\":\"{a}\",\"neueAufgabeId\":\"{neu.GetProperty("id").GetString()}\"}}|-"));
        Assert.That(historie, Does.Not.Contain("position").IgnoreCase);
        var gelesen = JsonDocument.Parse((await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).Inhalt).RootElement;
        Assert.That(gelesen.GetProperty("version").GetInt32(), Is.EqualTo(stand), "der Stand der Quelle bleibt");
        Assert.That(gelesen.GetProperty("teilaufgaben").EnumerateArray().Select(eintrag => eintrag.GetProperty("id").GetString()), Is.EqualTo(new[] { a, c }));
        Assert.That(beiEntwicklung.Select(rahmen => rahmen?.Art), Is.EquivalentTo(new[] { "aufgabe.geaendert", "aufgabe.angelegt" }), "Entwicklung: eine Änderung der Quelle und eine Anlage");
        Assert.That(beiPersonal.Select(rahmen => rahmen?.Art), Is.EqualTo(new[] { "aufgabe.geaendert" }), "Personal: nur die Änderung der Quelle");
        foreach (var rahmen in beiEntwicklung.Concat(beiPersonal))
        {
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            var text = rahmen.Daten;
            Assert.That(text, Does.Not.Contain("\"B\"").And.Not.Contain(b).And.Not.Contain("entwicklung#"), "weder Titel noch Teilaufgabenkennung noch Nummer");
            Assert.That(daten.RootElement.GetProperty("aufgabe").GetGuid(), Is.EqualTo(rahmen.Art == "aufgabe.angelegt" ? Guid.Parse(neu.GetProperty("id").GetString()!) : fall.Rechnung));
        }

        var rueckwaerts = await fall.WennGelesenWirdAsync(mi, neu.GetProperty("id").GetString()!);
        Assert.That(JsonDocument.Parse(rueckwaerts.Inhalt).RootElement.GetProperty("titel").GetString(), Is.EqualTo("B"), "die neue Aufgabe ist lesbar");
    }

    [Test]
    public async Task K2_K5_P6_Wenn_eine_Zielspalte_gewaehlt_ist_dann_steht_die_Aufgabe_dort_und_jede_unzulaessige_Spalte_ist_dasselbe_400()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vertrieb = await fall.GegebenMiHatBoardAngelegtAsync("Vertrieb");
        var inArbeit = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var fremd = await fall.SpalteAsync(vertrieb, "In Arbeit");
        var personal = fall.SpalteInArbeitVonPersonal;
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var rechnung = fall.Rechnung.ToString();
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var vorher = await fall.BestandAsync();

        foreach (var spalte in new[] { "999999", "0", "-1", "2147483648", "null", "\"1\"", "1.0", "true", "[]", "{}", fremd.ToString(), personal.ToString() })
        {
            var antwort = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, $"{{\"board\":\"entwicklung\",\"version\":1,\"spalte\":{spalte}}}");
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 400, "spalte.ungueltig");
        }

        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher), "nichts angelegt, keine Nummer verbraucht");
        AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1, inArbeit), "B", "entwicklung", "In Arbeit");
    }

    [Test]
    public async Task K6_Wenn_die_Teilaufgabe_500_Codepunkte_hat_dann_ist_der_Titel_gekuerzt_und_die_Beschreibung_der_volle_Text()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var lang = string.Concat(Enumerable.Repeat("😀", 499)) + "x";
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, lang));

        var neu = AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1),
            string.Concat(Enumerable.Repeat("😀", 199)) + "…", "entwicklung", "Zu erledigen");

        var gelesen = JsonDocument.Parse((await fall.WennGelesenWirdAsync(mi, neu.GetProperty("id").GetString()!)).Inhalt).RootElement;
        Assert.That(gelesen.GetProperty("beschreibung").GetString(), Is.EqualTo(lang), "der volle Text, 500 Codepunkte");
        Assert.That(gelesen.GetProperty("titel").GetString()!.EnumerateRunes().Count(), Is.EqualTo(200));
        var verlauf = (await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung)).Split('~').Single(zeile => zeile.StartsWith("teilaufgabe.entfernt|", StringComparison.Ordinal));
        using var wert = JsonDocument.Parse(verlauf.Split('|')[1]);
        Assert.That(wert.RootElement.GetProperty("text").GetString(), Is.EqualTo(lang), "der volle Text steht auch im Verlauf der Quelle");
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains("😀", StringComparison.Ordinal)), Is.Empty, "nie der Text im Protokoll");
    }

    [Test]
    public async Task K7_P3_P5_P7_L3_Wenn_Form_Felder_Typ_oder_Groesse_nicht_stimmen_dann_400_413_415_vor_der_Datenbank_und_ohne_Wirkung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();
        var rechnung = fall.Rechnung.ToString();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var vorher = await fall.BestandAsync();
        const string Gut = "\"board\":\"entwicklung\",\"version\":1";
        (string Koerper, string Code)[] formfehler =
        [
            ("{\"version\":1}", "board.fehlt"), ("{\"board\":null,\"version\":1}", "board.fehlt"), ("{\"board\":5,\"version\":1}", "board.fehlt"),
            ("{\"board\":true,\"version\":1}", "board.fehlt"), ("{\"board\":[],\"version\":1}", "board.fehlt"), ("{\"board\":{},\"version\":1}", "board.fehlt"),
            ("{\"board\":\"\",\"version\":1}", "board.fehlt"), ("{\"board\":\"   \",\"version\":1}", "board.fehlt"),
            ("{\"board\":\"entwicklung\",\"board\":\"personal\",\"version\":1}", "board.fehlt"),
            ("{\"board\":\"entwicklung\"}", "version.ungueltig"), ("{\"board\":\"entwicklung\",\"version\":null}", "version.ungueltig"),
            ("{\"board\":\"entwicklung\",\"version\":\"1\"}", "version.ungueltig"), ("{\"board\":\"entwicklung\",\"version\":1.0}", "version.ungueltig"),
            ("{\"board\":\"entwicklung\",\"version\":1e0}", "version.ungueltig"), ("{\"board\":\"entwicklung\",\"version\":true}", "version.ungueltig"),
            ("{\"board\":\"entwicklung\",\"version\":-1}", "version.ungueltig"), ("{\"board\":\"entwicklung\",\"version\":0}", "version.ungueltig"),
            ("{\"board\":\"entwicklung\",\"version\":01}", "anfrage.ungueltig"), ("{\"board\":\"entwicklung\",\"version\":2147483648}", "version.ungueltig"),
            ("{\"board\":\"entwicklung\",\"version\":[]}", "version.ungueltig"), ("{\"board\":\"entwicklung\",\"version\":{}}", "version.ungueltig"),
            ("{\"board\":\"entwicklung\",\"version\":" + new string('9', 900) + "}", "version.ungueltig"),
            ("{\"board\":\"entwicklung\",\"version\":1,\"version\":2}", "version.ungueltig"),
            ("{\"board\":\"entwicklung\",\"version\":1,\"spalte\":1,\"spalte\":2}", "spalte.ungueltig"),
            ("{" + Gut + ",\"titel\":\"x\"}", "anfrage.ungueltig"), ("{" + Gut + ",\"text\":\"x\"}", "anfrage.ungueltig"), ("{" + Gut + ",\"beschreibung\":\"x\"}", "anfrage.ungueltig"),
            ("{" + Gut + ",\"klasse\":\"bug\"}", "anfrage.ungueltig"), ("{" + Gut + ",\"zustaendige\":[\"mi\"]}", "anfrage.ungueltig"),
            ("{" + Gut + ",\"neueAufgabeId\":\"" + Guid.NewGuid() + "\"}", "anfrage.ungueltig"), ("{" + Gut + ",\"quelleAufgabeId\":\"" + Guid.NewGuid() + "\"}", "anfrage.ungueltig"),
            ("{" + Gut + ",\"ausgegliedertAus\":{}}", "anfrage.ungueltig"), ("{" + Gut + ",\"position\":1}", "anfrage.ungueltig"), ("{" + Gut + ",\"nach\":null}", "anfrage.ungueltig"),
            ("{" + Gut + ",\"benutzerId\":1,\"boardId\":1}", "anfrage.ungueltig"), ("[]", "anfrage.ungueltig"), ("{}", "board.fehlt"), ("", "anfrage.ungueltig"),
            ("null", "anfrage.ungueltig"), ("{" + Gut + ",}", "anfrage.ungueltig"), ("{" + Gut + "} // x", "anfrage.ungueltig"), ("\ufeff{" + Gut + "}", "anfrage.ungueltig"),
            ("{\"board\":\"\\ud83d\",\"version\":1}", "anfrage.ungueltig"), ("{" + Gut + "}\0", "anfrage.ungueltig"), (new string('[', 400), "anfrage.ungueltig"),
            ("{\"a\":" + string.Concat(Enumerable.Repeat("{\"a\":", 90)) + "1" + new string('}', 91) + "}", "anfrage.ungueltig")
        ];

        var vorDenFormfehlern = await fall.FachlicheAbfragenAsync();
        foreach (var (koerper, code) in formfehler)
        {
            var antwort = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, koerper);
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 400, code);
        }

        foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data; boundary=x", "application/json-patch+json" })
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, "{" + Gut + "}", typ), 415, "anfrage.kein-json");
        }

        foreach (var ungueltig in new[] { "abc", "", "{" + Guid.NewGuid() + "}", Guid.NewGuid().ToString("N"), Guid.NewGuid() + "x", "00000000-0000-0000-0000-000000000000", "ausgliedern", "entfernen", "wiederherstellen" })
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, string.IsNullOrEmpty(ungueltig) ? "%20" : ungueltig, "{" + Gut + "}"), 400,
                "teilaufgabe.kennung-ungueltig");
        }

        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, "abc", b, "{" + Gut + "}"), 400, "aufgabe.ungueltig");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, "abc", "{" + Gut + "}", "text/plain"), 400, "teilaufgabe.kennung-ungueltig");
        var zuGross = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, ("{" + Gut + "}").PadRight(1025));
        AufgabeLesen.DannWurdeAbgewiesen(zuGross, 413, "anfrage.zu-gross");

        Assert.That(await fall.FachlicheAbfragenAsync() - vorDenFormfehlern, Is.Zero, "kein Formfehler (400, 413, 415) berührt die Aufgaben-Tabellen");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "nichts verändert");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher), "keine Aufgabe, keine Nummer verbraucht");
        AufgabeLesen.DannIstAusgegliedert(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, ("{" + Gut + "}").PadRight(1024)), "B", "entwicklung", "Zu erledigen");
    }

    [Test]
    public async Task T3_Wenn_der_Altbestand_ein_Zeichen_traegt_das_die_heutige_Regel_abweist_dann_antwortet_400_teilaufgabe_ungueltig_und_nichts_wird_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var alt = Guid.NewGuid();
        await fall.GegebenEinAltbestandTextAsync(fall.Rechnung, alt, "mi", "zwei\nZeilen");
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var vorher = await fall.BestandAsync();

        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, alt.ToString(), "entwicklung", 1), 400, "teilaufgabe.ungueltig");

        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher), "keine Aufgabe, keine Nummer verbraucht");
    }

    [Test]
    public async Task L1_Wenn_der_Koerper_ueber_1_KiB_ankommt_dann_wird_er_nie_ueber_die_Grenze_gelesen_und_die_Verbindung_schliesst()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var ziel = TeilaufgabeApi.AusgliedernWeg(fall.Rechnung.ToString(), b);
        var bestand = await fall.TeilaufgabenbestandAllerAsync();

        var kopfZuGross = await fall.WennEinTeilaufgabenkoerperAngekuendigtWirdAsync(mi, ziel, 1_025, "POST");
        var kopfGrossesMass = await fall.WennEinTeilaufgabenkoerperAngekuendigtWirdAsync(mi, ziel, 16_385, "POST");
        var chunkZuGross = await fall.WennEinUnendlicherTeilaufgabenChunkKommtAsync(mi, ziel, 64 * 1024, "POST");
        var gestueckelt = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung.ToString(), b, "{\"board\":\"entwicklung\",\"version\":1}".PadRight(1_025), gestueckelt: true);

        Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "), "Content-Length 1 025 ohne Lesen");
        Assert.That(kopfGrossesMass, Does.StartWith("HTTP/1.1 413 "), "Content-Length 16 385: die 16 KiB der übrigen Wege gelten hier nicht");
        Assert.That(chunkZuGross, Does.StartWith("HTTP/1.1 413 "), "chunked, ohne Länge, nach höchstens 1 KiB gelesen");
        AufgabeLesen.DannWurdeAbgewiesen(gestueckelt, 413, "anfrage.zu-gross");
        var gelesen = await fall.GelesenerKoerperJeAntwortAsync("POST", liste => liste.Count >= 4);
        Assert.That(gelesen.Where(bytes => bytes is not null).Max(), Is.LessThanOrEqualTo(1_025), "gelesene Körperbytes: nie mehr als Grenze + 1");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand));
    }

    [Test]
    public async Task A1_A2_A4_B1_Wenn_kein_Ausweis_ein_Key_eine_fremde_Herkunft_oder_jb_kommt_dann_wird_abgewiesen_bevor_etwas_verraten_oder_geschrieben_wird()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var rechnung = fall.Rechnung.ToString();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B " + Marke));
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var koerper = "{\"board\":\"entwicklung\",\"version\":1}";
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var vorher = await fall.BestandAsync();

        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(null, rechnung, b, koerper), 401, "anmeldung.erforderlich");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync("kaputt=1", rechnung, b, koerper), 401, "anmeldung.erforderlich");
        var unbekannteTeilaufgabe = Guid.NewGuid().ToString();
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(null, rechnung, unbekannteTeilaufgabe, koerper, autorisierung: key),
            await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, unbekannteTeilaufgabe, koerper), "I0031: unbekannte Teilaufgabe ausgliedern, Key wie Sitzung");
        foreach (var herkunft in new[] { "https://boese.example", "null", "http://localhost:1" })
        {
            var fremd = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, koerper, herkunft: herkunft);
            Assert.That((fremd.Status, fremd.Inhalt), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")), herkunft);
        }

        var crossSite = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, "kein json", "text/plain", zusatzkoepfe: [new("Sec-Fetch-Site", "cross-site")]);
        Assert.That((crossSite.Status, crossSite.Inhalt), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")), "403 vor Kennungs-, Körper- und Datenbankprüfung");
        foreach (var kennung in new[] { b, Guid.NewGuid().ToString() })
        {
            foreach (var board in new[] { "entwicklung", "gibt-es-nicht" })
            {
                AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(jb, rechnung, kennung, $"{{\"board\":\"{board}\",\"version\":1}}"), 403, "recht.fehlt");
            }
        }

        var passwort = await fall.GegebenJbStehtUnterPasswortpflichtAsync();
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(passwort, rechnung, b, koerper), 403, "passwort.wechsel-erforderlich");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
        AufgabeLesen.DannIstAusgegliedert(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, koerper, herkunft: null), "B " + Marke, "entwicklung", "Zu erledigen");
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains(Marke, StringComparison.Ordinal)), Is.Empty, "nie der Text im Protokoll");
    }

    [Test]
    public async Task P2_P8_B3_B8_Wenn_Aufgabe_Board_oder_Teilaufgabe_nicht_erreichbar_sind_dann_ist_jeder_Grund_dieselbe_Antwort_in_jeder_Variante()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vertrieb = await fall.GegebenMiHatBoardAngelegtAsync("Vertrieb");
        var rechnung = fall.Rechnung.ToString();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var e = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "E Marke-T2-234"));
        var g = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Gehalt, "G Marke-T3-234"));
        var z = Guid.NewGuid().ToString();
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var vorher = await fall.BestandAsync();

        // Aufgabe: unsichtbar und unbekannt byte-gleich, auch mit gültigem, unbekanntem und fremdem Board
        var unbekannt = Guid.NewGuid().ToString();
        foreach (var board in new[] { "entwicklung", "personal", "gibt-es-nicht" })
        {
            foreach (var version in new[] { 1, 9 })
            {
                var koerper = $"{{\"board\":\"{board}\",\"version\":{version}}}";
                var unsichtbar = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, fall.Gehalt.ToString(), g, koerper);
                var nieDa = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, unbekannt, g, koerper);
                AufgabeLesen.DannWurdeAbgewiesen(unsichtbar, 404, "aufgabe.nicht-gefunden");
                Assert.That(AufgabeLesen.Koerper(unsichtbar), Is.EqualTo(AufgabeLesen.Koerper(nieDa)));
                Assert.That(AufgabeLesen.VergleichbareKopfzeilen(unsichtbar), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(nieDa)));
            }
        }

        // Board: unbekannt, nicht Board der Quelle (Vertrieb), unsichtbar (Personal): dasselbe 404, ohne den gesendeten Slug
        var boards = new List<Apiantwort>();
        foreach (var board in new[] { "gibt-es-nicht", vertrieb, "personal", "Entwicklung", "entwicklung%20", "' OR 1=1--", "entwicklung\\r\\nFAKE" })
        {
            boards.Add(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, $"{{\"board\":\"{board}\",\"version\":1}}"));
        }

        foreach (var antwort in boards)
        {
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 404, "board.nicht-gefunden");
            Assert.That(AufgabeLesen.Koerper(antwort), Is.EqualTo(AufgabeLesen.Koerper(boards[0])), "byte-gleich, ohne Slug, Titel oder Boardzahl");
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(antwort), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(boards[0])));
        }

        // Teilaufgabe: fremd (E an Rechnung), unsichtbar (G), unbekannt
        var teilaufgaben = new List<Apiantwort>();
        foreach (var kennung in new[] { e, g, z })
        {
            teilaufgaben.Add(await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, kennung, "{\"board\":\"entwicklung\",\"version\":1}"));
        }

        foreach (var antwort in teilaufgaben)
        {
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 404, "teilaufgabe.nicht-gefunden");
            Assert.That(AufgabeLesen.Koerper(antwort), Is.EqualTo(AufgabeLesen.Koerper(teilaufgaben[0])));
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(antwort), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(teilaufgaben[0])));
        }

        // Stand veraltet: 409 ohne den aktuellen Stand
        var veraltet = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, b, "{\"board\":\"entwicklung\",\"version\":7}");
        AufgabeLesen.DannWurdeAbgewiesen(veraltet, 409, "teilaufgabe.veraltet");

        var alleAntworten = string.Concat(boards.Concat(teilaufgaben).Append(veraltet).Select(antwort => antwort.Inhalt));
        Assert.That(alleAntworten, Does.Not.Contain("Marke-").And.Not.Contain("personal").And.Not.Contain(vertrieb).And.Not.Contain("Rechnung"), "kein Text, kein Titel, kein Slug in einer Abweisung");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher), "keine Aufgabe, keine Nummer verbraucht");
        var protokoll = string.Join("\n", fall.GanzesProtokoll());
        Assert.That(protokoll, Does.Not.Contain("FAKE"), "der gesendete Slug steht nie im Protokoll, auch nicht mit Zeilenumbruch");
        Assert.That(protokoll, Does.Not.Contain("Marke-T"), "nie der Text im Protokoll");
    }

    [Test]
    public async Task K3_K4_B2_Wenn_der_Superadmin_nach_Personal_ausgliedert_dann_entsteht_die_Aufgabe_dort_und_mi_darf_es_nicht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var c = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"));

        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "personal", 1), 404, "board.nicht-gefunden");
        var neu = AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(fall.Superadmin, fall.Rechnung, c, "personal", 1), "C", "personal", "Zu erledigen");

        Assert.That(neu.GetProperty("nummer").GetProperty("anzeige").GetString(), Is.EqualTo("personal#2"), "die Nummer kommt aus dem Kreis des Zielboards");
    }

    [Test]
    public async Task K8_W1_W6_Wenn_B_ausgegliedert_wurde_dann_ist_das_Wiederherstellen_409_und_die_Kennung_fuer_die_Anlage_vergeben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var c = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"));
        var d = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "D"));
        AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B", "entwicklung", "Zu erledigen");
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, d), "D");
        var vorher = await fall.TeilaufgabenbestandAllerAsync();

        var einzeln = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, b);
        var gemischt = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, d, b);
        var anlage = await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B", Guid.Parse(b));
        var fremd = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Login, b);
        var unbekannt = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Login, Guid.NewGuid().ToString());

        AufgabeLesen.DannWurdeAbgewiesen(einzeln, 409, "teilaufgabe.ausgegliedert");
        AufgabeLesen.DannWurdeAbgewiesen(gemischt, 409, "teilaufgabe.ausgegliedert");
        AufgabeLesen.DannWurdeAbgewiesen(anlage, 409, "teilaufgabe.kennung-vergeben");
        AufgabeLesen.DannWurdeAbgewiesen(fremd, 404, "teilaufgabe.nicht-gefunden");
        Assert.That(fremd.Inhalt, Is.EqualTo(unbekannt.Inhalt), "der Grund „ausgegliedert“ erscheint nur an dieser Aufgabe");
        Assert.That(einzeln.Inhalt, Does.Not.Contain("entwicklung").And.Not.Contain("#"), "der Fehlerkörper nennt die neue Aufgabe nicht");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(vorher), "nichts geschrieben: auch „D“ bleibt entfernt");
        AufgabeLesen.DannSindWiederhergestellt(await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, d), "D");
        _ = c;
    }

    [Test]
    public async Task S3_S4_Wenn_zwei_Anfragen_zugleich_kommen_oder_wiederholt_wird_dann_entsteht_genau_eine_Aufgabe_und_die_zweite_findet_die_Teilaufgabe_nicht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var vorher = await fall.BestandAsync();

        var zugleich = await Task.WhenAll(fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1),
            fall.WennTeilaufgabeAusgegliedertWirdAsync(fall.Superadmin, fall.Rechnung, b, "entwicklung", 1));

        Assert.That(zugleich.Count(antwort => antwort.Status == 201), Is.EqualTo(1), "genau ein 201");
        var andere = zugleich.Single(antwort => antwort.Status != 201);
        AufgabeLesen.DannWurdeAbgewiesen(andere, 404, "teilaufgabe.nicht-gefunden");
        var nachher = await fall.BestandAsync();
        Assert.That(nachher[0] - vorher[0], Is.EqualTo(1), "genau eine neue Aufgabe");
        var wiederholt = await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1);
        AufgabeLesen.DannWurdeAbgewiesen(wiederholt, 404, "teilaufgabe.nicht-gefunden");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(nachher), "die Wiederholung legt nichts an");
    }

    [Test]
    public async Task K9_Wenn_zwanzig_Ausgliederungen_zwanzig_Anlagen_und_Bewegungen_zugleich_laufen_dann_gibt_es_keine_5xx_und_die_Nummern_sind_lueckenlos()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await fall.GegebenDieTeilaufgabenAsync(fall.Rechnung, "mi", "T", 20);
        var kennungen = (await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[1]).ToArray();
        Assert.That(kennungen, Has.Length.EqualTo(20));
        var inArbeit = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var zuErledigen = await fall.SpalteAsync("entwicklung", "Zu erledigen");

        var aufrufe = new List<Task<Apiantwort>>();
        for (var zahl = 0; zahl < 20; zahl++)
        {
            var kennung = kennungen[zahl];
            var nummer = zahl;
            aufrufe.Add(Task.Run(() => fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, kennung, "entwicklung", 1)));
            aufrufe.Add(Task.Run(() => fall.WennEinClientAnlegtAsync(mi, $"Anlage {nummer}")));
            aufrufe.Add(Task.Run(() => fall.WennEinClientBewegtAsync(mi, "entwicklung", fall.Login, nummer % 2 == 0 ? inArbeit : zuErledigen)));
        }

        var antworten = await Task.WhenAll(aufrufe);

        Assert.That(antworten.Select(antwort => antwort.Status), Has.None.GreaterThanOrEqualTo(500), "keine 5xx, kein Deadlock 1205");
        Assert.That(antworten.Where((_, index) => index % 3 != 2).Select(antwort => antwort.Status), Is.All.EqualTo(201));
        var gelesen = JsonDocument.Parse((await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).Inhalt).RootElement;
        Assert.That(gelesen.GetProperty("teilaufgaben").GetArrayLength(), Is.Zero, "alle zwanzig ausgegliedert");
        var nummern = antworten.Where((_, index) => index % 3 != 2).Select(antwort => JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("nummer").GetProperty("nummer").GetInt64()).Order().ToArray();
        Assert.That(nummern, Is.EqualTo(Enumerable.Range(3, 40).Select(zahl => (long)zahl)), "eindeutig und ohne Lücke (entwicklung#1 und #2 stehen schon)");
    }

    [Test]
    public async Task H6_Wenn_ausgegliedert_und_abgewiesen_wird_dann_nennt_das_Protokoll_nur_Kennungen_und_nie_Text_oder_Titel()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B " + Marke));
        await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung.ToString(), b, "{\"board\":\"entwicklung\\r\\nFAKE teilaufgabe.ausgegliedert\",\"version\":1}");

        var neu = AufgabeLesen.DannIstAusgegliedert(await fall.WennTeilaufgabeAusgegliedertWirdAsync(mi, fall.Rechnung, b, "entwicklung", 1), "B " + Marke, "entwicklung", "Zu erledigen");

        var zeilen = await fall.TeilaufgabenzeilenImProtokollAsync(liste => liste.Any(zeile => zeile.Ereignis == "teilaufgabe.ausgegliedert") && liste.Any(zeile => zeile.Ereignis == "teilaufgabe.abgewiesen"));
        var ausgegliedert = zeilen.Single(zeile => zeile.Ereignis == "teilaufgabe.ausgegliedert");
        Assert.That((ausgegliedert.Text("aufgabeid"), ausgegliedert.Text("teilaufgabeid"), ausgegliedert.Text("neueaufgabeid")),
            Is.EqualTo((fall.Rechnung.ToString(), b, neu.GetProperty("id").GetString())));
        Assert.That(zeilen.Where(zeile => zeile.Ereignis == "teilaufgabe.abgewiesen").Select(zeile => zeile.Text("grund")), Is.All.AnyOf("board.nicht-gefunden", "teilaufgabe.nicht-gefunden"));
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains(Marke, StringComparison.Ordinal) || zeile.Contains("FAKE", StringComparison.Ordinal)), Is.Empty,
            "weder Text, Titel noch gesendeter Slug im Protokoll (auch nicht als zweite Zeile)");
    }

    [Test]
    public async Task A6_A7_A8_A9_Wenn_Methode_Pfad_Ueberschreibung_oder_Koepfe_abweichen_dann_gliedert_nie_eine_andere_Teilaufgabe_aus_und_nichts_wird_ohne_Ausgliedern_entfernt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var rechnung = fall.Rechnung.ToString();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var c = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"));
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var vorher = await fall.BestandAsync();
        var json = new[] { "Content-Type: application/json" };
        const string Koerper = "{\"board\":\"entwicklung\",\"version\":1}";
        var weg = TeilaufgabeApi.AusgliedernWeg(rechnung, b);

        // A6: andere Methoden und Pfade ändern nichts, nie ein Ausgliedern und nie ein Entfernen
        var methoden = new List<Rohantwort>();
        foreach (var methode in new[] { "GET", "HEAD", "PUT", "PATCH", "DELETE", "OPTIONS" })
        {
            methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync(methode, mi, weg, json, Koerper));
        }

        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, $"/api/aufgaben/{rechnung}/teilaufgaben/ausgliedern", json, Koerper));
        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, $"/api/aufgaben/{rechnung}/teilaufgaben/entfernen/ausgliedern", json, Koerper));
        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, $"/api/aufgaben/{rechnung}/teilaufgaben/wiederherstellen/ausgliedern", json, Koerper));
        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, weg + "/x", json, Koerper));
        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.AnyOf(400, 404, 405), "weder 201 noch 200: keine Methode und kein Pfad gliedert aus");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));

        // A7: Methodenüberschreibung wird nicht ausgewertet: kein Entfernen ohne Spur
        var ueberschreibungen = new List<Rohantwort>();
        foreach (var kopf in new[] { "X-HTTP-Method-Override: DELETE", "X-HTTP-Method: DELETE", "X-Method-Override: PATCH" })
        {
            ueberschreibungen.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung, b), ["Content-Type: application/json", kopf], "{}"));
            ueberschreibungen.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, $"/api/aufgaben/{rechnung}", ["Content-Type: application/json", kopf], "{}"));
        }

        ueberschreibungen.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung, b) + "?_method=DELETE", json, "{}"));
        Assert.That(ueberschreibungen.Select(antwort => antwort.Status), Is.All.AnyOf(400, 404, 405));
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "Teilaufgaben, Historie und Stände unverändert");

        // A8: jede Pfadform trifft entweder nichts oder genau die Teilaufgabe des aufgelösten Pfads; nach 201 fehlt genau diese, nie eine andere
        (string Name, string Pfad)[] formen =
        [
            ("Schrägstrich am Ende", weg + "/"), ("doppelter Schrägstrich", $"/api/aufgaben/{rechnung}//teilaufgaben/{b}/ausgliedern"), ("Großschreibung", weg.Replace("ausgliedern", "AUSGLIEDERN")),
            ("kodiertes a", weg.Replace("ausgliedern", "%61usgliedern")), ("kodierter Schrägstrich am Ende", weg + "%2F"), ("Dateiendung", weg + ".json"),
            ("kodierter Schrägstrich an der Kennung", $"/api/aufgaben/{rechnung}/teilaufgaben/{b}%2F/ausgliedern"),
            ("Punktsegmente auf B", $"/api/aufgaben/{rechnung}/teilaufgaben/{c}/../{b}/ausgliedern"), ("kodierte Punktsegmente auf B", $"/api/aufgaben/{rechnung}/teilaufgaben/{c}/%2e%2e/{b}/ausgliedern"),
            ("Punktsegmente über den Weg", $"/api/aufgaben/{rechnung}/teilaufgaben/%2e%2e/ausgliedern"), ("doppelt kodierte Punktsegmente", $"/api/aufgaben/{rechnung}/teilaufgaben/{c}/%252e%252e/{b}/ausgliedern")
        ];
        foreach (var (name, pfad) in formen)
        {
            var vorFall = (await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[1]).ToArray();
            var antwort = await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, pfad, json, Koerper);
            var nachFall = (await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Where(zeile => zeile.Length > 0).Select(zeile => zeile.Split('|')[1]).ToArray();
            var hatPunktsegment = System.Text.RegularExpressions.Regex.IsMatch(pfad, @"/(\.|%2[eE]){1,2}(/|$)");
            if (hatPunktsegment)
            {
                Assert.That((antwort.Status, AufgabeLesen.Text(antwort)), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), $"{name}: ein Punktsegment erreicht nie den Weg (R00118)");
                Assert.That(nachFall, Is.EqualTo(vorFall), $"{name}: nichts verändert");
                continue;
            }

            if (antwort.Status == 201)
            {
                Assert.That(vorFall.Except(nachFall), Is.EqualTo(new[] { b }), $"{name}: ausgegliedert wird genau die Teilaufgabe des aufgelösten Pfads");
                break;
            }

            Assert.That(antwort.Status, Is.AnyOf(400, 404, 405), name);
            Assert.That(nachFall, Is.EqualTo(vorFall), $"{name}: nichts verändert");
        }

        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|" + c + "|"), "C bleibt in jedem Fall");

        // A9: gefälschte Host- und Weiterleitungsköpfe ändern an Herkunftsprüfung und Recht nichts
        foreach (var kopf in new[] { "X-Forwarded-Host: boese.example", "X-Forwarded-Proto: http", "X-Forwarded-For: 10.9.8.7" })
        {
            var fremd = await fall.WennRohTeilaufgabeAusgegliedertWirdAsync(mi, rechnung, c, Koerper, herkunft: "https://boese.example", zusatzkoepfe: [new(kopf.Split(": ")[0], kopf.Split(": ")[1])]);
            Assert.That(fremd.Status, Is.EqualTo(403), kopf);
        }
    }

    private static string Kennung(Apiantwort antwort) =>
        AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(antwort, 201, JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("text").GetString()!, false, 1));
}

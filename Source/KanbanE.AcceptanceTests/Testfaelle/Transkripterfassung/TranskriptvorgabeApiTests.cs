using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Transkripterfassung;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Transkripterfassung.Transkriptvorgabe;

namespace KanbanE.AcceptanceTests.Testfaelle.Transkripterfassung;

// B0961, B0962, B0964 (R00098 K1–K5): die Vorgabe „Transkripte erfassen“ und der geltende Wert je Board über das echte Programm.
[TestFixture, Category("Akzeptanz")]
public sealed class TranskriptvorgabeApiTests
{
    private const string Marke = "MarkeTranskript98";

    [Test]
    public async Task K1_Wenn_die_Vorgabe_einer_frischen_Instanz_gelesen_wird_dann_lautet_sie_an_ohne_Setzer_und_Zeitpunkt_fuer_sa_mi_und_einen_Key_gleich()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        var keyVonSa = await welt.GegebenEinKeyVonAsync(welt.Sa);

        var fuerSa = await welt.Api.LiesAsync(welt.Sa);
        var fuerMi = await welt.Api.LiesAsync(welt.Mi);
        var fuerKey = await welt.Api.LiesAsync(null, keyVonSa);
        var ohneAnmeldung = await welt.Api.LiesAsync(null);

        Assert.That(fuerSa.Status, Is.EqualTo(200), fuerSa.Inhalt);
        Assert.That(TranskriptvorgabeApi.LiesStand(fuerSa), Is.EqualTo(new Vorgabestand(true, null, null)));
        Assert.That((fuerMi.Status, fuerMi.Inhalt), Is.EqualTo((200, fuerSa.Inhalt)), "mi liest dasselbe");
        Assert.That((fuerKey.Status, fuerKey.Inhalt), Is.EqualTo((200, fuerSa.Inhalt)), "ein Key liest dasselbe");
        Assert.That(fuerSa.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store").IgnoreCase);
        Assert.That(ohneAnmeldung.Status, Is.EqualTo(401), "ohne Anmeldung gibt es nichts zu lesen");
        Assert.That(BenutzerAnlegen.FehlercodeAus(ohneAnmeldung), Is.EqualTo("anmeldung.erforderlich"));
    }

    [Test]
    public async Task K2_Wenn_der_Superadmin_die_Vorgabe_auf_aus_stellt_dann_gilt_fuer_Entwicklung_aus_aus_der_Vorgabe_und_Personal_bleibt_an_aus_dem_Board()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await welt.GegebenDasBoardHatDenEigenenWertAsync(Personal, true);
        await welt.DannGiltFuerDasBoardAsync(Entwicklung, true, "vorgabe");
        await welt.DannGiltFuerDasBoardAsync(Personal, true, "board");

        await welt.WennDerSuperadminDieVorgabeSetztAsync(false);

        await welt.DannGiltFuerDasBoardAsync(Entwicklung, false, "vorgabe");
        await welt.DannGiltFuerDasBoardAsync(Personal, true, "board");

        await welt.WennDerSuperadminDieVorgabeSetztAsync(true);

        await welt.DannGiltFuerDasBoardAsync(Entwicklung, true, "vorgabe");
        await welt.DannGiltFuerDasBoardAsync(Personal, true, "board");
    }

    [Test]
    public async Task K2_Wenn_ein_Board_den_eigenen_Wert_aus_hat_dann_gilt_er_bei_jeder_Vorgabe_mit_der_Quelle_Board()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await welt.GegebenDasBoardHatDenEigenenWertAsync(Personal, false);

        await welt.DannGiltFuerDasBoardAsync(Personal, false, "board");
        await welt.WennDerSuperadminDieVorgabeSetztAsync(false);
        await welt.DannGiltFuerDasBoardAsync(Personal, false, "board");
        await welt.WennDerSuperadminDieVorgabeSetztAsync(true);
        await welt.DannGiltFuerDasBoardAsync(Personal, false, "board");
    }

    [Test]
    public async Task K3_Wenn_die_Vorgabe_zweimal_auf_aus_gestellt_wird_dann_bleiben_Setzer_und_Zeitpunkt_des_ersten_Setzens_auch_nach_Neustart_und_es_gibt_eine_Protokollzeile()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        var benutzerId = await welt.SuperadminIdAsync();

        var erstes = await welt.WennDerSuperadminDieVorgabeSetztAsync(false);
        var nachDemErsten = await welt.VorgabezeileAsync();
        await Task.Delay(1100);
        var zweites = await welt.WennDerSuperadminDieVorgabeSetztAsync(false);

        Assert.That(erstes.Erfassen, Is.False);
        Assert.That(erstes.GesetztVon, Is.EqualTo("sa"));
        Assert.That(DateTimeOffset.Parse(erstes.GesetztAm!), Is.EqualTo(DateTimeOffset.UtcNow).Within(TimeSpan.FromMinutes(1)));
        Assert.That(zweites, Is.EqualTo(erstes), "ein gleicher Wert ändert weder Setzer noch Zeitpunkt");
        Assert.That(await welt.VorgabezeileAsync(), Is.EqualTo(nachDemErsten));
        var gefunden = await welt.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "transkripte.vorgabe-gesetzt", 10);
        Assert.That(gefunden, Is.True, "Positivkontrolle: die Protokollsuche findet die Zeile des Setzens");
        var gesetzt = welt.Zeilen("transkripte.vorgabe-gesetzt");
        Assert.That(gesetzt, Has.Count.EqualTo(1));
        Assert.That((gesetzt[0].Text("von"), gesetzt[0].Text("nach"), gesetzt[0].Zahl("benutzerid")), Is.EqualTo(("an", "aus", benutzerId)));

        await welt.StarteDasProgrammNeuAsync();

        Assert.That(await welt.DieVorgabeLautetAsync(), Is.EqualTo(erstes), "auch nach Neustart");
        Assert.That(await welt.DieVorgabeLautetAsync(welt.Mi), Is.EqualTo(erstes));
    }

    [Test]
    public async Task K4_Wenn_mi_die_Boards_abfragt_dann_bekommt_mi_fuer_Entwicklung_Wert_und_Quelle_und_fuer_Personal_und_ein_unbekanntes_Board_dieselbe_Abweisung()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await welt.GegebenDasBoardHatDenEigenenWertAsync(Personal, true);
        var keyVonMi = await welt.GegebenEinKeyVonAsync(welt.Mi);

        await welt.DannGiltFuerDasBoardAsync(Entwicklung, true, "vorgabe", cookie: welt.Mi);
        await welt.DannGiltFuerDasBoardAsync(Entwicklung, true, "vorgabe", autorisierung: keyVonMi);
        var personal = await welt.Api.LiesBoardAsync(Personal, welt.Mi);
        var unbekannt = await welt.Api.LiesBoardAsync(Unbekannt, welt.Mi);
        var personalPerKey = await welt.Api.LiesBoardAsync(Personal, null, keyVonMi);
        var unbekanntPerKey = await welt.Api.LiesBoardAsync(Unbekannt, null, keyVonMi);

        Assert.That((personal.Status, BenutzerAnlegen.FehlercodeAus(personal)), Is.EqualTo((404, "board.nicht-gefunden")));
        Assert.That((unbekannt.Status, unbekannt.Inhalt), Is.EqualTo((404, personal.Inhalt)), "gleicher Körper, ohne zu verraten, dass „Personal“ existiert");
        Assert.That((personalPerKey.Status, personalPerKey.Inhalt), Is.EqualTo((404, personal.Inhalt)));
        Assert.That((unbekanntPerKey.Status, unbekanntPerKey.Inhalt), Is.EqualTo((404, personal.Inhalt)));
        await welt.DannGiltFuerDasBoardAsync(Personal, true, "board", cookie: welt.Sa);
        var ohneAnmeldung = await welt.Api.LiesBoardAsync(Entwicklung, null);
        Assert.That(ohneAnmeldung.Status, Is.EqualTo(401));
    }

    [Test]
    public async Task K5_Wenn_mi_ein_Key_von_sa_keine_Sitzung_oder_fremde_Herkunft_die_Vorgabe_setzen_will_dann_wird_jede_Anfrage_abgewiesen_und_die_Vorgabe_bleibt_an()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        var keyVonSa = await welt.GegebenEinKeyVonAsync(welt.Sa);
        var vorher = await welt.VorgabezeileAsync();

        var vonMi = await welt.Api.SetzeAsync(welt.Mi, false);
        var vomKey = await welt.Api.SetzeAsync(null, false, autorisierung: keyVonSa);
        var vomKeyMitSitzung = await welt.Api.SetzeAsync(welt.Sa, false, autorisierung: keyVonSa);
        var ohneSitzung = await welt.Api.SetzeAsync(null, false);
        var fremd = await welt.Api.SetzeAsync(welt.Sa, false, herkunft: "https://fremd.example", abrufStelle: "cross-site");

        Assert.That((vonMi.Status, BenutzerAnlegen.FehlercodeAus(vonMi)), Is.EqualTo((403, "recht.fehlt")));
        Assert.That((vomKey.Status, BenutzerAnlegen.FehlercodeAus(vomKey)), Is.EqualTo((403, "anmeldung.sitzung-erforderlich")));
        Assert.That(vomKeyMitSitzung.Status, Is.EqualTo(403).Or.EqualTo(401), "ein Key neben der Sitzung öffnet nichts: " + vomKeyMitSitzung.Inhalt);
        Assert.That((ohneSitzung.Status, BenutzerAnlegen.FehlercodeAus(ohneSitzung)), Is.EqualTo((401, "anmeldung.erforderlich")));
        Assert.That((fremd.Status, BenutzerAnlegen.FehlercodeAus(fremd)), Is.EqualTo((403, "herkunft.unzulaessig")));
        Assert.That(await welt.VorgabezeileAsync(), Is.EqualTo(vorher), "die Vorgabe bleibt an ohne Setzer");
        Assert.That(await welt.DieVorgabeLautetAsync(), Is.EqualTo(new Vorgabestand(true, null, null)));
        await AssertZeilenAsync(welt, "recht-fehlt", 1);
        await AssertZeilenAsync(welt, "herkunft-unzulaessig", 1);
        await AssertZeilenAsync(welt, "anmeldung-sitzung-erforderlich", 2);

        var positiv = await welt.Api.SetzeAsync(welt.Sa, false);
        Assert.That(positiv.Status, Is.EqualTo(200), "Positivkontrolle: der Superadmin mit Sitzung setzt");
        Assert.That((await welt.DieVorgabeLautetAsync()).Erfassen, Is.False);
    }

    [TestCase("""{"erfassen":"false"}""", "Text statt Wahrheitswert")]
    [TestCase("""{"erfassen":"true"}""", "Text true")]
    [TestCase("""{"erfassen":0}""", "Zahl 0")]
    [TestCase("""{"erfassen":1}""", "Zahl 1")]
    [TestCase("""{"erfassen":null}""", "null")]
    [TestCase("""{}""", "ohne Wert")]
    [TestCase("""{"erfassen":[false]}""", "Liste als Wert")]
    [TestCase("""[false]""", "Liste statt Objekt")]
    [TestCase("""false""", "nackter Wahrheitswert")]
    [TestCase("""{"erfassen":false,"erfassen":true}""", "doppeltes Feld")]
    [TestCase("""{"erfassen":false,"mehr":1}""", "weiteres Feld")]
    [TestCase("""{"Erfassen":false}""", "andere Schreibweise des Felds")]
    [TestCase("""{"erfassen":false""", "abgeschnittenes JSON")]
    [TestCase("", "leerer Körper")]
    public async Task K5_Wenn_der_Superadmin_einen_mehrdeutigen_Wert_schickt_dann_ist_es_400_und_die_Vorgabe_bleibt_an(string inhalt, string fall)
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        var vorher = await welt.VorgabezeileAsync();

        var antwort = await welt.Api.SendeAsync(welt.Sa, inhalt);

        Assert.That((antwort.Status, BenutzerAnlegen.FehlercodeAus(antwort)), Is.EqualTo((400, "anfrage.ungueltig")), fall + ": " + antwort.Inhalt);
        Assert.That(await welt.VorgabezeileAsync(), Is.EqualTo(vorher), fall);
        Assert.That((await welt.Api.SetzeAsync(welt.Sa, false)).Status, Is.EqualTo(200), "Positivkontrolle: derselbe Weg nimmt ein echtes false an");
    }

    [Test]
    public async Task K5_Wenn_der_Koerper_ueber_16_KiB_liegt_dann_ist_es_413_und_genau_16_KiB_werden_gelesen_und_ein_Fremdtext_steht_nie_im_Protokoll()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        const string wert = """{"erfassen":false}""";
        var vorher = await welt.VorgabezeileAsync();

        var zuGross = await welt.Api.SendeAsync(welt.Sa, wert + new string(' ', 16 * 1024 + 1 - wert.Length));
        Assert.That((zuGross.Status, BenutzerAnlegen.FehlercodeAus(zuGross)), Is.EqualTo((413, "anfrage.zu-gross")));
        Assert.That(await welt.VorgabezeileAsync(), Is.EqualTo(vorher), "nichts geschrieben");
        var keinJson = await welt.Api.SendeAsync(welt.Sa, wert, typ: "text/plain");
        Assert.That((keinJson.Status, BenutzerAnlegen.FehlercodeAus(keinJson)), Is.EqualTo((415, "anfrage.kein-json")));
        var mitMarke = await welt.Api.SendeAsync(welt.Sa, $$"""{"erfassen":"{{Marke}}"}""");
        Assert.That(mitMarke.Status, Is.EqualTo(400));
        Assert.That(mitMarke.Inhalt, Does.Not.Contain(Marke), "die Antwort wiederholt keinen Text der Anfrage");

        var genau = await welt.Api.SendeAsync(welt.Sa, wert + new string(' ', 16 * 1024 - wert.Length));
        Assert.That(genau.Status, Is.EqualTo(200), "Positivkontrolle: genau 16 KiB werden gelesen: " + genau.Inhalt);
        Assert.That((await welt.DieVorgabeLautetAsync()).Erfassen, Is.False);
        var gefunden = await welt.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "transkripte.vorgabe-abgewiesen" && zeile.Text("grund") == "anfrage-ungueltig", 10);
        Assert.That(gefunden, Is.True, "Positivkontrolle: die Protokollsuche findet die Abweisung wegen des Werts");
        Assert.That(welt.Instanz.Konsolenausgabe(), Has.None.Contains(Marke), "kein Anfragetext im Protokoll");
        Assert.That(welt.Zeilen("transkripte.vorgabe-abgewiesen").Select(zeile => zeile.Roh), Has.All.Not.Contain(Marke));
    }

    [Test]
    public async Task Wenn_die_Instanz_ihre_Wege_beim_Start_nennt_dann_ist_das_Setzen_ein_Sitzungsweg_ohne_Key_und_das_Lesen_auch_mit_Key_moeglich()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();

        var gefunden = await welt.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "api.endpunkt" && zeile.Text("pfad") == "/api/transkripte/vorgabe", 10);

        Assert.That(gefunden, Is.True, "Positivkontrolle: das Startprotokoll nennt den Weg");
        var grenzen = welt.Zeilen("api.endpunkt")
            .Where(zeile => zeile.Text("pfad")!.StartsWith("/api/transkripte", StringComparison.Ordinal) || zeile.Text("pfad")!.EndsWith("/transkripte", StringComparison.Ordinal))
            .ToDictionary(zeile => $"{zeile.Text("methode")} {zeile.Text("pfad")}", zeile => zeile.Text("zugangsgrenze"));
        Assert.That(grenzen, Is.EqualTo(new Dictionary<string, string?>
        {
            ["GET /api/transkripte/vorgabe"] = "auch-key",
            ["PUT /api/transkripte/vorgabe"] = "sitzung",
            ["GET /api/boards/{slug}/transkripte"] = "auch-key",
            ["PUT /api/boards/{slug}/transkripte"] = "sitzung",
            ["DELETE /api/boards/{slug}/transkripte"] = "sitzung"
        }));
    }

    private static async Task AssertZeilenAsync(Transkriptvorgabe welt, string grund, int anzahl)
    {
        var gefunden = await welt.ProtokollEnthaeltBinnenSekundenAsync(
            zeile => zeile.Ereignis == "transkripte.vorgabe-abgewiesen" && zeile.Text("grund") == grund, 10);
        Assert.That(gefunden, Is.True, $"Zeile mit Grund {grund}");
        var zeilen = welt.Zeilen("transkripte.vorgabe-abgewiesen").Where(zeile => zeile.Text("grund") == grund).ToArray();
        Assert.That(zeilen, Has.Length.EqualTo(anzahl), grund);
        Assert.That(zeilen.Select(zeile => zeile.Text("methode")), Has.All.EqualTo("PUT"));
    }
}

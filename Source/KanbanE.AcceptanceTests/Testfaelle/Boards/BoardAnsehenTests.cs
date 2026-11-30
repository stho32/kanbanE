using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardAnsehenTests
{
    private static readonly Guid A = Guid.Parse("aaaaaaaa-1111-4000-8000-000000000001");
    private static readonly Guid B = Guid.Parse("bbbbbbbb-2222-4000-8000-000000000002");
    private static readonly Guid C = Guid.Parse("cccccccc-3333-4000-8000-000000000003");
    private const string NichtGefunden = "{\"fehler\":\"board.nicht-gefunden\"}";

    [Test]
    public async Task Wenn_ein_Client_mit_der_Sitzung_von_mi_Entwicklung_liest_dann_kommen_drei_leere_Spalten_und_nur_Erledigt_ist_Abschluss()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();

        var antwort = await fall.WennGelesenWirdAsync("entwicklung", await fall.MiAsync());

        BoardAnsehen.DannZeigtDasBoardLeereSpalten(antwort, "entwicklung", "Entwicklung");
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("recht").GetString(), Is.EqualTo("administrator"));
        Assert.That(json.RootElement.GetProperty("spalten").EnumerateArray().Select(spalte => spalte.GetProperty("id").ValueKind),
            Is.All.EqualTo(JsonValueKind.Number));
    }

    [Test]
    public async Task Wenn_in_Zu_erledigen_A_30_B_10_C_20_liegen_dann_liefert_die_API_B_C_A_ohne_Position_und_seitenweise_mit_Cursor()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenKartenAsync("entwicklung", "Zu erledigen", (A, 30), (B, 10), (C, 20));
        var mi = await fall.MiAsync();

        var alle = await fall.WennGelesenWirdAsync("entwicklung", mi);
        var zwei = await fall.WennGelesenWirdAsync("entwicklung", mi, "?kartenProSpalte=2");
        var cursor = Spalte(zwei, 0).GetProperty("weiter").GetString();
        var folge = await fall.WennEineSeiteGelesenWirdAsync("entwicklung", "Zu erledigen", mi, $"?nach={cursor}&limit=2");

        Assert.That(alle.Status, Is.EqualTo(200), alle.Inhalt);
        Assert.That(Aufgaben(Spalte(alle, 0)), Is.EqualTo(new[] { B, C, A }));
        Assert.That(Anzahlen(alle), Is.EqualTo(new[] { 3, 0, 0 }));
        Assert.That(Spalte(alle, 0).GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(Aufgaben(Spalte(zwei, 0)), Is.EqualTo(new[] { B, C }));
        Assert.That(Anzahlen(zwei), Is.EqualTo(new[] { 3, 0, 0 }));
        Assert.That(cursor, Is.Not.Empty);
        Assert.That(folge.Status, Is.EqualTo(200), folge.Inhalt);
        using var seite = JsonDocument.Parse(folge.Inhalt);
        Assert.That(seite.RootElement.GetProperty("anzahl").GetInt32(), Is.EqualTo(3));
        Assert.That(Aufgaben(seite.RootElement), Is.EqualTo(new[] { A }));
        Assert.That(seite.RootElement.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
        foreach (var inhalt in new[] { alle.Inhalt, zwei.Inhalt, folge.Inhalt })
        {
            Assert.That(inhalt, Does.Not.Contain("position").IgnoreCase.And.Not.Contain("\"30\"").And.Not.Contain(":30"));
        }
    }

    [TestCase("", 200)]
    [TestCase("?kartenProSpalte=0", 200)]
    [TestCase("?kartenProSpalte=200", 200)]
    [TestCase("?kartenProSpalte=201", 400)]
    [TestCase("?kartenProSpalte=-1", 400)]
    [TestCase("?kartenProSpalte=abc", 400)]
    [TestCase("?kartenProSpalte=1&kartenProSpalte=2", 400)]
    public async Task Wenn_ein_Client_Karten_je_Spalte_anfragt_dann_gelten_0_bis_200(string abfrage, int status)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenKartenAsync("entwicklung", "Zu erledigen", (A, 30), (B, 10));

        var antwort = await fall.WennGelesenWirdAsync("entwicklung", await fall.MiAsync(), abfrage);

        if (status == 400)
        {
            BoardAnsehen.DannWurdeAbgewiesen(antwort, 400);
            return;
        }

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(Anzahlen(antwort), Is.EqualTo(new[] { 2, 0, 0 }), "nur Köpfe mit Zahl auch bei 0");
        var erwarteteKarten = abfrage.EndsWith("=0", StringComparison.Ordinal) ? 0 : 2;
        Assert.That(Aufgaben(Spalte(antwort, 0)), Has.Count.EqualTo(erwarteteKarten));
    }

    [TestCase("?limit=1", 200)]
    [TestCase("?limit=200", 200)]
    [TestCase("", 200)]
    [TestCase("?limit=0", 400)]
    [TestCase("?limit=201", 400)]
    [TestCase("?nach=", 400)]
    [TestCase("?nach=kaputt", 400)]
    [TestCase("?nach=%21%21", 400)]
    public async Task Wenn_ein_Client_eine_Folgeseite_anfragt_dann_gelten_1_bis_200_und_nur_lesbare_Cursor(string abfrage, int status)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();

        var antwort = await fall.WennEineSeiteGelesenWirdAsync("entwicklung", "Erledigt", await fall.MiAsync(), abfrage);

        if (status == 400)
        {
            BoardAnsehen.DannWurdeAbgewiesen(antwort, 400);
            return;
        }

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("anzahl").GetInt32(), Is.Zero);
        Assert.That(json.RootElement.GetProperty("karten").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task Wenn_ein_Cursor_aus_In_Arbeit_fuer_Erledigt_kommt_dann_ist_es_400_und_eine_Spalte_eines_anderen_Boards_404()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung");
        await fall.GegebenKartenAsync("entwicklung", "In Arbeit", (A, 10), (B, 20));
        var mi = await fall.MiAsync();
        var inArbeit = await fall.WennEineSeiteGelesenWirdAsync("entwicklung", "In Arbeit", mi, "?limit=1");
        using var json = JsonDocument.Parse(inArbeit.Inhalt);
        var cursor = json.RootElement.GetProperty("weiter").GetString();
        var fremdeSpalte = await fall.SpalteAsync("planung", "Erledigt");

        var fremderCursor = await fall.WennEineSeiteGelesenWirdAsync("entwicklung", "Erledigt", mi, $"?nach={cursor}");
        var eigenerCursor = await fall.WennEineSeiteGelesenWirdAsync("entwicklung", "In Arbeit", mi, $"?nach={cursor}");
        var spalteVonPlanung = await fall.WennDieSpalteGelesenWirdAsync("entwicklung", fremdeSpalte, mi);

        BoardAnsehen.DannWurdeAbgewiesen(fremderCursor, 400);
        Assert.That(eigenerCursor.Status, Is.EqualTo(200), "Positivkontrolle: derselbe Cursor in seiner Spalte");
        Assert.That(spalteVonPlanung.Status, Is.EqualTo(404));
        Assert.That(spalteVonPlanung.Inhalt, Is.EqualTo(NichtGefunden));
    }

    [TestCase("?sortierung=zuletzt&proSeite=1", 200)]
    [TestCase("?sortierung=zuletzt&proSeite=100", 200)]
    [TestCase("?sortierung=zuletzt", 200)]
    [TestCase("?sortierung=zuletzt&proSeite=0", 400)]
    [TestCase("?sortierung=zuletzt&proSeite=101", 400)]
    [TestCase("?sortierung=zuletzt&seite=0", 400)]
    [TestCase("?sortierung=name", 400)]
    public async Task Wenn_ein_Client_die_Board_Liste_anfragt_dann_gelten_1_bis_100_je_Seite(string abfrage, int status)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();

        var antwort = await fall.WennDieAuswahlGelesenWirdAsync(await fall.MiAsync(), abfrage);

        if (status == 400)
        {
            BoardAnsehen.DannWurdeAbgewiesen(antwort, 400);
            return;
        }

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("boards").GetArrayLength(), Is.Zero);
        Assert.That(json.RootElement.GetProperty("weiter").GetBoolean(), Is.False);
    }

    [Test]
    public async Task Wenn_jb_ohne_Recht_liest_oder_merkt_dann_ist_jede_Antwort_dieselbe_404_und_es_entsteht_keine_Nutzung()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        var jb = await fall.JbAsync();
        var spalte = await fall.SpalteAsync("entwicklung", "Erledigt");

        Apiantwort[] antworten =
        [
            await fall.WennGelesenWirdAsync("entwicklung", jb),
            await fall.WennGelesenWirdAsync("gibtsnicht", jb),
            await fall.WennGelesenWirdAsync("Ung%C3%BCltig!", jb),
            await fall.WennDieSpalteGelesenWirdAsync("entwicklung", spalte, jb),
            await fall.WennDieSpalteGelesenWirdAsync("gibtsnicht", spalte, jb),
            await fall.WennGemerktWirdAsync("entwicklung", jb),
            await fall.WennGemerktWirdAsync("gibtsnicht", jb)
        ];

        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(404));
        Assert.That(antworten.Select(antwort => antwort.Inhalt), Is.All.EqualTo(NichtGefunden));
        Assert.That(await fall.NutzungenAsync(BoardAnsehen.Jb), Is.Zero);
        var superadmin = await fall.WennGelesenWirdAsync("entwicklung", fall.Superadmin);
        Assert.That(superadmin.Status, Is.EqualTo(200), "Positivkontrolle: der Superadmin liest dasselbe Board");
        var mi = await fall.WennGelesenWirdAsync("entwicklung", await fall.MiAsync());
        Assert.That(mi.Status, Is.EqualTo(200), "Positivkontrolle: mi mit Recht");
    }

    [Test]
    public async Task Wenn_ohne_Sitzung_gelesen_oder_gemerkt_wird_dann_ist_es_401_vor_404()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        var spalte = await fall.SpalteAsync("entwicklung", "Erledigt");

        Apiantwort[] antworten =
        [
            await fall.WennGelesenWirdAsync("entwicklung", null),
            await fall.WennGelesenWirdAsync("gibtsnicht", null),
            await fall.WennDieSpalteGelesenWirdAsync("entwicklung", spalte, null),
            await fall.WennDieAuswahlGelesenWirdAsync(null, "?sortierung=zuletzt&proSeite=1"),
            await fall.WennGemerktWirdAsync("entwicklung", null)
        ];

        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(401));
        Assert.That(antworten.Select(antwort => antwort.Inhalt), Is.All.EqualTo("{\"fehler\":\"anmeldung.erforderlich\"}"));
        Assert.That(await fall.NutzungenAsync("mi"), Is.Zero);
    }

    [Test]
    public async Task Wenn_mi_Entwicklung_mit_einem_Koerper_als_benutzt_meldet_dann_ist_es_413_und_ohne_Koerper_204()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        var mi = await fall.MiAsync();

        var einByte = await fall.WennGemerktWirdAsync("entwicklung", mi, "x");

        BoardAnsehen.DannWurdeAbgewiesen(einByte, 413, "anfrage.zu-gross");
        Assert.That(await fall.NutzungenAsync("mi"), Is.Zero);
        var ohne = await fall.WennGemerktWirdAsync("entwicklung", mi);
        Assert.That(ohne.Status, Is.EqualTo(204), ohne.Inhalt);
        Assert.That(ohne.Inhalt, Is.Empty);
        Assert.That(await fall.NutzungenAsync("mi"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_mi_einen_chunked_Koerper_von_1_MiB_sendet_dann_wird_er_abgewiesen_ohne_gepuffert_zu_werden()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        var mi = await fall.MiAsync();
        var mebibyte = new string('x', 1024 * 1024);
        var zweiunddreissigMebibyte = new string('x', 32 * 1024 * 1024);

        var einMebibyte = await fall.WennGemerktWirdAsync("entwicklung", mi, mebibyte, gestueckelt: true);
        var speicherVorher = fall.AnonymerProzessspeicherInByte();
        var gross = await fall.WennGemerktWirdAsync("entwicklung", mi, zweiunddreissigMebibyte, gestueckelt: true);
        var zuwachs = fall.AnonymerProzessspeicherInByte() - speicherVorher;

        Assert.That(new[] { einMebibyte.Status, gross.Status }, Is.All.AnyOf(413, 0), "abgewiesen oder Verbindung beendet, nie 204");
        Prozessspeicher.PruefeGegenVollpufferung(zuwachs);
        Assert.That(await fall.WirdDerMerkrumpfVorDemEndeAbgewiesenAsync("entwicklung", mi), Is.True,
            "Der Server muss abweisen, bevor der Client das angekündigte MiB vollständig sendet.");
        Assert.That(await fall.NutzungenAsync("mi"), Is.Zero);
        Assert.That((await fall.WennGemerktWirdAsync("entwicklung", mi)).Status, Is.EqualTo(204), "Positivkontrolle: ohne Körper");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_zuletzt_auf_Entwicklung_war_und_sich_neu_anmeldet_dann_oeffnet_sich_Entwicklung(bool imBrowser)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiWarZuletztAufAsync("entwicklung", imBrowser);

        var adresse = await fall.DannOeffnetSichNachNeuerAnmeldungAsync(imBrowser, "entwicklung", "Entwicklung");

        Assert.That(adresse, Does.EndWith("/#/board/entwicklung"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_Entwicklung_und_Planung_angelegt_und_zuletzt_Entwicklung_geoeffnet_hat_dann_oeffnet_sich_Entwicklung(bool imBrowser)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung");
        await fall.GegebenMiWarZuletztAufAsync("planung", imBrowser);
        await fall.GegebenMiWarZuletztAufAsync("entwicklung", imBrowser);

        var adresse = await fall.DannOeffnetSichNachNeuerAnmeldungAsync(imBrowser, "entwicklung", "Entwicklung");

        Assert.That(adresse, Does.EndWith("/#/board/entwicklung"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_vor_dem_Upgrade_Entwicklung_und_spaeter_Privat_angelegt_hat_dann_oeffnet_sich_nach_dem_Upgrade_ohne_Oeffnen_Privat_und_mi_liest_beide(bool imBrowser)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatVorDemUpgradeEntwicklungUndSpaeterPrivatAngelegtAsync();

        await fall.DannOeffnetSichBeiDerErstenAnmeldungNachDemUpgradePrivatUndMiLiestBeideAsync(imBrowser);
    }

    [Test]
    public async Task Wenn_gelesen_wird_dann_protokolliert_die_Antwort_Board_Seitenform_und_Zeilenzahl_aber_keinen_Titel()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.GegebenMiHatAngelegtAsync("Geheimprojekt Zebra");
        await fall.GegebenKartenAsync("geheimprojekt-zebra", "Erledigt", (A, 10), (B, 20), (C, 30));
        var mi = await fall.MiAsync();

        await fall.WennGelesenWirdAsync("geheimprojekt-zebra", mi, "?kartenProSpalte=2");
        await fall.WennEineSeiteGelesenWirdAsync("geheimprojekt-zebra", "Erledigt", mi, "?limit=1");
        await fall.WennDieAuswahlGelesenWirdAsync(mi, "?sortierung=zuletzt&proSeite=5");

        Assert.That(await fall.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "board.gelesen"), Is.True, string.Join(" | ", fall.Konsolenausgabe()));
        Assert.That(await fall.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "boards.gelesen"), Is.True, string.Join(" | ", fall.Konsolenausgabe()));
        Assert.That(await fall.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "karten.gelesen"), Is.True, string.Join(" | ", fall.Konsolenausgabe()));
        var zeilen = fall.Konsolenprotokoll();
        Assert.That(zeilen, Has.Some.Matches<Protokollzeile>(zeile => zeile.Ereignis == "board.gelesen" && zeile.Zahl("kartenprospalte") == 2 && zeile.Zahl("zeilen") == 5));
        Assert.That(zeilen, Has.Some.Matches<Protokollzeile>(zeile => zeile.Ereignis == "karten.gelesen" && zeile.Zahl("limit") == 1));
        Assert.That(zeilen, Has.Some.Matches<Protokollzeile>(zeile => zeile.Ereignis == "boards.gelesen" && zeile.Zahl("proseite") == 5));
        Assert.That(fall.Konsolenausgabe(), Has.None.Contains("Zebra"));
    }

    [Test]
    public async Task Wenn_mi_und_jb_lesen_dann_nennt_jede_erfolgreiche_Lesezeile_die_numerische_Kennung_des_Lesers()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.GegebenMiHatAngelegtAsync("Entwicklung");
        await fall.GegebenKartenAsync("entwicklung", "Erledigt", (A, 10));
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var miId = await fall.BenutzerIdAsync("mi");
        var jbId = await fall.BenutzerIdAsync("jb");

        await fall.WennGelesenWirdAsync("entwicklung", mi);
        await fall.WennEineSeiteGelesenWirdAsync("entwicklung", "Erledigt", mi);
        await fall.WennDieAuswahlGelesenWirdAsync(mi, "?sortierung=zuletzt");
        await fall.WennDieAuswahlGelesenWirdAsync(jb, "?sortierung=zuletzt");

        Assert.That(await fall.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "boards.gelesen" && zeile.Zahl("benutzerid") == jbId), Is.True,
            string.Join(" | ", fall.Konsolenausgabe()));
        var gelesen = fall.Konsolenprotokoll().Where(zeile => zeile.Ereignis is "board.gelesen" or "karten.gelesen" or "boards.gelesen").ToList();
        Assert.That(miId, Is.Not.EqualTo(jbId));
        Assert.That(gelesen.Select(zeile => (zeile.Ereignis, Leser: zeile.Zahl("benutzerid"))), Is.EquivalentTo(new (string, int?)[]
        {
            ("board.gelesen", miId), ("karten.gelesen", miId), ("boards.gelesen", miId), ("boards.gelesen", jbId)
        }));
    }

    [Test]
    public async Task Wenn_eine_Leseantwort_eine_Sekunde_oder_laenger_dauert_dann_steht_anfrage_langsam_auch_ohne_Debug_ohne_Titel_und_Rohpfad_und_eine_schnelle_nicht()
    {
        const string titel = "Reviewmarke50";
        const string slug = "reviewmarke50";
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await fall.GegebenMiHatAngelegtAsync(titel);
        var mi = await fall.MiAsync();
        await fall.WennGelesenWirdAsync(slug, mi);
        await fall.WennGelesenWirdAsync(slug, mi);
        Assert.That(await fall.ProtokollEnthaeltAsync(_ => fall.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "board.gelesen") == 2), Is.True,
            "Positivkontrolle: beide schnellen Antworten stehen im Protokoll");
        var langsamVorher = fall.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.langsam");
        Assert.That(langsamVorher, Is.LessThanOrEqualTo(1), "höchstens die erste, kalte Antwort darf auffallen, die zweite nicht");

        Task<Apiantwort> langsam;
        await using (await fall.HalteDieBoardtabelleGesperrtAsync())
        {
            langsam = fall.WennGelesenWirdAsync(slug, mi);
            await Task.Delay(1500);
        }

        var antwort = await langsam;
        Assert.That(antwort.Status, Is.EqualTo(200));
        var eigeneZeileInKonsole = await fall.ProtokollEnthaeltAsync(_ => EigeneLangsamzeilen(fall.Konsolenprotokoll(), langsamVorher).Count == 1);
        Assert.That(eigeneZeileInKonsole, Is.True, string.Join(" | ", fall.Konsolenausgabe()));
        var eigeneZeileInDatei = await fall.ProtokollDateiEnthaeltAsync(zeilen => EigeneLangsamzeilen(zeilen, langsamVorher).Count == 1);
        Assert.That(eigeneZeileInDatei, Is.True, string.Join(" | ", fall.Dateiprotokoll().Select(zeile => zeile.Roh)));
        var alleInKonsole = fall.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.langsam").ToList();
        Assert.That(alleInKonsole, Has.Count.EqualTo(langsamVorher + 1));
        var inKonsole = EigeneLangsamzeilen(fall.Konsolenprotokoll(), langsamVorher).Single();
        var inDatei = EigeneLangsamzeilen(fall.Dateiprotokoll(), langsamVorher).Single();
        Assert.Multiple(() =>
        {
            Assert.That(inKonsole.Stufe, Is.EqualTo("Warning"));
            Assert.That(inKonsole.Zahl("status"), Is.EqualTo(200));
            Assert.That(inKonsole.Text("methode"), Is.EqualTo("GET"));
            Assert.That(inKonsole.Text("route"), Is.EqualTo("/api/boards/{slug}"), "die Vorlage der Route, nie der Pfad");
            Assert.That(inKonsole.Hat("pfad"), Is.False);
            Assert.That(inKonsole.Zahl("pfad_laenge"), Is.EqualTo(("/api/boards/" + slug).Length));
            Assert.That(inKonsole.Zahl("dauer_ms"), Is.GreaterThanOrEqualTo(1000));
            foreach (var zeile in new[] { inKonsole, inDatei })
            {
                Assert.That(zeile.Roh, Does.Not.Contain("reviewmarke50").IgnoreCase, "kein Titel, kein Slug");
                Assert.That(zeile.Roh, Does.Not.Contain("/api/boards/" + slug), "kein Rohpfad");
                Assert.That(zeile.Stufe, Is.EqualTo("Warning"));
            }
        });
    }

    private static List<Protokollzeile> EigeneLangsamzeilen(IEnumerable<Protokollzeile> zeilen, int vorher) =>
        zeilen.Where(zeile => zeile.Ereignis == "anfrage.langsam").Skip(vorher).ToList();

    [Test]
    public async Task Wenn_mi_ein_Board_merkt_dann_steht_board_gemerkt_mit_Board_und_Benutzerkennung_nur_auf_Debug()
    {
        await using var debug = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync("Debug");
        await using var information = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        var miId = await debug.BenutzerIdAsync("mi");

        var imDebug = await debug.WennGemerktWirdAsync("entwicklung", await debug.MiAsync());
        var imInformation = await information.WennGemerktWirdAsync("entwicklung", await information.MiAsync());
        await information.WennGelesenWirdAsync("entwicklung", await information.MiAsync());

        Assert.That(imDebug.Status, Is.EqualTo(204));
        Assert.That(imInformation.Status, Is.EqualTo(204));
        Assert.That(await debug.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "board.gemerkt"), Is.True, string.Join(" | ", debug.Konsolenausgabe()));
        var gemerkt = debug.Konsolenprotokoll().Single(zeile => zeile.Ereignis == "board.gemerkt");
        Assert.Multiple(() =>
        {
            Assert.That(gemerkt.Stufe, Is.EqualTo("Debug"));
            Assert.That(gemerkt.Zahl("benutzerid"), Is.EqualTo(miId));
            Assert.That(gemerkt.Zahl("boardid"), Is.Not.Null);
            Assert.That(gemerkt.Roh, Does.Not.Contain("entwicklung"));
        });
        Assert.That(await information.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "board.gelesen"), Is.True, "Positivkontrolle: die spätere Zeile steht im Protokoll");
        Assert.That(information.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "board.gemerkt"), Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Leseendpunkte_abweisen_dann_nennt_die_Zeile_den_Grund_der_Antwort()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        var mi = await fall.MiAsync();
        var spalte = await fall.SpalteAsync("entwicklung", "Erledigt");

        await fall.WennGelesenWirdAsync("gibt-es-nicht", mi);
        await fall.WennGelesenWirdAsync("entwicklung", mi, "?kartenProSpalte=201");
        await fall.WennDieSpalteGelesenWirdAsync("entwicklung", 999999, mi);
        await fall.WennDieSpalteGelesenWirdAsync("entwicklung", spalte, mi, "?limit=0");
        await fall.WennDieSpalteGelesenWirdAsync("entwicklung", spalte, mi, "?nach=kaputt");
        await fall.WennDieAuswahlGelesenWirdAsync(mi, "?sortierung=name");
        await fall.WennDieAuswahlGelesenWirdAsync(mi, "?sortierung=zuletzt&seite=0");
        await fall.WennDieAuswahlGelesenWirdAsync(mi, "?sortierung=zuletzt&proSeite=101");
        await fall.WennGemerktWirdAsync("gibt-es-nicht", mi);
        await fall.WennGemerktWirdAsync("entwicklung", mi, "x");
        var abweisungen = await fall.AbweisungenImProtokollAsync(10);

        Assert.That(abweisungen, Is.EqualTo(new[]
        {
            (404, "board.nicht-gefunden"), (400, "lesen.karten-pro-spalte-ungueltig"), (404, "board.nicht-gefunden"),
            (400, "lesen.limit-ungueltig"), (400, "lesen.cursor-ungueltig"), (400, "lesen.sortierung-ungueltig"),
            (400, "lesen.seite-ungueltig"), (400, "lesen.pro-seite-ungueltig"), (404, "board.nicht-gefunden"), (413, "anfrage.zu-gross")
        }), "je Abweisung eine Zeile mit dem Grund der Antwort, nie ohne-grund");
    }

    private static JsonElement Spalte(Apiantwort antwort, int index)
    {
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("spalten")[index].Clone();
    }

    private static int[] Anzahlen(Apiantwort antwort)
    {
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("spalten").EnumerateArray().Select(spalte => spalte.GetProperty("anzahl").GetInt32()).ToArray();
    }

    private static List<Guid> Aufgaben(JsonElement seite) =>
        seite.GetProperty("karten").EnumerateArray().Select(karte => karte.GetProperty("aufgabe").GetGuid()).ToList();
}

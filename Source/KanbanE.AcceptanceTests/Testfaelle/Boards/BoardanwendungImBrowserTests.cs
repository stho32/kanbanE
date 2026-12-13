using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00132 F0091 (I0078): die Seite „Einrichten · Anwendungen“, die Chips im Kopf des Boards und die Meldung im Register im Browser. Die Wortlaute sind die der freigegebenen Artboards
// D0008, D0007 und D0004.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class BoardanwendungImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_Anwendungen_bindet_und_loest_dann_folgen_Haken_und_Kopf_ohne_Neuladen_und_eine_zweite_Sitzung_aendert_den_Stand()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.SiehtDieAnwendungenImKopfAsync();

        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false));
        await mi.SetztDenHakenAsync("kd", true);
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", true));
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await welt.LiesBoardAsync()), Is.EqualTo(new[] { "kd=kanbanD" }), "der Server hat die Bindung");

        Assert.That((await welt.BindeAsync("gw")).Status, Is.EqualTo(200));
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", true), ("kd", "kanbanD", true));
        await mi.SetztDenHakenAsync("kd", false);
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", true), ("kd", "kanbanD", false));

        await mi.OeffneDieBoardsichtAsync("entwicklung");
        await mi.SiehtDieAnwendungenImKopfAsync("gw: gitreviewA");
        Assert.That((await welt.BindeAsync("kd")).Status, Is.EqualTo(200));
        await mi.SiehtDieAnwendungenImKopfAsync("gw: gitreviewA", "kd: kanbanD");
        Assert.That((await welt.LoeseAsync("gw")).Status, Is.EqualTo(204));
        Assert.That((await welt.LoeseAsync("kd")).Status, Is.EqualTo(204));
        await mi.SiehtDieAnwendungenImKopfAsync();
    }

    [Test]
    public async Task Wenn_ein_Eingeladener_oder_eine_nicht_registrierte_Anwendung_die_Seite_trifft_dann_gilt_Kein_Recht_bzw_die_Meldung_mit_aktualisierter_Liste()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await using var jb = await welt.ImBrowserAufEntwicklungAsync("jb");
        await jb.OeffneAnwendungenUeberDieAdresseOhneRechtAsync("entwicklung");
        await jb.SiehtKeinRechtFuerDieAnwendungenAsync();

        Assert.That((await welt.RegistriereAsync("zz", "Zetaware")).Status, Is.EqualTo(201));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false), ("zz", "Zetaware", false));
        Assert.That((await welt.EntferneAnwendungAsync("zz")).Status, Is.EqualTo(204));

        await mi.SiehtDieZeileAsync("zz");
        await mi.SetztDenHakenNurAsync("zz", true);
        await mi.SiehtDieMeldungDerAnwendungenAsync("Die Anwendung gibt es unter diesem Kürzel nicht mehr. Die Liste wurde aktualisiert.");
        await mi.SiehtKeineZeileAsync("zz");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false));
    }

    [Test]
    public async Task Wenn_ein_Name_Markup_ist_dann_steht_er_nur_als_Text_und_lange_Namen_sind_im_Kopf_gekuerzt_und_per_Fokus_voll()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        const string lang = "AnwendungsverwaltungEntwicklungQualitaetssicherungProduktion";
        Assert.That((await welt.RegistriereAsync("ml", "<b>x</b>\"><img src=x onerror=window.__x=1>")).Status, Is.EqualTo(201));
        Assert.That((await welt.RegistriereAsync("qa", lang)).Status, Is.EqualTo(201));
        Assert.That((await welt.BindeAsync("ml")).Status, Is.EqualTo(200));
        Assert.That((await welt.BindeAsync("qa")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 360);

        await mi.SiehtDieAnwendungenImKopfAsync("ml: <b>x</b>\"><img src=x onerror=window.__x=1>", "qa: " + lang);
        await mi.SiehtDenLangenNamenGekuerztMitVollemTitelAsync("qa", lang);
        await mi.SiehtDenKopfOhneWaagrechtesScrollenAsync();
        Assert.That(await mi.Anwendungen.SkriptLiefAsync(), Is.False, "kein Name wurde als Markup ausgeführt");
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        Assert.That(await mi.Anwendungen.SkriptLiefAsync(), Is.False);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Mi_die_Anwendungen_bei_360_Pixel_nur_mit_der_Tastatur_bedient_dann_ist_alles_erreichbar_der_Fokus_sichtbar_und_jeder_Text_haelt_4_5_zu_1(bool dunkel)
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", dunkel, breite: 360);
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");

        await mi.DieTastaturFuehrtDurchDieHakenAsync(2);
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", true), ("kd", "kanbanD", false));
        await mi.JederTextDerAnwendungenHaelt45ZuEinInAllenThemenBei360PixelAsync("Kreuze die Anwendungen an", "Das Register pflegt der Superadmin.", "gw", "gitreviewA");
    }

    [Test]
    public async Task Wenn_der_Superadmin_eine_gebundene_Anwendung_entfernen_will_dann_nennt_die_Zeile_aktive_und_archivierte_Boards()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        Assert.That((await welt.BindeAsync("kd")).Status, Is.EqualTo(200));
        await using var sa = await welt.ImBrowserAsync("superadmin");
        await sa.Anwendungen.OeffneUeberAdresseAsync();

        await sa.Anwendungen.EntferneInGebrauchAsync(new Anwendungszeile("kd", "kanbanD", null), "kanbanD ist an 1 aktives Board gebunden. Löse zuerst diese Bindung.");
    }

    [TestCase(1, 1, "kanbanD ist an 1 aktives Board und 1 archiviertes Board gebunden. Löse zuerst diese Bindungen. Dafür musst du das archivierte Board zuerst zurückholen oder löschen.")]
    [TestCase(0, 2, "kanbanD ist an 2 archivierte Boards gebunden. Löse zuerst diese Bindungen. Dafür musst du die archivierten Boards zuerst zurückholen oder löschen.")]
    [TestCase(3, 0, "kanbanD ist an 3 aktive Boards gebunden. Löse zuerst diese Bindungen.")]
    [TestCase(1, 0, "kanbanD ist an 1 aktives Board gebunden. Löse zuerst diese Bindung.")]
    public async Task Wenn_der_Superadmin_die_Anwendung_entfernen_will_dann_nennt_die_Meldung_je_Lage_die_Gruppen_im_Wortlaut_von_D0004(int aktive, int archivierte, string satz)
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await welt.GegebenBoardsGebundenAsync("kd", aktive, archivierte);
        await using var sa = await welt.ImBrowserAsync("superadmin");
        await sa.Anwendungen.OeffneUeberAdresseAsync();

        await sa.Anwendungen.EntferneInGebrauchAsync(new Anwendungszeile("kd", "kanbanD", null), satz);
    }

    [Test]
    public async Task Wenn_die_Seite_offen_ist_und_das_Recht_entzogen_oder_das_Board_archiviert_wird_dann_meldet_sie_es_in_Worten_und_zeigt_keine_Haken_mehr()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        await welt.ArchiviertEntwicklungAsync();

        // Der Weckruf bringt die Seite in Worten in den Zustand, noch ehe ein Haken gesetzt wird.
        await mi.SiehtDieSperreAsync("Board nicht gefunden", "Das Board ist nicht verfügbar.");

        await using var welt2 = await Boardanwendungen.GegebenEntwicklungAsync();
        await using var mi2 = await welt2.ImBrowserAufEntwicklungAsync("mi");
        await mi2.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        Assert.That((await welt2.EntziehtMiDasRechtAsync()).Status, Is.EqualTo(200));

        await mi2.SiehtDieSperreAsync("Kein Recht", "Du darfst die Anwendungen dieses Boards nicht ändern.");
    }

    [Test]
    public async Task Wenn_zwoelf_Anwendungen_gebunden_sind_und_eine_60_Zeichen_traegt_dann_steht_der_Kopf_bei_320_Pixel_in_einer_eigenen_Zeile_und_der_Umschalter_bleibt_bedienbar()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        var lang = new string('N', 60);
        var erwartet = new List<string>();
        for (var nr = 0; nr < 12; nr++)
        {
            var kuerzel = $"a{(char)('a' + nr)}";
            var name = nr == 11 ? lang : $"Anwendung {nr}";
            Assert.That((await welt.RegistriereAsync(kuerzel, name)).Status, Is.EqualTo(201));
            Assert.That((await welt.BindeAsync(kuerzel)).Status, Is.EqualTo(200));
            erwartet.Add($"{kuerzel}: {name}");
        }

        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: 320);

        await mi.SiehtDieAnwendungenImKopfAsync([.. erwartet]);
        await mi.SiehtDenLangenNamenGekuerztMitVollemTitelAsync("al", lang);
        await mi.SiehtDenKopfOhneWaagrechtesScrollenAsync();
        await mi.SiehtDieKopfzeileGeordnetAsync();
    }

    [Test]
    public async Task Wenn_unter_dem_Kuerzel_einer_angezeigten_Anwendung_hinter_dem_Reiter_eine_andere_steht_dann_bindet_der_Haken_nichts_und_die_Liste_zeigt_die_heutige_Anwendung()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        Assert.That((await welt.RegistriereAsync("zz", "Zeiterfassung")).Status, Is.EqualTo(201));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false), ("zz", "Zeiterfassung", false));
        Assert.That((await welt.EntferneAnwendungAsync("zz")).Status, Is.EqualTo(204));
        Assert.That((await welt.RegistriereAsync("zz", "Zahlungszentrum")).Status, Is.EqualTo(201));

        await mi.SetztDenHakenNurAsync("zz", true);

        await mi.SiehtDieMeldungDerAnwendungenAsync("Unter diesem Kürzel steht jetzt eine andere Anwendung. Die Liste wurde aktualisiert.");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false), ("zz", "Zahlungszentrum", false));
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await welt.LiesBoardAsync()), Is.Empty, "der Mensch hat nichts gebunden, was er nicht gesehen hat");
        await mi.OeffneDieBoardsichtAsync("entwicklung");
        await mi.SiehtDieAnwendungenImKopfAsync();

        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false), ("zz", "Zahlungszentrum", false));
        await mi.SetztDenHakenAsync("zz", true);
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", false), ("zz", "Zahlungszentrum", true));
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await welt.LiesBoardAsync()), Is.EqualTo(new[] { "zz=Zahlungszentrum" }), "mit der neuen Zeile bindet der Haken die Anwendung, die er zeigt");
    }

    [Test]
    public async Task Wenn_unter_dem_Kuerzel_einer_gebundenen_Anwendung_hinter_dem_Reiter_eine_andere_gebunden_wird_dann_loest_der_Haken_nichts_und_die_Liste_zeigt_die_heutige_Anwendung()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        Assert.That((await welt.BindeAsync("kd")).Status, Is.EqualTo(200));
        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneAnwendungenUeberDieAdresseAsync("entwicklung");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", true));
        await mi.HaeltDenGezeigtenStandWaehrendAsync("entwicklung", 2, () => welt.TauscheDieGebundeneAnwendungUnterDemselbenKuerzelAsync("kd", "Neue Anwendung"));
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "kanbanD", true));

        await mi.SetztDenHakenNurAsync("kd", false);

        await mi.SiehtDieMeldungDerAnwendungenAsync("Unter diesem Kürzel steht jetzt eine andere Anwendung. Die Liste wurde aktualisiert.");
        await mi.SiehtDieAnwendungenAsync(("gw", "gitreviewA", false), ("kd", "Neue Anwendung", true));
        Assert.That(AnwendungsbindungApi.LiesAnwendungen(await welt.LiesBoardAsync()), Is.EqualTo(new[] { "kd=Neue Anwendung" }), "der Haken hat die Bindung der Anwendung, die er nie gesehen hat, nicht gelöst");
    }

    [TestCase(320, 568)]
    [TestCase(360, 640)]
    public async Task Wenn_zwoelf_lange_Namen_gebunden_sind_dann_behaelt_der_Kartenbereich_auf_dem_Telefon_eine_bedienbare_Hoehe_und_eine_Karte_oeffnet_sich(int breite, int hoehe)
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();
        await welt.LegeKarteAnAsync("Kontrollkarte");
        for (var nr = 0; nr < 12; nr++)
        {
            var kuerzel = $"a{(char)('a' + nr)}";
            Assert.That((await welt.RegistriereAsync(kuerzel, $"Anwendungsverwaltung Nummer {nr:D2} mit sehr langem Namen")).Status, Is.EqualTo(201));
            Assert.That((await welt.BindeAsync(kuerzel)).Status, Is.EqualTo(200));
        }

        await using var mi = await welt.ImBrowserAufEntwicklungAsync("mi", breite: breite);
        await mi.StelleDasFensterAufAsync(breite, hoehe);

        await mi.SiehtDenKartenbereichMitMindesthoeheUndOeffnetDieKarteAsync("Kontrollkarte", 160);
    }
}

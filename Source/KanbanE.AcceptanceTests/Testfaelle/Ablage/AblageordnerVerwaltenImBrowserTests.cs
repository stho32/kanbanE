using KanbanE.AcceptanceTests.Testsprache.Ablage;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Ablage;

[TestFixture, Category("Akzeptanz")]
public sealed class AblageordnerVerwaltenImBrowserTests
{
    [TestCase(false, 1024)]
    [TestCase(true, 360)]
    public async Task Wenn_der_superadmin_einen_fehlenden_und_dann_einen_vorhandenen_ordner_nennt_dann_grund_mit_eingabe_und_danach_wechsel_auch_nach_neuladen(
        bool dunkel, int breite)
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync("<b>x</b>");
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(dunkel, breite);
        var ablage = browser.Ablage;
        await ablage.OeffneUeberKontoAsync();
        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
        var aenderungen = await ablage.ZaehleAenderungenAsync();

        await ablage.OeffneAenderungAsync();
        var fehlt = Path.Combine(instanz.Wegwerfordner, "fehlt");
        await ablage.SendeAsync(fehlt);
        await ablage.PruefeFeldfehlerAsync("Nicht vorhanden: Diesen Ordner gibt es auf dem Server nicht. Lege ihn vorher an.", fehlt);
        var ordnerB = instanz.Ordner("b");
        await ablage.DoppelklickeSendenAsync(ordnerB);
        await ablage.PruefeErfolgAsync();
        await ablage.PruefeAnzeigeAsync(ordnerB, "erreichbar / beschreibbar", [instanz.OrdnerA]);
        await browser.NeuLadenAsync();

        await ablage.PruefeAnzeigeAsync(ordnerB, "erreichbar / beschreibbar", [instanz.OrdnerA]);
        Assert.That(aenderungen(), Is.EqualTo(2), "Der Doppelklick sendet einmal.");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_ordner_fehlt_dann_zeigt_der_abschnitt_nicht_erreichbar_und_die_einstellungen_bleiben_bedienbar()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        Directory.Delete(instanz.OrdnerA);
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);

        await browser.Ablage.OeffneUeberKontoAsync();

        await browser.Ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "nicht erreichbar / nicht beschreibbar", []);
        await browser.Ablage.PruefeEinstellungenBedienbarAsync();
    }

    [Test]
    public async Task Wenn_ein_anderer_tab_inzwischen_geaendert_hat_dann_neu_laden_mit_erhaltenem_entwurf()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ablage = browser.Ablage;
        await ablage.OeffneUeberKontoAsync();
        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
        await ablage.OeffneAenderungAsync();
        var ordnerB = instanz.Ordner("b");
        var ordnerC = instanz.Ordner("c");
        Assert.That((await instanz.WennDerSuperadminAendertAsync(1, ordnerB)).Status, Is.EqualTo(200));

        await ablage.SendeAsync(ordnerC);

        await ablage.PruefeFormularmeldungAsync("Inzwischen geändert — neu laden", ordnerC);
        await ablage.LadeNeuUndBehalteEntwurfAsync(ordnerC);
        await ablage.PruefeAnzeigeAsync(ordnerB, "erreichbar / beschreibbar", [instanz.OrdnerA]);
        await ablage.SendeAsync(ordnerC);
        await ablage.PruefeErfolgAsync();
        await ablage.PruefeAnzeigeAsync(ordnerC, "erreichbar / beschreibbar", [ordnerB, instanz.OrdnerA]);
    }

    [Test]
    public async Task Wenn_die_aenderung_unbestaetigt_abbricht_dann_wird_der_stand_nachgeladen_und_fehlgeschlagen_gemeldet()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ablage = browser.Ablage;
        await ablage.OeffneUeberKontoAsync();
        await ablage.ZaehleAenderungenAsync(brichAb: true);
        await ablage.OeffneAenderungAsync();
        var ordnerB = instanz.Ordner("b");

        await ablage.SendeAsync(ordnerB);

        await ablage.PruefeFormularmeldungAsync(
            "Ändern fehlgeschlagen. Der Ablageordner kann trotzdem geändert worden sein. Prüfe den aktuellen Ordner oben, bevor du es erneut versuchst.", ordnerB);
        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
    }

    [Test]
    public async Task Wenn_eine_aeltere_ansicht_verzoegert_ankommt_nachdem_der_abschnitt_verlassen_wurde_dann_zeigt_sie_nichts()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ablage = browser.Ablage;
        var alteAntwortIstDa = await ablage.VerzoegereErstesLesenAsync(TimeSpan.FromSeconds(3));
        await ablage.OeffneUeberKontoAsync();
        await ablage.VerlasseAsync();
        await ablage.OeffneDirektAsync();

        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
        await alteAntwortIstDa.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(500);
        Assert.That(await ablage.AngezeigterPfadAsync(), Is.EqualTo(instanz.OrdnerA));
    }

    [Test]
    public async Task Wenn_mi_den_abschnitt_direkt_aufruft_dann_sieht_er_kein_recht_ohne_daten_und_keinen_eintrag()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync("Marke-Ablage-4711");
        await instanz.MiMeldetSichAnAsync();
        await using var browser = await instanz.MeldeImBrowserAnAsync("mi", AnmeldenUndAbmelden.PasswortVonMi, false, 1024);

        await browser.Ablage.OeffneDirektAsync();

        await browser.Ablage.PruefeOhneRechtAsync();
        Assert.That(await browser.SeitentextAsync(), Does.Not.Contain("Marke-Ablage-4711"));
    }
}

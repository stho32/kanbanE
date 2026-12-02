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

    [Test]
    public async Task Wenn_nach_einem_konflikt_ein_anderer_tab_zurueckwechselt_dann_sendet_enter_nichts_bis_neu_geladen_wurde_und_der_entwurf_bleibt()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ablage = browser.Ablage;
        await ablage.OeffneUeberKontoAsync();
        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
        var aenderungen = await ablage.ZaehleAenderungenAsync();
        await ablage.OeffneAenderungAsync();
        var ordnerB = instanz.Ordner("b");
        var ordnerC = instanz.Ordner("c");
        Assert.That((await instanz.WennDerSuperadminAendertAsync(1, ordnerB)).Status, Is.EqualTo(200));
        await ablage.SendeAsync(ordnerC);
        await ablage.PruefeFormularmeldungAsync("Inzwischen geändert — neu laden", ordnerC);
        Assert.That((await instanz.WennDerSuperadminAendertAsync(2, instanz.OrdnerA)).Status, Is.EqualTo(200), "Der andere Tab wechselt zurück: bisher 1 stimmt wieder.");

        await ablage.DruckeEnterImPfadfeldAsync();
        await Task.Delay(1000);

        Assert.That(aenderungen(), Is.EqualTo(1), "Nur der Versuch vor dem Konflikt sendet; Enter nach dem Konflikt nicht.");
        var ansicht = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync());
        Assert.That((ansicht.Id, ansicht.Pfad), Is.EqualTo((1, instanz.OrdnerA)));
        await ablage.PruefeEntwurfAsync(ordnerC);
        await ablage.PruefeMeldungSichtbarAsync("Inzwischen geändert — neu laden");
        await ablage.LadeNeuUndBehalteEntwurfAsync(ordnerC);
        await ablage.DruckeEnterImPfadfeldAsync();
        await ablage.PruefeErfolgAsync();
        Assert.That(aenderungen(), Is.EqualTo(2));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_nach_einem_konflikt_das_formular_geschlossen_und_wieder_geoeffnet_wird_dann_sendet_enter_weiter_nichts_bis_neu_geladen_wurde(bool schliesseUndOeffneWieder)
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ablage = browser.Ablage;
        await ablage.OeffneUeberKontoAsync();
        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
        var aenderungen = await ablage.ZaehleAenderungenAsync();
        await ablage.OeffneAenderungAsync();
        var ordnerB = instanz.Ordner("b");
        var ordnerC = instanz.Ordner("c");
        Assert.That((await instanz.WennDerSuperadminAendertAsync(1, ordnerB)).Status, Is.EqualTo(200));
        await ablage.SendeAsync(ordnerC);
        await ablage.PruefeFormularmeldungAsync("Inzwischen geändert — neu laden", ordnerC);
        Assert.That((await instanz.WennDerSuperadminAendertAsync(2, instanz.OrdnerA)).Status, Is.EqualTo(200), "Der andere Tab wechselt zurück: bisher 1 stimmt wieder.");
        if (schliesseUndOeffneWieder)
        {
            await ablage.BrichAbUndOeffneWiederAsync();
            await ablage.PruefeNeuLadenSichtbarAsync();
        }

        await ablage.DruckeEnterImPfadfeldAsync();
        await Task.Delay(1000);

        Assert.That(aenderungen(), Is.EqualTo(1), "Enter vor erfolgreichem Neu laden sendet nichts, auch nach Abbrechen und Wiederöffnen.");
        var ansicht = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync());
        Assert.That((ansicht.Id, ansicht.Pfad), Is.EqualTo((1, instanz.OrdnerA)));
        await ablage.PruefeEntwurfAsync(ordnerC);
        await ablage.LadeNeuUndBehalteEntwurfAsync(ordnerC);
        await ablage.DruckeEnterImPfadfeldAsync();
        await ablage.PruefeErfolgAsync();
        Assert.That(aenderungen(), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_nach_einem_konflikt_der_abschnitt_verlassen_und_wieder_betreten_wird_dann_gilt_der_frisch_geladene_stand_und_die_sperre_ist_aufgehoben()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ablage = browser.Ablage;
        await ablage.OeffneUeberKontoAsync();
        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
        var aenderungen = await ablage.ZaehleAenderungenAsync();
        await ablage.OeffneAenderungAsync();
        var ordnerB = instanz.Ordner("b");
        var ordnerC = instanz.Ordner("c");
        Assert.That((await instanz.WennDerSuperadminAendertAsync(1, ordnerB)).Status, Is.EqualTo(200));
        await ablage.SendeAsync(ordnerC);
        await ablage.PruefeFormularmeldungAsync("Inzwischen geändert — neu laden", ordnerC);

        await ablage.VerlasseUndKehreZurueckAsync();

        await ablage.PruefeAnzeigeAsync(ordnerB, "erreichbar / beschreibbar", [instanz.OrdnerA]);
        await ablage.OeffneAenderungAsync();
        await ablage.SendeAsync(ordnerC);
        await ablage.PruefeErfolgAsync();
        Assert.That(aenderungen(), Is.EqualTo(2));
    }

    [TestCase(999)]
    [TestCase(1000)]
    [TestCase(1001)]
    public async Task Wenn_ein_langer_pfad_eingefuegt_wird_dann_wird_nie_ein_anderer_pfad_gespeichert_und_1001_zeichen_werden_verstaendlich_abgewiesen(int laenge)
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        var eintausend = LangerOrdner(instanz, 1000);
        Directory.CreateDirectory(eintausend + "x");
        var ziel = laenge switch { 999 => LangerOrdner(instanz, 999), 1000 => eintausend, _ => eintausend + "x" };
        Assert.That(ziel, Has.Length.EqualTo(laenge));
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ablage = browser.Ablage;
        await ablage.OeffneUeberKontoAsync();
        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
        var aenderungen = await ablage.ZaehleAenderungenAsync();
        await ablage.OeffneAenderungAsync();

        await ablage.FuegeEinAsync(ziel);
        await ablage.PruefeEntwurfAsync(ziel);
        await ablage.DruckeEnterImPfadfeldAsync();

        if (laenge <= 1000)
        {
            await ablage.PruefeErfolgAsync();
            var gespeichert = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync());
            Assert.That(gespeichert.Pfad, Is.EqualTo(ziel));
            return;
        }

        await ablage.PruefeFeldfehlerAsync("Pfad zu lang: Ein Ablagepfad darf höchstens 1000 Zeichen haben. Deine Eingabe hat 1001 Zeichen.", ziel);
        Assert.That(aenderungen(), Is.Zero, "Eine zu lange Eingabe wird nicht gesendet.");
        Assert.That(Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync()).Pfad, Is.EqualTo(instanz.OrdnerA));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_ordner_nicht_erreichbar_ist_dann_erreicht_der_warntext_in_beiden_themen_4_5_zu_1(bool dunkel)
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        Directory.Delete(instanz.OrdnerA);
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(dunkel, 360);
        await browser.Ablage.OeffneUeberKontoAsync();
        await browser.Ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "nicht erreichbar / nicht beschreibbar", []);

        var kontrast = await browser.Ablage.LiesDenKontrastDerZustandszeileAsync();

        Assert.That(kontrast, Is.GreaterThanOrEqualTo(4.5), "Warntext „nicht erreichbar / nicht beschreibbar“");
    }

    [Test]
    public async Task Wenn_gesendet_wird_dann_ist_abbrechen_gesperrt_und_das_ergebnis_eindeutig()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await instanz.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ablage = browser.Ablage;
        await ablage.OeffneUeberKontoAsync();
        await ablage.PruefeAnzeigeAsync(instanz.OrdnerA, "erreichbar / beschreibbar", []);
        await ablage.ZaehleAenderungenAsync();
        await ablage.OeffneAenderungAsync();
        var ordnerB = instanz.Ordner("b");

        await ablage.SendeAsync(ordnerB);

        await ablage.PruefeSendenGesperrtAsync();
        await ablage.PruefeErfolgAsync();
    }

    // Ein vorhandener Ordner mit genau dieser Pfadlänge, aus Teilen unter dem Namenslimit der Dateisysteme.
    private static string LangerOrdner(Ablageverwaltung instanz, int laenge)
    {
        var pfad = instanz.Wegwerfordner;
        while (laenge - pfad.Length > 200)
        {
            pfad = Path.Combine(pfad, new string('l', 200));
        }
        var rest = laenge - pfad.Length - 1;
        pfad = Path.Combine(pfad, new string('m', rest));
        Directory.CreateDirectory(pfad);
        return pfad;
    }
}

using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Transkripterfassung;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Transkripterfassung.Transkriptvorgabe;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Transkripterfassung;

// B0963, B0964 (R00098 K6, US-5; Artboard D0004 #transkripte): der Bereich „Transkripte erfassen“ der Einstellungen der Instanz im Browser gegen das echte Programm.
[TestFixture, Category("Akzeptanz")]
public sealed class TranskriptvorgabeImBrowserTests
{
    [TestCase(false, 1024)]
    [TestCase(true, 360)]
    [TestCase(false, 320)]
    [TestCase(true, 1024)]
    public async Task K6_Wenn_sa_aus_per_Tastatur_waehlt_dann_geht_genau_eine_Aenderung_an_den_Server_die_Wahl_ist_bis_zur_Antwort_gesperrt_und_danach_steht_aus_mit_sa_und_Zeitpunkt(
        bool dunkel, int breite)
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(dunkel, breite);
        await browser.Transkripte.OeffneUeberKontoAsync();
        var anzahl = browser.Transkripte.ZaehleSchreibanfragen();
        await browser.Transkripte.VerzoegereSchreibanfragenAsync(1500);

        await Expect(browser.Transkripte.HinweisAbsatz).ToHaveTextAsync(Transkriptansicht.Hinweis);
        await browser.Transkripte.ErwarteStandAsync("an");
        await browser.Transkripte.ErwarteGewaehltAsync("an");
        await Expect(browser.Transkripte.Metadaten).ToBeHiddenAsync();
        Assert.That(await browser.Transkripte.PasstInDieBreiteAsync(), Is.True, "Wahl und Seite passen in die Breite");
        await browser.Transkripte.WaehleMitTastaturAsync("aus", "Enter");

        await Expect(browser.Transkripte.Sendestatus).ToHaveTextAsync("Vorgabe wird auf „aus“ gesetzt …");
        await browser.Transkripte.ErwarteGesperrtAsync(true);
        await Expect(browser.Transkripte.Wahl("aus")).ToBeFocusedAsync();
        await browser.Transkripte.ErwarteStandAsync("an");
        await browser.Transkripte.KlickeSofortAsync("aus");
        await browser.Transkripte.KlickeSofortAsync("an");
        await browser.Transkripte.DrueckeTasteAsync("Enter");
        await browser.Transkripte.DrueckeTasteAsync("Space");
        await browser.Transkripte.ErwarteGesperrtAsync(true);
        await browser.Transkripte.ErwarteStandAsync("an");

        await browser.Transkripte.ErwarteGesperrtAsync(false);
        await browser.Transkripte.ErwarteStandAsync("aus");
        await browser.Transkripte.ErwarteGewaehltAsync("aus");
        await browser.Transkripte.ErwarteMetadatenAsync("sa");
        await Expect(browser.Transkripte.Sendestatus).ToBeHiddenAsync();
        await Expect(browser.Transkripte.Wahl("aus")).ToBeFocusedAsync();
        Assert.That(await browser.Transkripte.PasstInDieBreiteAsync(), Is.True, "auch mit Metadaten passt die Seite in die Breite");
        Assert.That(anzahl(), Is.EqualTo(1), "genau eine Änderung geht an den Server");
        await browser.NeuLadenAsync();
        await browser.Transkripte.OeffneUeberKontoAsync();
        await browser.Transkripte.ErwarteStandAsync("aus");
        await browser.Transkripte.ErwarteMetadatenAsync("sa");
        Assert.That((await welt.DieVorgabeLautetAsync()).Erfassen, Is.False, "auch der Server steht auf aus");
    }

    [Test]
    public async Task K6_Wenn_der_gewaehlte_Wert_noch_einmal_gewaehlt_wird_dann_geht_nichts_an_den_Server_und_Leertaste_und_Enter_schalten_zurueck_auf_an()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        await browser.Transkripte.OeffneUeberKontoAsync();
        var anzahl = browser.Transkripte.ZaehleSchreibanfragen();

        await browser.Transkripte.Wahl("an").ClickAsync();
        await browser.Transkripte.WaehleMitTastaturAsync("an", "Enter");
        Assert.That(anzahl(), Is.Zero, "der gewählte Wert sendet nichts");
        await browser.Transkripte.WaehleMitTastaturAsync("aus", "Space");
        await browser.Transkripte.ErwarteStandAsync("aus");
        await browser.Transkripte.WaehleMitTastaturAsync("an", "Enter");

        await browser.Transkripte.ErwarteStandAsync("an");
        await browser.Transkripte.ErwarteMetadatenAsync("sa");
        Assert.That(anzahl(), Is.EqualTo(2));
        Assert.That((await welt.DieVorgabeLautetAsync()).Erfassen, Is.True);
    }

    [Test]
    public async Task K6_Wenn_sa_den_Wert_doppelt_anklickt_dann_geht_genau_eine_Aenderung_an_den_Server()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        await browser.Transkripte.OeffneUeberKontoAsync();
        var anzahl = browser.Transkripte.ZaehleSchreibanfragen();
        await browser.Transkripte.VerzoegereSchreibanfragenAsync(800);

        await browser.Transkripte.Wahl("aus").DblClickAsync();

        await browser.Transkripte.ErwarteStandAsync("aus");
        await browser.Transkripte.ErwarteGesperrtAsync(false);
        Assert.That(anzahl(), Is.EqualTo(1), "ein Doppelklick sendet einmal");
    }

    [TestCase(403, Transkriptansicht.KeineBerechtigung)]
    [TestCase(400, Transkriptansicht.Abgewiesen)]
    [TestCase(500, Transkriptansicht.Unbestaetigt)]
    [TestCase(0, Transkriptansicht.Unbestaetigt)]
    public async Task K6_Wenn_der_Server_beim_Setzen_mit_einem_Fehler_antwortet_dann_steht_wieder_der_gelesene_Wert_mit_der_Meldung_und_Wiederholen_sendet_denselben_Zielwert(
        int status, string meldung)
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        await browser.Transkripte.OeffneUeberKontoAsync();
        var gesendet = new List<string>();
        if (status == 0)
        {
            await browser.Transkripte.BrichSchreibanfragenAbAsync(gesendet);
        }
        else
        {
            await browser.Transkripte.AntworteSchreibanfragenMitAsync(status, gesendet);
        }

        await browser.Transkripte.Wahl("aus").ClickAsync();

        await Expect(browser.Transkripte.Meldung).ToHaveTextAsync(meldung);
        await Expect(browser.Transkripte.Meldung).ToHaveAttributeAsync("role", "alert");
        await Expect(browser.Transkripte.Meldung).Not.ToContainTextAsync("markeServertext");
        await browser.Transkripte.ErwarteStandAsync("an", "Letzter gelesener Wert");
        await browser.Transkripte.ErwarteGewaehltAsync("an");
        await browser.Transkripte.ErwarteGesperrtAsync(false);
        await Expect(browser.Transkripte.Metadaten).ToBeHiddenAsync();
        await Expect(browser.Transkripte.Wiederholen).ToHaveTextAsync("„Aus“ erneut versuchen");
        await Expect(browser.Transkripte.Wiederholen).ToBeFocusedAsync();
        Assert.That((await welt.DieVorgabeLautetAsync()).Erfassen, Is.True, "die Vorgabe wurde nicht geändert");

        await browser.Transkripte.EntferneAlleUmleitungenAsync();
        await browser.Transkripte.Wiederholen.ClickAsync();

        await browser.Transkripte.ErwarteStandAsync("aus");
        await Expect(browser.Transkripte.Meldung).ToBeHiddenAsync();
        await Expect(browser.Transkripte.Wiederholen).ToBeHiddenAsync();
        await browser.Transkripte.ErwarteMetadatenAsync("sa");
        Assert.That(gesendet, Is.EqualTo(new[] { """{"erfassen":false}""" }), "der Versuch trug den Zielwert aus");
        Assert.That((await welt.DieVorgabeLautetAsync()).Erfassen, Is.False, "die Wiederholung sendete denselben Zielwert, nicht den umgekehrten");
    }

    [Test]
    public async Task K6_Wenn_die_Vorgabe_nicht_geladen_werden_kann_dann_steht_der_Ladefehler_ohne_Wahl_und_Erneut_laden_holt_den_Stand()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        await browser.Transkripte.AntworteLesenMitAsync(500, """{"fehler":"markeServertext"}""");

        await browser.Transkripte.OeffneUeberKontoAsync();

        await Expect(browser.Transkripte.HinweisAbsatz).ToHaveTextAsync(Transkriptansicht.Hinweis);
        await Expect(browser.Transkripte.Meldung).ToHaveTextAsync(Transkriptansicht.Ladefehler);
        await Expect(browser.Transkripte.Wiederholen).ToHaveTextAsync("Erneut laden");
        await Expect(browser.Transkripte.Wiederholen).ToBeFocusedAsync();
        await Expect(browser.Transkripte.Gruppe).ToHaveCountAsync(0, new() { Timeout = 500 });
        await Expect(browser.Transkripte.Laedt).ToBeHiddenAsync();

        await browser.Transkripte.EntferneAlleUmleitungenAsync();
        await browser.Transkripte.Wiederholen.ClickAsync();

        await browser.Transkripte.ErwarteStandAsync("an");
        await Expect(browser.Transkripte.Meldung).ToBeHiddenAsync();
    }

    [Test]
    public async Task K6_Wenn_der_Server_ein_Kuerzel_mit_Markup_liefert_dann_erscheint_es_als_Text()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        await browser.Transkripte.AntworteLesenMitAsync(200,
            """{"erfassen":false,"gesetztAm":"2026-12-08T10:00:00+01:00","gesetztVon":"<img src=x onerror=alert(1)>"}""");

        await browser.Transkripte.OeffneUeberKontoAsync();

        await Expect(browser.Transkripte.Metadaten).ToContainTextAsync("<img src=x onerror=alert(1)>");
        await Expect(browser.Transkripte.Abschnitt.Locator("img")).ToHaveCountAsync(0);
        await Expect(browser.Transkripte.Abschnitt.Locator("a")).ToHaveCountAsync(0);
        await Expect(browser.Transkripte.Metadaten).ToHaveTextAsync(new Regex(@"am 08\.12\.2026 um \d{2}:\d{2} Uhr$"));
    }

    [Test]
    public async Task K6_Wenn_die_Antwort_erst_nach_dem_Verlassen_der_Seite_kommt_dann_zeigt_sie_nichts_mehr_und_die_Seite_laesst_sich_neu_oeffnen()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        await browser.Transkripte.OeffneUeberKontoAsync();
        await browser.Transkripte.AntworteSchreibanfragenSpaetMitAsync(500, 1200);

        await browser.Transkripte.Wahl("aus").ClickAsync();
        await browser.Transkripte.ErwarteGesperrtAsync(true);
        await browser.Rueckweg.WechsleZurAdresseAsync("#/instanz/ablage");
        await Expect(browser.Transkripte.Abschnitt).ToBeHiddenAsync();
        await Task.Delay(2200);

        await Expect(browser.Transkripte.Abschnitt).ToBeHiddenAsync();
        await Expect(browser.Transkripte.Meldung).ToHaveAttributeAsync("hidden", "");
        await Expect(browser.Transkripte.Meldung).ToHaveTextAsync("");
        await Expect(browser.Transkripte.WiederholenElement).ToHaveAttributeAsync("hidden", "");
        Assert.That(browser.Konsolenfehler, Is.Empty, "die späte Antwort wird verworfen, sie arbeitet nicht mit einem verlassenen Stand");
        await browser.Transkripte.EntferneAlleUmleitungenAsync();
        await browser.Rueckweg.WechsleZurAdresseAsync("#/instanz/transkripte");
        await browser.Transkripte.ErwarteStandAsync("an");
        await browser.Transkripte.ErwarteGesperrtAsync(false);
        await Expect(browser.Transkripte.Meldung).ToBeHiddenAsync();
    }

    [Test]
    public async Task K6_Wenn_mi_die_Einstellungen_sucht_dann_sieht_mi_den_Eintrag_nicht_den_sa_sieht_und_die_Adresse_fuehrt_zurueck_zum_Board()
    {
        await using var welt = await GegebenEineEingerichteteInstanzAsync();
        await using (var sa = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024))
        {
            await sa.Transkripte.OeffneUeberKontoAsync();
            await Expect(sa.Transkripte.Eintrag).ToBeVisibleAsync();
        }

        await using var browser = await welt.MeldeMiImBrowserAnAsync(1024);

        await browser.Rueckweg.WechsleZurAdresseAsync("#/instanz/transkripte");

        await Expect(browser.Transkripte.Abschnitt).ToBeHiddenAsync();
        await Expect(browser.Transkripte.Wahl("aus")).ToHaveCountAsync(0);
        await Expect(browser.Rueckweg.Seitentitel).Not.ToHaveTextAsync("Transkripte erfassen");
        await Expect(browser.Transkripte.Eintrag).ToHaveCountAsync(0);
    }
}

using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// R00101 K8, K9; Angriffsmatrix I0029 E1–E6. Browser-E2E nur für Browser-Eigenes: Tastatur, Fokus, Ansage, Sendesperre, Fremdtext,
// Verweis auf die Zeile und Fehlerpfade. Der Widerruf selbst (Statuscodes, Wirkung) steht in ApiKeyWiderrufenTests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KeyWiderrufImBrowserTests
{
    private const string Folge = "Programme mit diesem Key bekommen sofort keinen Zugriff mehr. Das lässt sich nicht rückgängig machen.";
    private const string Limit = "Du kannst bis zu 20 aktive API-Keys haben. Widerrufene Keys zählen nicht mit.";
    private const string KeineAktiven = "Keine aktiven API-Keys. " + Limit;
    private const string NichtGefunden = "Der API-Key wurde nicht gefunden. Der Widerruf wurde nicht bestätigt.";
    private const string Unbestaetigt = "Der Widerruf konnte nicht bestätigt werden. Der API-Key kann trotzdem widerrufen worden sein.";
    private const string Abgelaufen = "Deine Sitzung ist abgelaufen. Melde dich erneut an.";
    private const string NurImBrowser = "Um API-Keys zu verwalten, musst du im Browser angemeldet sein.";

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_mi_per_tastatur_widerruft_dann_fragt_ein_dialog_und_erst_die_bestaetigung_sendet_genau_einen_widerruf(
        bool dunkel, int breite)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var sensor = await keys.LegeKeyFuerMiAnAsync("sensor");
        var markup = await keys.LegeKeyFuerMiAnAsync("<b>x</b>");
        var factory = await keys.LegeKeyFuerMiAnAsync("factory");
        await using var browser = await keys.MeldeMiImBrowserAnAsync(dunkel, breite);
        var maske = browser.Keys;
        await maske.VerzoegereWiderrufAsync(2000);
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Widerrufsknoepfe).ToHaveCountAsync(3);
        await Expect(maske.Limithinweis).ToHaveTextAsync(Limit);
        var knopf = maske.Seite.GetByRole(AriaRole.Button,
            new() { NameRegex = new Regex(@"^Widerrufen factory, angelegt am \d{2}\.\d{2}\.\d{4} um \d{2}:\d{2} Uhr$") });
        await Expect(knopf).ToHaveCountAsync(1);
        await knopf.FocusAsync();

        var gesendet = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.DrueckeAsync("Enter");
            await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
            await Expect(maske.WiderrufTitel).ToHaveTextAsync("API-Key „factory“ widerrufen?");
            await Expect(maske.WiderrufFolge).ToHaveTextAsync(Folge);
            await Expect(maske.WiderrufAngelegt).ToHaveTextAsync(new Regex(@"^\d{2}\.\d{2}\.\d{4}, \d{2}:\d{2}$"));
            await Expect(maske.WiderrufAbbrechen).ToBeFocusedAsync();
            await maske.DrueckeAsync("Escape");
            await Expect(maske.Widerrufsdialog).ToBeHiddenAsync();
            await Expect(knopf).ToBeFocusedAsync();

            await maske.DrueckeAsync("Enter");
            await Expect(maske.WiderrufAbbrechen).ToBeFocusedAsync();
            await maske.DrueckeAsync("Tab");
            await Expect(maske.WiderrufSenden).ToBeFocusedAsync();
            await maske.DrueckeAsync("Enter");
            await maske.DrueckeAsync("Enter");
            await Expect(maske.WiderrufSendestatus).ToHaveTextAsync("API-Key wird widerrufen …");
            await Expect(maske.WiderrufSenden).ToHaveAttributeAsync("aria-disabled", "true");
            await Expect(maske.WiderrufAbbrechen).ToHaveAttributeAsync("aria-disabled", "true");
            await Expect(maske.WiderrufSenden).ToBeFocusedAsync();
            await maske.DrueckeAsync("Escape");
            await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
            await Expect(maske.WiderrufErfolg).ToBeVisibleAsync();
        });

        Assert.That(gesendet, Is.EqualTo(new[] { factory.Id }), "genau ein DELETE, nur nach der Bestätigung");
        await Expect(maske.Widerrufsdialog).ToBeHiddenAsync();
        await Expect(maske.WiderrufErfolg).ToHaveTextAsync("API-Key „factory“ widerrufen.");
        await Expect(maske.WiderrufErfolg).ToHaveAttributeAsync("role", "status");
        await Expect(maske.WiderrufErfolg).ToBeFocusedAsync();
        await Expect(maske.Namen).ToHaveTextAsync(new[] { "<b>x</b>", "sensor", "factory" });
        await Expect(maske.Widerrufsknoepfe).ToHaveCountAsync(2);
        await Expect(maske.Zeilen.Nth(2)).ToContainTextAsync("widerrufen am");
        await Expect(maske.WiderrufsknopfDerZeile(2)).ToHaveCountAsync(0);
        await Expect(maske.Limithinweis).ToHaveTextAsync(Limit);
        Assert.That(await maske.ComputedStilAsync("#keys-zeilen tr.keys-widerrufen td", "color"),
            Is.Not.EqualTo(await maske.ComputedStilAsync("#keys-zeilen tr:not(.keys-widerrufen) td", "color")), "gedämpft");
        Assert.That(await maske.ElementeAusServertextImWiderrufAsync(), Is.Zero, "Name nur als Text");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        await keys.DannGiltDerKeyAsync(factory.Bearer, giltNoch: false);
        await keys.DannGiltDerKeyAsync(sensor.Bearer, giltNoch: true);
        await keys.DannGiltDerKeyAsync(markup.Bearer, giltNoch: true);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [TestCase("Abbrechen")]
    [TestCase("Escape")]
    [TestCase("Daneben")]
    public async Task Wenn_der_dialog_nicht_bestaetigt_wird_dann_geht_kein_widerruf_raus_und_der_fokus_kehrt_zurueck(string weg)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var factory = await keys.LegeKeyFuerMiAnAsync("factory");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();

        var gesendet = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.WiderrufsknopfDerZeile(0).ClickAsync();
            await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
            switch (weg)
            {
                case "Abbrechen":
                    await maske.WiderrufAbbrechen.ClickAsync();
                    break;
                case "Escape":
                    await maske.DrueckeAsync("Escape");
                    break;
                default:
                    await maske.KlickeNebenDenDialogAsync();
                    await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
                    await maske.WiderrufAbbrechen.ClickAsync();
                    break;
            }
        });

        Assert.That(gesendet, Is.Empty, weg);
        await Expect(maske.Widerrufsdialog).ToBeHiddenAsync();
        await Expect(maske.WiderrufsknopfDerZeile(0)).ToBeFocusedAsync();
        await Expect(maske.WiderrufErfolg).ToBeHiddenAsync();
        await keys.DannGiltDerKeyAsync(factory.Bearer, giltNoch: true);
    }

    // Cr1 B1: Der zweite Klick eines Doppelklicks auf den Zeilenknopf trifft den Bestätigungsknopf an derselben Stelle.
    [Test]
    public async Task Wenn_zeilen_und_bestaetigungsknopf_sich_ueberlappen_dann_widerruft_kein_doppelklick_und_nur_eine_eigene_bestaetigung()
    {
        const int Zeile = 8;
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var ids = new Dictionary<string, (string Id, string Bearer)>();
        for (var nummer = 1; nummer <= 15; nummer++)
        {
            var name = $"key{nummer:00}";
            ids[name] = await keys.LegeKeyFuerMiAnAsync(name);
        }

        await using var browser = await keys.MeldeMiImBrowserAnAsync(true, 360);
        await browser.Keys.StellGroesseEinAsync(360, 740);
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Widerrufsknoepfe).ToHaveCountAsync(15);
        var ziel = ids[(await maske.Namen.Nth(Zeile).InnerTextAsync()).Trim()];
        var nachbar = ids[(await maske.Namen.Nth(Zeile + 1).InnerTextAsync()).Trim()];
        var (x, y) = await maske.LegeZeilenknopfUnterBestaetigungAsync(Zeile);

        var nachEinzelklickUndEsc = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.KlickeAnAsync(x, y);
            await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
            await maske.DrueckeAsync("Escape");
            await Expect(maske.Widerrufsdialog).ToBeHiddenAsync();
        });
        Assert.That(nachEinzelklickUndEsc, Is.Empty, "Einzelklick plus Esc");

        var nachDoppelklick = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.DoppelklickeAnAsync(x, y);
            await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
        });
        Assert.That(nachDoppelklick, Is.Empty, "Doppelklick auf den Zeilenknopf");
        await Expect(maske.WiderrufErfolg).ToBeHiddenAsync();
        await maske.WiderrufAbbrechen.ClickAsync();
        await Expect(maske.Widerrufsdialog).ToBeHiddenAsync();

        var nachMaus = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.KlickeAnAsync(x, y);
            await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
            await maske.KlickeAnAsync(x, y);
            await Expect(maske.WiderrufErfolg).ToBeVisibleAsync();
        });
        Assert.That(nachMaus, Is.EqualTo(new[] { ziel.Id }), "eigene Bestätigung mit der Maus");
        await keys.DannGiltDerKeyAsync(ziel.Bearer, giltNoch: false);
        await keys.DannGiltDerKeyAsync(nachbar.Bearer, giltNoch: true);
    }

    [TestCase("Enter")]
    [TestCase("Space")]
    public async Task Wenn_der_bestaetigungsknopf_per_tastatur_bedient_wird_dann_sendet_genau_ein_widerruf_fuer_die_zeile(string taste)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var erster = await keys.LegeKeyFuerMiAnAsync("erster");
        var zweiter = await keys.LegeKeyFuerMiAnAsync("zweiter");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.WiderrufsknopfDerZeile(0).FocusAsync();

        var gesendet = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.DrueckeAsync("Enter");
            await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
            await maske.DrueckeAsync("Tab");
            await Expect(maske.WiderrufSenden).ToBeFocusedAsync();
            await maske.DrueckeAsync(taste);
            await Expect(maske.WiderrufErfolg).ToBeVisibleAsync();
        });

        Assert.That(gesendet, Has.Count.EqualTo(1), taste);
        var widerrufen = await keys.WiderrufeneIdsVonMiAsync();
        Assert.That(widerrufen, Has.Count.EqualTo(1));
        Assert.That(new[] { erster.Id, zweiter.Id }, Does.Contain(widerrufen[0]));
        Assert.That(gesendet[0], Is.EqualTo(widerrufen[0]));
    }

    [Test]
    public async Task Wenn_namen_markup_enthalten_dann_stehen_sie_in_liste_dialog_knopfname_und_ansage_nur_als_text()
    {
        const string bild = "<img src=x onerror=window.__x=1>";
        const string skript = "\"><script>window.__x=1</script>";
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.LegeKeyFuerMiAnAsync(skript);
        var erster = await keys.LegeKeyFuerMiAnAsync(bild);
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Namen).ToHaveTextAsync(new[] { bild, skript });
        await Expect(maske.WiderrufsknopfDerZeile(0)).ToHaveAccessibleNameAsync(new Regex("^Widerrufen " + Regex.Escape(bild) + ", angelegt am "));
        Assert.That(await maske.AttributeMitMarkeAsync("__x"), Is.Empty, "der Name steht nie in einem Attribut");
        await maske.WiderrufsknopfDerZeile(0).ClickAsync();
        await Expect(maske.WiderrufTitel).ToHaveTextAsync($"API-Key „{bild}“ widerrufen?");
        Assert.That(await maske.ElementeAusServertextImWiderrufAsync(), Is.Zero);
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);

        await maske.WiderrufSenden.ClickAsync();
        await Expect(maske.WiderrufErfolg).ToHaveTextAsync($"API-Key „{bild}“ widerrufen.");
        Assert.That(await maske.ElementeAusServertextImWiderrufAsync(), Is.Zero);
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
        Assert.That(await keys.WiderrufeneIdsVonMiAsync(), Is.EqualTo(new[] { erster.Id }));
    }

    [Test]
    public async Task Wenn_die_liste_in_anderer_reihenfolge_kommt_dann_widerruft_der_knopf_den_key_seiner_zeile_auch_bei_gleichem_namen()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var alt = await keys.LegeKeyFuerMiAnAsync("factory");
        await keys.WiderrufeUeberDieApiAsync(alt.Id);
        var neu = await keys.LegeKeyFuerMiAnAsync("factory");
        var sensor = await keys.LegeKeyFuerMiAnAsync("sensor");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.VertauscheListenreihenfolgeAsync();
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(3);
        await Expect(maske.Zeilen.Last).ToContainTextAsync("sensor");

        var gesendet = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.Zeilen.Filter(new() { HasText = "sensor" }).Locator("button").ClickAsync();
            await Expect(maske.WiderrufTitel).ToHaveTextAsync("API-Key „sensor“ widerrufen?");
            await maske.WiderrufSenden.ClickAsync();
            await Expect(maske.WiderrufErfolg).ToHaveTextAsync("API-Key „sensor“ widerrufen.");
        });

        Assert.That(gesendet, Is.EqualTo(new[] { sensor.Id }));
        await keys.DannGiltDerKeyAsync(sensor.Bearer, giltNoch: false);
        await keys.DannGiltDerKeyAsync(neu.Bearer, giltNoch: true);
        gesendet = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.Zeilen.Filter(new() { HasText = "factory" }).Locator("button").ClickAsync();
            await maske.WiderrufSenden.ClickAsync();
            await Expect(maske.WiderrufErfolg).ToHaveTextAsync("API-Key „factory“ widerrufen.");
        });
        Assert.That(gesendet, Is.EqualTo(new[] { neu.Id }), "der aktive factory, nicht der schon widerrufene gleichnamige");
        await keys.DannGiltDerKeyAsync(neu.Bearer, giltNoch: false);
    }

    [TestCase(404, """{"fehler":"key.unbekannt"}""", NichtGefunden, true)]
    [TestCase(500, "", Unbestaetigt, true)]
    [TestCase(503, """{"fehler":"datenbank.nicht-erreichbar"}""", Unbestaetigt, true)]
    [TestCase(400, """{"fehler":"anfrage.ungueltig"}""", Unbestaetigt, true)]
    [TestCase(403, """{"fehler":"herkunft.unzulaessig"}""", Unbestaetigt, true)]
    [TestCase(0, "", Unbestaetigt, true)]
    [TestCase(401, """{"fehler":"anmeldung.erforderlich"}""", Abgelaufen, false)]
    [TestCase(403, """{"fehler":"anmeldung.sitzung-erforderlich"}""", NurImBrowser, false)]
    public async Task Wenn_der_server_den_widerruf_nicht_bestaetigt_dann_steht_eine_meldung_und_es_wird_nie_wiederholt(
        int status, string inhalt, string meldung, bool liestDieListeNeu)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var factory = await keys.LegeKeyFuerMiAnAsync("factory");
        await keys.LegeKeyFuerMiAnAsync("sensor");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Widerrufsknoepfe).ToHaveCountAsync(2);
        if (status == 0)
        {
            await maske.BrichWiderrufAbAsync();
        }
        else
        {
            await maske.BeantworteWiderrufAsync(status, inhalt);
        }

        IReadOnlyList<int> antworten = [];
        IReadOnlyList<string> gesendet = [];
        var gelesen = await maske.ZaehleListenabfragenAsync(async () =>
        {
            antworten = await maske.SammleWiderrufstatusAsync(async () =>
            {
                gesendet = await maske.SammleWiderrufeAsync(async () =>
                {
                    await maske.WiderrufsknopfDerZeile(1).FocusAsync();
                    await maske.DrueckeAsync("Enter");
                    await Expect(maske.Widerrufsdialog).ToBeVisibleAsync();
                    await maske.WiderrufSenden.ClickAsync();
                    await Expect(maske.WiderrufMeldung).ToHaveTextAsync(meldung);
                });
            });
        });

        Assert.That(gesendet, Has.Count.EqualTo(1), "kein Wiederholungsversuch");
        if (status > 0)
        {
            Assert.That(antworten, Is.EqualTo(new[] { status }), "der Status steht am Antwortobjekt");
        }
        Assert.That(gelesen, Is.EqualTo(liestDieListeNeu ? 1 : 0));
        await Expect(maske.Widerrufsdialog).ToBeHiddenAsync();
        await Expect(maske.WiderrufErfolg).ToBeHiddenAsync();
        await Expect(maske.WiderrufMeldung).ToHaveAttributeAsync("role", "alert");
        if (liestDieListeNeu)
        {
            await Expect(maske.WiderrufMeldung).ToBeFocusedAsync();
            await Expect(maske.WiderrufAktion).ToHaveTextAsync("Liste neu laden");
            await Expect(maske.Widerrufsknoepfe).ToHaveCountAsync(2);
            var nachgelesen = await maske.ZaehleListenabfragenAsync(() => maske.WiderrufAktion.ClickAsync());
            Assert.That(nachgelesen, Is.EqualTo(1));
            await Expect(maske.WiderrufMeldung).ToBeHiddenAsync();
            await Expect(maske.NeuKnopf).ToBeFocusedAsync();
        }
        else
        {
            await Expect(maske.WiderrufMeldung).ToBeFocusedAsync();
            await Expect(maske.WiderrufAktion).ToHaveTextAsync("Zur Anmeldung");
            await maske.HebeAbfangenAufAsync();
            await maske.WiderrufAktion.ClickAsync();
            await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        }

        Assert.That(await Alltext(maske), Does.Not.Contain("key.unbekannt").And.Not.Contain("herkunft.").And.Not.Contain("datenbank."));
        await keys.DannGiltDerKeyAsync(factory.Bearer, giltNoch: true);
    }

    [Test]
    public async Task Wenn_die_passwortpflicht_den_widerruf_sperrt_dann_erscheint_die_pflichtseite_ohne_wiederholung()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var factory = await keys.LegeKeyFuerMiAnAsync("factory");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.BeantworteWiderrufAsync(403, """{"fehler":"passwort.wechsel-erforderlich"}""");

        var gesendet = await maske.SammleWiderrufeAsync(async () =>
        {
            await maske.WiderrufsknopfDerZeile(0).ClickAsync();
            await maske.WiderrufSenden.ClickAsync();
            await Expect(maske.Pflichtseite).ToBeVisibleAsync();
        });

        Assert.That(gesendet, Has.Count.EqualTo(1));
        await Expect(maske.Widerrufsdialog).ToBeHiddenAsync();
        await Expect(maske.WiderrufErfolg).ToBeHiddenAsync();
        await keys.DannGiltDerKeyAsync(factory.Bearer, giltNoch: true);
    }

    [Test]
    public async Task Wenn_nur_widerrufene_keys_da_sind_dann_stehen_ihre_zeilen_ohne_knopf_und_das_anlegen_geht()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var erster = await keys.LegeKeyFuerMiAnAsync("factory");
        var zweiter = await keys.LegeKeyFuerMiAnAsync("sensor");
        await keys.WiderrufeUeberDieApiAsync(erster.Id);
        await keys.WiderrufeUeberDieApiAsync(zweiter.Id);
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        await Expect(maske.Widerrufsknoepfe).ToHaveCountAsync(0);
        await Expect(maske.Zeilen.First).ToContainTextAsync("widerrufen am");
        await Expect(maske.Zeilen.Last).ToContainTextAsync("widerrufen am");
        await Expect(maske.Limithinweis).ToHaveTextAsync(KeineAktiven);
        await Expect(maske.NeuKnopf).ToBeEnabledAsync();
        await maske.LegeAnAsync("neu");
        await Expect(maske.Klartext).ToBeVisibleAsync();
        await maske.SchliessenKnopf.ClickAsync();
        await Expect(maske.Widerrufsknoepfe).ToHaveCountAsync(1);
        await Expect(maske.Limithinweis).ToHaveTextAsync(Limit);
    }

    [Test]
    public async Task Wenn_die_seite_waehrend_des_widerrufs_verlassen_wird_dann_aendert_die_spaete_antwort_nichts()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        var factory = await keys.LegeKeyFuerMiAnAsync("factory");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.VerzoegereWiderrufAsync(1500);
        await maske.OeffneUeberKontomenueAsync();
        await maske.WiderrufsknopfDerZeile(0).ClickAsync();

        var gelesen = await maske.ZaehleListenabfragenAsync(async () =>
        {
            await maske.WiderrufSenden.ClickAsync();
            await Expect(maske.WiderrufSendestatus).ToHaveTextAsync("API-Key wird widerrufen …");
            await maske.OeffneAdresseAsync("#/");
            await Expect(maske.Seite).ToBeHiddenAsync();
            await maske.WarteAsync(2500);
        });

        Assert.That(gelesen, Is.Zero, "die späte Antwort liest keine Liste nach");
        await Expect(maske.Seite).ToBeHiddenAsync();
        await Expect(maske.WiderrufErfolg).ToBeHiddenAsync();
        await Expect(maske.Widerrufsdialog).ToBeHiddenAsync();
        await maske.HebeAbfangenAufAsync();
        await maske.OeffneAdresseAsync(Keymaske.Route);
        await Expect(maske.WiderrufErfolg).ToBeHiddenAsync();
        await Expect(maske.Zeilen.First).ToContainTextAsync("widerrufen am");
        await keys.DannGiltDerKeyAsync(factory.Bearer, giltNoch: false);
    }

    private static Task<string> Alltext(Keymaske maske) => maske.Seite.InnerTextAsync();
}

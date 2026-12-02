using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using Verwaltung = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// R00037 Kriterium „Maske“, nur Browser-Eigenes (Fokus, Esc, Doppelklick, Text statt Markup, Darstellung); Matrix I15,
// Prüfliste Oberfläche (Fokus, Senden, Fehlermeldungen als alert, späte Antworten).
[TestFixture]
[Category("Akzeptanz")]
public class BenutzerLoeschenBrowserTests
{
    private const string Loeschpfad = "/api/benutzer/tk";

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_der_Superadmin_tk_nach_Bestaetigung_loescht_dann_steht_die_Zeile_gedaempft_unten_mit_Hinweis_und_Fokus(bool dunkel, int breite)
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);

        await Expect(maske.LoeschenKnopf("sa")).ToHaveCountAsync(0);
        await Expect(maske.LoeschenKnopf("mi")).ToHaveCountAsync(1);
        var ohneAnfrage = await maske.ZaehleAnfragenAsync(Loeschpfad, async () =>
        {
            await maske.LoeschenKnopf("tk").ClickAsync();
            await Expect(maske.Loeschtitel).ToHaveTextAsync("Tom Klein (tk) löschen?");
            await Expect(maske.Loeschfolgen).ToHaveTextAsync(["Alle Sitzungen enden.", "Alle API-Keys werden widerrufen.",
                "Alle Boardrechte werden entzogen.", "Die Person wird stillgelegt. Erfasste Zeiten und Zuständigkeiten bleiben lesbar."]);
            Assert.That(await maske.FokusIdAsync(), Is.EqualTo("benutzer-loeschen-abbrechen"));
            await maske.DrueckeAsync("Escape");
            await Expect(maske.Loeschdialog).ToBeHiddenAsync();
            Assert.That((await maske.KuerzelDerFokussiertenZeileAsync(), await maske.AktionDesFokussiertenKnopfsAsync()), Is.EqualTo(("", "loeschen")));
            await maske.LoeschenKnopf("tk").ClickAsync();
            await maske.LoeschenAbbrechen.ClickAsync();
            await Expect(maske.Loeschdialog).ToBeHiddenAsync();
            Assert.That(await maske.AktionDesFokussiertenKnopfsAsync(), Is.EqualTo("loeschen"));
        });
        Assert.That(ohneAnfrage, Is.EqualTo(0), "Esc und Abbrechen senden nichts");

        await maske.VerzoegereLoeschenAsync(1500);
        await maske.LoeschenKnopf("tk").ClickAsync();
        var anfragen = await maske.ZaehleAnfragenAsync(Loeschpfad, async () =>
        {
            await maske.SendeDieBestaetigungZweimalSofortAsync();
            await maske.LoeschenBestaetigen.DblClickAsync(new() { Force = true });
            await maske.DrueckeAsync("Enter");
            await Expect(maske.Loeschdialog).ToBeHiddenAsync(new() { Timeout = 8000 });
        });

        Assert.That(anfragen, Is.EqualTo(1), "Doppelklick und Enter senden genau eine Anfrage");
        await Expect(maske.Erfolg).ToHaveTextAsync("Tom Klein wurde gelöscht.");
        await Expect(maske.Zeilen.Last).ToContainTextAsync("gelöscht, Person stillgelegt");
        await Expect(maske.Zeilen.Last).ToContainTextAsync("Board „Altsystem“ verwaltest du, bis ein Admin benannt ist.");
        await Expect(maske.Zeilen.Last).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("benutzer-zeile-geloescht"));
        await Expect(maske.LoeschenKnopf("tk")).ToHaveCountAsync(0);
        Assert.That(await maske.KuerzelDerFokussiertenZeileAsync(), Is.EqualTo(Verwaltung.Tk), "der Fokus liegt auf der gelöschten Zeile");
        Assert.That(await maske.Zeile(Verwaltung.Tk).IsVisibleAsync(), Is.True);
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // UX-Befund 1 (#21, WCAG 1.4.10): ein langer Name (80 × „W“ ohne Umbruchstelle) bleibt in Titel, Aktionen und Erfolgsmeldung lesbar.
    [TestCase(false, 320)]
    [TestCase(true, 320)]
    [TestCase(false, 360)]
    [TestCase(true, 360)]
    public async Task Wenn_der_Name_sehr_lang_ist_dann_passen_Dialog_und_Erfolgsmeldung_ohne_waagerechtes_Scrollen(bool dunkel, int breite)
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var langerName = new string('W', 80);
        var angelegt = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg,
            BenutzerAnlegen.AngabenAlsJson("lang-login", "lw", langerName, "Startpasswort-2026"), "application/json", verwaltung.CookieDesSuperadmins));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Benutzer;
        await maske.SetzeBreiteAsync(breite);
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);

        await maske.LoeschenKnopf("lw").ClickAsync();

        await Expect(maske.Loeschtitel).ToHaveTextAsync($"{langerName} (lw) löschen?");
        Assert.That(await maske.IstOhneWaagerechtenUeberlaufAsync(maske.Loeschdialog), Is.True, "Dialog");
        Assert.That(await maske.IstOhneWaagerechtenUeberlaufAsync(maske.Loeschtitel), Is.True, "Titel vollständig");
        Assert.That(await maske.IstOhneWaagerechtenUeberlaufAsync(maske.LoeschenAbbrechen), Is.True, "Abbrechen");
        Assert.That(await maske.IstOhneWaagerechtenUeberlaufAsync(maske.LoeschenBestaetigen), Is.True, "Löschen");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);

        await maske.LoeschenBestaetigen.ClickAsync();

        await Expect(maske.Erfolg).ToHaveTextAsync($"{langerName} wurde gelöscht.");
        Assert.That(await maske.IstOhneWaagerechtenUeberlaufAsync(maske.Erfolg), Is.True, "Erfolgsmeldung");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
    }

    // Dieselbe Klasse in den Nachbardialogen derselben Zeile: Passwort setzen, Verlauf und die Erfolgsmeldung des Neusetzens.
    [Test]
    public async Task Wenn_der_Name_sehr_lang_ist_dann_passen_auch_Passwort_und_Verlaufsdialog_auf_320_Pixel()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        var langerName = new string('W', 80);
        var angelegt = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg,
            BenutzerAnlegen.AngabenAlsJson("lang-login", "lw", langerName, "Startpasswort-2026"), "application/json", verwaltung.CookieDesSuperadmins));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true, false, 320);
        var maske = browser.Benutzer;
        await maske.SetzeBreiteAsync(320);
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);

        await maske.VerlaufKnopf("lw").ClickAsync();
        await Expect(maske.Verlaufstitel).ToContainTextAsync(langerName);
        Assert.That(await maske.IstOhneWaagerechtenUeberlaufAsync(maske.Verlaufstitel), Is.True, "Verlaufstitel");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        await maske.DrueckeAsync("Escape");

        await maske.OeffnePasswortSetzenAsync("lw");
        await Expect(maske.Neusetztitel).ToContainTextAsync(langerName);
        Assert.That(await maske.IstOhneWaagerechtenUeberlaufAsync(maske.Neusetztitel), Is.True, "Titel Passwort setzen");
        await maske.NeuesPasswortfeld.FillAsync("Neues-Passwort-2026");
        await maske.SetzePasswortAsync();
        await Expect(maske.Erfolg).ToHaveTextAsync($"Das Passwort von {langerName} wurde neu gesetzt.");
        Assert.That(await maske.IstOhneWaagerechtenUeberlaufAsync(maske.Erfolg), Is.True, "Erfolgsmeldung");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
    }

    // UX-Befund 2 (#21, WCAG 2.4.3/2.4.7): beim Senden bleibt der Fokus sichtbar im Dialog, Tab und Umschalt+Tab bleiben darin,
    // es geht genau ein DELETE hinaus, und nach dem Erfolg trägt die Zeile sichtbar den Fokus.
    [Test]
    public async Task Wenn_mit_Enter_bestaetigt_und_die_Antwort_zurueckgehalten_wird_dann_bleibt_der_Fokus_sichtbar_im_Dialog()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);
        await maske.LoeschenKnopf("jb").FocusAsync();
        await maske.DrueckeAsync("Enter");
        await Expect(maske.Loeschdialog).ToBeVisibleAsync();
        await maske.DrueckeAsync("Tab");
        Assert.That(await maske.SichtbarerFokusImDialogAsync(), Is.EqualTo("benutzer-loeschen-senden"), "Positivkontrolle: Fokus auf „Löschen“");
        await maske.VerzoegereLoeschenAsync(2500);

        var anfragen = await maske.ZaehleAnfragenAsync("/api/benutzer/jb", async () =>
        {
            await maske.DrueckeAsync("Enter");
            await Expect(maske.LoeschenSendestatus).ToHaveTextAsync("Benutzer wird gelöscht …");
            Assert.That(await maske.SichtbarerFokusImDialogAsync(), Is.EqualTo("benutzer-loeschen-senden"), "sofort nach dem Senden");
            await maske.DrueckeAsync("Tab");
            Assert.That(await maske.SichtbarerFokusImDialogAsync(), Is.Not.Empty.And.Not.EqualTo("BODY"), "nach Tab");
            await maske.DrueckeAsync("Shift+Tab");
            Assert.That(await maske.SichtbarerFokusImDialogAsync(), Is.EqualTo("benutzer-loeschen-senden"), "nach Umschalt+Tab");
            await maske.DrueckeAsync("Enter");
            await Expect(maske.Loeschdialog).ToBeHiddenAsync(new() { Timeout = 8000 });
        });

        Assert.That(anfragen, Is.EqualTo(1), "genau ein DELETE");
        await Expect(maske.Erfolg).ToHaveTextAsync("Jonas Bauer wurde gelöscht.");
        Assert.That(await maske.ZeileHatSichtbarenFokusAsync("jb"), Is.True, "die gelöschte Zeile trägt sichtbar den Fokus");
    }

    [Test]
    public async Task Wenn_das_Loeschen_scheitert_dann_steht_die_Meldung_im_Dialog_die_Zeile_bleibt_und_ein_neuer_Versuch_gelingt()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);

        foreach (var (status, inhalt, meldung) in new[]
        {
            (403, "{\"fehler\":\"recht.fehlt\"}", "Nur der Superadmin darf Benutzer löschen."),
            (500, "{}", "Der Benutzer konnte nicht gelöscht werden. Fehlercode: http-500.")
        })
        {
            await maske.BeantworteLoeschenAsync(status, inhalt);
            await maske.LoeschenKnopf("jb").ClickAsync();
            await maske.LoeschenBestaetigen.ClickAsync();
            await Expect(maske.Loeschmeldung).ToHaveTextAsync(meldung);
            await Expect(maske.Loeschmeldung).ToHaveAttributeAsync("role", "alert");
            Assert.That(await maske.FokusIdAsync(), Is.EqualTo("benutzer-loeschen-meldung"));
            await maske.LoeschenAbbrechen.ClickAsync();
            await maske.HebeAbfangenAufAsync();
        }

        await maske.BrichLoeschenAbAsync();
        await maske.LoeschenKnopf("jb").ClickAsync();
        await maske.LoeschenBestaetigen.ClickAsync();
        await Expect(maske.Loeschmeldung).ToContainTextAsync("Löschen fehlgeschlagen.");
        await Expect(maske.Zeile("jb")).ToContainTextAsync("muss Passwort ändern");
        await maske.HebeAbfangenAufAsync();
        await maske.LoeschenBestaetigen.ClickAsync();

        await Expect(maske.Loeschdialog).ToBeHiddenAsync();
        await Expect(maske.Zeilen.Last).ToContainTextAsync("gelöscht, Person stillgelegt");
        await Expect(maske.Erfolg).ToHaveTextAsync("Jonas Bauer wurde gelöscht.");
    }

    [Test]
    public async Task Wenn_jb_in_einem_zweiten_Tab_schon_geloescht_wurde_dann_aktualisiert_sich_nur_die_Liste_ohne_Fehlermeldung()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);
        await maske.LoeschenKnopf("jb").ClickAsync();

        var zweiterTab = await verwaltung.WennDerSuperadminLoeschtAsync("jb");
        await maske.LoeschenBestaetigen.ClickAsync();

        Assert.That(zweiterTab.Status, Is.EqualTo(200));
        await Expect(maske.Loeschdialog).ToBeHiddenAsync();
        await Expect(maske.Zeilen.Last).ToContainTextAsync("gelöscht, Person stillgelegt");
        await Expect(maske.Loeschmeldung).ToBeHiddenAsync();
        await Expect(maske.Erfolg).ToHaveTextAsync("");
    }

    // Abgleich mit #20 (ADR-0043 „Passwort“): gelöscht ⇒ 409 benutzer.geloescht; die Liste zeigt danach keinen Passwort-Knopf mehr.
    [Test]
    public async Task Wenn_jb_waehrend_des_offenen_Passwortdialogs_geloescht_wird_dann_meldet_der_Dialog_es_und_die_Zeile_hat_nur_noch_den_Verlauf()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);
        await maske.OeffnePasswortSetzenAsync("jb");

        var zweiterTab = await verwaltung.WennDerSuperadminLoeschtAsync("jb");
        await maske.NeuesPasswortfeld.FillAsync("Neues-Passwort-2026");
        await maske.SetzePasswortAsync();

        Assert.That(zweiterTab.Status, Is.EqualTo(200));
        await Expect(maske.Neusetzmeldung).ToHaveTextAsync("Dieser Benutzer wurde gelöscht. Die Liste wurde neu geladen.");
        await Expect(maske.NeuesPasswortfeld).ToHaveValueAsync("");
        await Expect(maske.Zeilen.Last).ToContainTextAsync("gelöscht, Person stillgelegt");
        await Expect(maske.PasswortSetzenKnopf("jb")).ToHaveCountAsync(0);
        await Expect(maske.LoeschenKnopf("jb")).ToHaveCountAsync(0);
        await Expect(maske.VerlaufKnopf("jb")).ToHaveCountAsync(1);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Sitzung_beim_Loeschen_abgelaufen_ist_dann_fuehrt_der_Weg_zur_Anmeldung()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);

        await maske.BeantworteLoeschenAsync(401, "{\"fehler\":\"anmeldung.erforderlich\"}");
        await maske.LoeschenKnopf("jb").ClickAsync();
        await maske.LoeschenBestaetigen.ClickAsync();

        await Expect(maske.Loeschdialog).ToBeHiddenAsync();
        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
    }

    [Test]
    public async Task Wenn_die_Antwort_erst_nach_dem_Weggehen_kommt_dann_zeigt_die_Maske_nichts_mehr_davon()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);

        await maske.VerzoegereLoeschenAsync(1500);
        var antwort = maske.ErwarteLoeschantwortAsync();
        await maske.LoeschenKnopf("jb").ClickAsync();
        await maske.LoeschenBestaetigen.ClickAsync();
        await maske.OeffneAdresseAsync("#/");
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);
        await maske.WarteBisDieAntwortVerarbeitetIstAsync(antwort);

        await Expect(maske.Loeschdialog).ToBeHiddenAsync();
        await Expect(maske.Erfolg).ToHaveTextAsync("");
    }

    [Test]
    public async Task Wenn_der_Name_Markup_ist_dann_steht_er_im_Dialog_als_Text()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        const string markup = "<img src=x onerror=\"window.__x=1\">";
        var angelegt = await verwaltung.SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg,
            BenutzerAnlegen.AngabenAlsJson("markup-login", "mk", markup, "Startpasswort-2026"), "application/json", verwaltung.CookieDesSuperadmins));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(3);

        await maske.LoeschenKnopf("mk").ClickAsync();

        await Expect(maske.Loeschtitel).ToHaveTextAsync($"{markup} (mk) löschen?");
        Assert.That(await maske.ElementeAusServertextImLoeschdialogAsync(), Is.EqualTo(0));
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
    }
}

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

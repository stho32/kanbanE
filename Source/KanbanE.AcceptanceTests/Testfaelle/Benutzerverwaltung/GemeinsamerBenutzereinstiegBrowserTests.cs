using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using Verwaltung = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

[TestFixture]
[Category("Akzeptanz")]
public sealed class GemeinsamerBenutzereinstiegBrowserTests
{
    [TestCase(1120)]
    [TestCase(360)]
    public async Task Wenn_der_Superadmin_Benutzer_in_den_Einstellungen_waehlt_dann_oeffnet_sich_die_gemeinsame_Seite_mit_Rueckweg(int breite)
    {
        await using var welt = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true, false, breite);
        var navigation = browser.Benutzer;

        await navigation.OeffneEinstellungenAsync();
        await navigation.WaehleBenutzerInDenEinstellungenAsync(breite == 360);

        await Expect(navigation.Liste).ToBeVisibleAsync();
        Assert.That(browser.Adresse, Does.EndWith("#/benutzer"));
        await navigation.KehreInDieEinstellungenZurueckAsync();
        Assert.That(browser.Adresse, Does.EndWith("#/instanz/signale"));
    }

    [TestCase("bauer", "bauer", "Jonas Bauer")]
    [TestCase("bauer&q=mi", "", "Superadmin")]
    [TestCase("bauer&%71=mi", "", "Superadmin")]
    [TestCase("bau%0Aer", "", "Superadmin")]
    [TestCase("%FF", "", "Superadmin")]
    public async Task Wenn_ein_altes_Lesezeichen_geoeffnet_wird_dann_ersetzt_die_Weiterleitung_den_Eintrag_ohne_Suchtext(string q, string erwartet, string name)
    {
        await using var welt = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        Assert.That((await welt.WennDerSuperadminJbAnlegtAsync()).Status, Is.EqualTo(201));
        await using var browser = await welt.MeldeImBrowserAnAsync(true, false, 1120);
        var navigation = browser.Benutzer;
        await navigation.OeffneEinstellungenAsync();
        var vorher = await navigation.VerlaufAsync();

        await navigation.OeffneAdresseAsync($"#/instanz/benutzer?q={q}&seite=2&filter=agenten");

        await Expect(navigation.Liste).ToBeVisibleAsync();
        var erwartetSichtbarerName = navigation.Namen.Filter(new() { HasTextRegex = new Regex($"^{Regex.Escape(name)}$") });
        await Expect(erwartetSichtbarerName).ToBeVisibleAsync();
        await Expect(navigation.Suchfeld).ToHaveValueAsync(erwartet);
        await Expect(navigation.Seitenangabe).ToContainTextAsync("Seite 1 von");
        await Expect(browser.Personen.Filter("Alle")).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.That(browser.Adresse, Does.EndWith("#/benutzer"));
        Assert.That(await navigation.VerlaufAsync(), Is.EqualTo((vorher.Laenge + 1, "null")));
        await browser.ZurueckAsync();
        await Expect(navigation.Instanzeinstellungen).ToBeVisibleAsync();
        Assert.That(browser.Adresse, Does.EndWith("#/instanz/signale"));
        var verlauf = await browser.Personen.AlleVerlaufseintraegeAsync();
        Assert.That(verlauf, Does.Not.Contain("q=").And.Not.Contain("#/instanz/benutzer"));
    }

    [Test]
    public async Task Wenn_mi_den_Altlink_oeffnet_dann_sieht_sie_die_Liste_ohne_Anmeldespalten_und_ohne_Verwaltungsabruf()
    {
        await using var welt = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(false, false, 360);
        var navigation = browser.Benutzer;
        await browser.Signale.PruefeKeinenZugangAsync();

        var abrufe = await navigation.ZaehleAnfragenAsync("/api/benutzer", async () =>
        {
            await navigation.OeffneAdresseAsync("#/instanz/benutzer");
            await Expect(navigation.Liste).ToBeVisibleAsync();
        });

        Assert.That(browser.Adresse, Does.EndWith("#/benutzer"));
        Assert.That(abrufe, Is.Zero);
        await Expect(navigation.Liste.GetByRole(AriaRole.Columnheader,
            new() { NameRegex = new Regex("^(Anmeldename|Zustand|Anlegedatum)$") })).ToHaveCountAsync(0);
        await Expect(navigation.Suchfeld).ToHaveAttributeAsync("placeholder", "Name oder Kürzel");
        await Expect(navigation.EinstellungenImKontomenue).ToBeHiddenAsync();
        await Expect(navigation.RueckwegInDieEinstellungen).ToBeHiddenAsync();
        await navigation.AnlegenKnopf.ClickAsync();
        await Expect(navigation.Dialog).ToBeVisibleAsync();
        await Expect(navigation.ArtMitAnmeldung).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Wenn_der_Superadmin_den_letzten_Boardadmin_loescht_dann_nennt_die_Bestaetigung_nur_das_verwaiste_Board()
    {
        await using var welt = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true, true, 360);
        var navigation = browser.Benutzer;
        await navigation.OeffneAdresseAsync("#/benutzer");
        var status = navigation.Erfolg;
        await Expect(status).ToHaveTextAsync("");

        await navigation.LoeschenKnopf("tk").ClickAsync();
        await navigation.LoeschenBestaetigen.ClickAsync();

        await Expect(status).ToBeVisibleAsync();
        await Expect(status).ToHaveTextAsync("Tom Klein wurde gelöscht. Board „Altsystem“ verwaltest du, bis ein Admin benannt ist.");
        var bestandsliste = await welt.WennDerSuperadminDieListeLiestAsync("?q=klein");
        Assert.That(bestandsliste.Status, Is.EqualTo(200));
        var geloescht = BenutzerverwaltungApi.Eintraege(bestandsliste).Single();
        Assert.That(geloescht["verwaisteBoards"], Is.EqualTo("""[{"slug":"altsystem","titel":"Altsystem"}]"""));
    }

    [Test]
    public async Task Wenn_der_Boardtitel_Markup_enthaelt_dann_erscheint_er_woertlich_in_der_Loeschbestaetigung()
    {
        await using var welt = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        Assert.That((await welt.WennDerSuperadminJbAnlegtAsync()).Status, Is.EqualTo(201));
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var navigation = browser.Benutzer;
        const string titel = "<b>Altsystem</b>";
        await navigation.BeantworteLoeschenAsync(200, $$"""{"kuerzel":"jb","verwaisteBoards":[{"slug":"altsystem","titel":"{{titel}}"}]}""");
        await navigation.OeffneAdresseAsync("#/benutzer");

        await navigation.LoeschenKnopf("jb").ClickAsync();
        await navigation.LoeschenBestaetigen.ClickAsync();

        await Expect(navigation.Erfolg).ToBeVisibleAsync();
        await Expect(navigation.Erfolg).ToHaveTextAsync($"Jonas Bauer wurde gelöscht. Board „{titel}“ verwaltest du, bis ein Admin benannt ist.");
        await Expect(navigation.Erfolg.Locator("bdi")).ToHaveTextAsync(titel);
        await Expect(navigation.Erfolg.Locator("b")).ToHaveCountAsync(0);
    }

    [Test]
    public void Wenn_die_Oberflaeche_ausgeliefert_wird_dann_kommt_die_alte_Route_nur_in_der_Weiterleitung_vor()
    {
        var wurzel = Oberflaechenwurzel();
        var dateien = Directory.GetFiles(wurzel, "*", SearchOption.AllDirectories);
        var fundstellen = new List<string>();
        foreach (var pfad in dateien)
        {
            var inhalt = File.ReadAllText(pfad);
            var anzahl = Regex.Count(inhalt, "#/instanz/benutzer");
            fundstellen.AddRange(Enumerable.Repeat(Path.GetRelativePath(wurzel, pfad), anzahl));
        }

        Assert.That(dateien.Select(Path.GetFileName), Does.Contain("index.html").And.Not.Contain("benutzer.js"));
        Assert.That(fundstellen, Is.EqualTo(new[] { "personen.js" }));
        var markup = File.ReadAllText(Path.Combine(wurzel, "index.html"));
        Assert.That(markup, Does.Not.Match("id=\"benutzer-(?:inhalt|zeilen|suchfeld|anlegen-dialog|ohne-recht)\""));
    }

    private static string Oberflaechenwurzel([CallerFilePath] string quelldatei = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(quelldatei)!, "../../../KanbanE.Web/wwwroot"));
}

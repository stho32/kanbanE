using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Testsprache.Oberflaeche;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;
using Benutzerwelt = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class SpaltenlistenBrowserTests
{
    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_die_heutige_Benutzerliste_umgebrochen_wird_dann_behaelt_sie_ihre_Spalten(bool alsSuperadmin)
    {
        await using var welt = await DieSechsPersonen.GegebenAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(alsSuperadmin, breite: 1280);
        await browser.Personen.OeffneUeberKontomenueAsync();
        await Expect(browser.Personen.Zeilen).ToHaveCountAsync(6);

        await SpaltenlistenAbtastung.PruefeAufJederBreiteAsync(browser, Spaltenlistenart.Benutzer, Benutzerspalten(alsSuperadmin), "mi");
    }

    [Test]
    public async Task Wenn_der_Benutzerverlauf_umgebrochen_wird_dann_behaelt_er_seine_Spalten()
    {
        await using var welt = await Benutzerwelt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenEinNotwegFuerDenSuperadminAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true, breite: 1280);
        await browser.Benutzer.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await browser.Benutzer.OeffneVerlaufAsync("sa");
        await Expect(browser.Benutzer.Verlaufszeilen).ToHaveCountAsync(1);

        await SpaltenlistenAbtastung.PruefeAufJederBreiteAsync(browser, Spaltenlistenart.Verlauf, ["Zeit", "Art", "Durch"], "Passwort neu gesetzt");
    }

    // Erwartet rot vor B0713: Unter 600 px fehlen alle fünf Köpfe im Zugänglichkeitsbaum.
    [Test]
    public async Task Wenn_die_Berechtigten_umgebrochen_und_nach_Stufenwechsel_neu_gezeichnet_werden_dann_behalten_sie_ihre_Spalten()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("jb", "bearbeiten");
        await using var browser = await welt.MeldeImBrowserAnAsync("mi", breite: 1280);
        var rechte = browser.Rechte;
        await rechte.OeffneRechteVonEntwicklungAsync();
        await Expect(rechte.Namen).ToHaveCountAsync(2);

        var spalten = new[] { "Name", "Kürzel", "Stufe", "Seit", "Aktion" };
        using (Assert.EnterMultipleScope())
        {
            await SpaltenlistenAbtastung.PruefeAufJederBreiteAsync(browser, Spaltenlistenart.Rechte, spalten, "jb");
            await browser.Feldkontrast.StelleDarstellungEinAsync(Feldthema.Hell, 360);
            var vorher = await rechte.LesungAsync();
            await rechte.Stufenoption("jb", "eingeladen").ClickAsync();
            Assert.That(await welt.WarteAufStufeAsync("jb", "eingeladen"), Is.EqualTo("eingeladen"));
            await Expect(rechte.Liste).Not.ToHaveAttributeAsync("data-lesung", vorher!);
            Assert.That(await browser.Spaltenliste(Spaltenlistenart.Rechte).LiesSpaltenueberschriftenAsync(), Is.EqualTo(spalten), "nach dem Stufenwechsel bei 360 px");
        }
    }

    [Test]
    public async Task Wenn_Eigene_API_Keys_angezeigt_werden_dann_bleiben_die_Spaltenkoepfe_sichtbar()
    {
        await using var welt = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await welt.GegebenMiHatKeysAsync(1);
        await using var browser = await welt.MeldeMiImBrowserAnAsync(breite: 1280);
        await browser.Keys.OeffneUeberKontomenueAsync();
        await Expect(browser.Keys.Namen).ToHaveCountAsync(1);

        await SpaltenlistenAbtastung.PruefeAufJederBreiteAsync(browser, Spaltenlistenart.ApiKeys, ["Name", "Angelegt"], null);
    }

    [Test]
    public async Task Wenn_der_Superadmin_auf_Seite_zwei_blaettert_dann_bleiben_alle_Spalten_im_Baum()
    {
        await using var welt = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.Gegeben45PersonenAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true, breite: 360);
        await browser.Personen.OeffneUeberKontomenueAsync();
        await Expect(browser.Personen.Zeilen).ToHaveCountAsync(40);

        await browser.Personen.BlaettereWeiterAsync();
        await Expect(browser.Personen.Seitenangabe).ToHaveTextAsync("Seite 2 von 2 · 41–45 von 45 Personen");
        await Expect(browser.Personen.Zeilen).ToHaveCountAsync(5);
        Assert.That(await browser.Spaltenliste(Spaltenlistenart.Benutzer).LiesSpaltenueberschriftenAsync(), Is.EqualTo(Benutzerspalten(true)));
    }

    private static string[] Benutzerspalten(bool alsSuperadmin)
    {
        if (alsSuperadmin)
        {
            return ["Name", "Kürzel", "Art", "Anmeldung", "Anmeldename", "Zustand", "Anlegedatum", "Aktionen"];
        }

        return ["Name", "Kürzel", "Art", "Anmeldung", "Aktionen"];
    }
}

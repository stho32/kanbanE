using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;
using Welt = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// R00036, Kriterium „Verlauf“ im Browser (Angriffsmatrix I0019–I0021 H15): Dialog, Laden, Fehlerpfad, Fokus.
[TestFixture]
[Category("Akzeptanz")]
public class BenutzerVerlaufBrowserTests
{
    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_der_superadmin_den_verlauf_von_jb_und_sa_oeffnet_dann_stehen_die_zeilen_neueste_zuerst_mit_handelndem(bool dunkel, int breite)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        Assert.That((await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, Welt.NeuesVonJb)).Status, Is.EqualTo(204));
        await new PasswortpflichtApi(welt.Instanz).MeldeAnUndErsetzeDasVergebenePasswortAsync(Welt.Jb, Welt.NeuesVonJb, "jb-drittes-passwort-99");
        await welt.GegebenEinNotwegFuerDenSuperadminAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await maske.OeffneVerlaufAsync("jb");

        await Expect(maske.Verlaufstitel).ToHaveTextAsync("Verlauf · Jonas Bauer (jb)");
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(4);
        var zeilen = await maske.VerlaufszeilentexteAsync();
        Assert.That(zeilen.Select(zeile => zeile[(zeile.IndexOf(" | ", StringComparison.Ordinal) + 3)..]), Is.EqualTo(new[]
        {
            "Vergebenes Passwort ersetzt | Jonas Bauer (jb)",
            "Passwort neu gesetzt | Superadmin (sa)",
            "Vergebenes Passwort ersetzt | Jonas Bauer (jb)",
            "Benutzer angelegt | Superadmin (sa)"
        }));
        Assert.That(zeilen, Has.All.Match(@"^\d\d\.\d\d\.\d{4} · \d\d:\d\d \| "));
        await maske.DrueckeAsync("Escape");
        await Expect(maske.Verlaufsdialog).ToBeHiddenAsync();
        await Expect(maske.VerlaufKnopf("jb")).ToBeFocusedAsync();

        await maske.OeffneVerlaufAsync("sa");
        await Expect(maske.Verlaufstitel).ToHaveTextAsync("Verlauf · Superadmin (sa)");
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(1);
        await Expect(maske.Verlaufszeilen.First).ToContainTextAsync("Passwort neu gesetzt");
        await Expect(maske.Verlaufszeilen.First).ToContainTextAsync("Notweg am Server");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // WCAG 1.3.1 (UX-Befund #20): Der Zugänglichkeitsbaum nennt Zeit, Art und Durch auf jeder Breite als Spaltenüberschriften,
    // auch dort, wo die sichtbare Überschriftenzeile der Kartenansicht gegen Feldnamen in den Zellen getauscht ist.
    [TestCase(360, false)]
    [TestCase(360, true)]
    [TestCase(599, false)]
    [TestCase(600, false)]
    [TestCase(1280, false)]
    public async Task Wenn_der_verlauf_gefuellt_ist_dann_nennt_der_zugaenglichkeitsbaum_zeit_art_und_durch_als_spaltenueberschriften(int breite, bool dunkel)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        Assert.That((await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, Welt.NeuesVonJb)).Status, Is.EqualTo(204));
        await using var browser = await welt.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await maske.OeffneVerlaufAsync("jb");
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(3);

        Assert.That(await maske.VerlaufsueberschriftenImBaumAsync(), Is.EqualTo(new[] { "Zeit", "Art", "Durch" }));
        var tabelle = maske.Verlaufstabelle;
        await Expect(tabelle.GetByRole(Microsoft.Playwright.AriaRole.Row)).ToHaveCountAsync(4);
        await Expect(tabelle.GetByRole(Microsoft.Playwright.AriaRole.Cell)).ToHaveCountAsync(9);
        await Expect(tabelle).ToMatchAriaSnapshotAsync("""
            - table "Verlauf":
              - rowgroup:
                - row "Zeit Art Durch":
                  - columnheader "Zeit"
                  - columnheader "Art"
                  - columnheader "Durch"
            """);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_eine_unbekannte_art_im_verlauf_steht_dann_erscheint_sie_als_text()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenEinNotwegFuerDenSuperadminAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await maske.BeantworteVerlaufAsync(200, """{"eintraege":[{"zeitpunkt":"2026-12-01T10:27:00Z","art":"benutzer.zukunft","durch":null,"zusatz":{}}]}""");
        await maske.OeffneVerlaufAsync("sa");

        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(1);
        var zeilen = await maske.VerlaufszeilentexteAsync();
        Assert.That(zeilen.Single(), Does.Contain(" | benutzer.zukunft | Notweg am Server"));
    }

    [Test]
    public async Task Wenn_der_server_langsam_ist_dann_laedt_der_verlauf_und_bei_500_hilft_erneut_laden()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenEinNotwegFuerDenSuperadminAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await maske.VerzoegereVerlaufAsync(1500);
        await maske.OeffneVerlaufAsync("sa");
        await Expect(maske.VerlaufLaedt).ToBeVisibleAsync();
        await Expect(maske.VerlaufLaedt).ToHaveTextAsync("Verlauf lädt …");
        await Expect(maske.Verlaufsdialog.Locator("#benutzer-verlauf-leer")).ToBeHiddenAsync();
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(1, new() { Timeout = 6000 });
        await maske.HebeAbfangenAufAsync();
        await maske.DrueckeAsync("Escape");

        await maske.BeantworteVerlaufAsync(500, "{}");
        await maske.OeffneVerlaufAsync("sa");
        await Expect(maske.VerlaufLadefehler).ToContainTextAsync("Der Verlauf konnte nicht geladen werden.");
        await Expect(maske.VerlaufErneutKnopf).ToBeFocusedAsync();
        await maske.HebeAbfangenAufAsync();
        await maske.VerlaufErneutKnopf.ClickAsync();
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(1);
        await Expect(maske.VerlaufLadefehler).ToBeHiddenAsync();
    }

    [Test]
    public async Task Wenn_eine_aeltere_langsame_antwort_nach_einer_neueren_kommt_dann_zeigt_der_dialog_die_neuere()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await welt.GegebenEinNotwegFuerDenSuperadminAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await maske.VerzoegereVerlaufVonAsync("jb", 2500);
        await maske.OeffneVerlaufAsync("jb");
        await maske.DrueckeAsync("Escape");
        await maske.OeffneVerlaufAsync("sa");
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(1);
        await maske.WarteAsync(3500);

        await Expect(maske.Verlaufstitel).ToHaveTextAsync("Verlauf · Superadmin (sa)");
        await Expect(maske.Verlaufstabelle).ToBeVisibleAsync();
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(1);
        await Expect(maske.Verlaufszeilen.First).ToContainTextAsync("Notweg am Server");
    }

    [Test]
    public async Task Wenn_die_sitzung_beim_lesen_abgelaufen_ist_dann_zeigt_die_maske_die_anmeldeseite()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await maske.BeantworteVerlaufAsync(401, """{"fehler":"anmeldung.erforderlich"}""");
        await maske.VerlaufKnopf("sa").ClickAsync();

        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await Expect(maske.Verlaufsdialog).ToBeHiddenAsync();
    }

    [Test]
    public async Task Wenn_mit_der_tastatur_bedient_wird_dann_bleibt_tab_im_verlauf_und_schliessen_gibt_den_fokus_zurueck()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await maske.OeffneVerlaufAsync("sa");

        var imDialog = new List<bool>();
        for (var schritt = 0; schritt < 4; schritt++)
        {
            await maske.DrueckeAsync("Tab");
            imDialog.Add(await maske.FokusLiegtImDialogAsync());
            await maske.DrueckeAsync("Shift+Tab");
            imDialog.Add(await maske.FokusLiegtImDialogAsync());
        }

        await maske.Verlaufsdialog.GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Schließen", Exact = true }).ClickAsync();

        Assert.That(imDialog, Has.All.True);
        await Expect(maske.Verlaufsdialog).ToBeHiddenAsync();
        await Expect(maske.VerlaufKnopf("sa")).ToBeFocusedAsync();
    }
}

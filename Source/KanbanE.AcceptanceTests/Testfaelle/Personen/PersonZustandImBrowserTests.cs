using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// B0646 (R00054 US-1 bis US-3, Artboard D0015 #stilllegen-*, Angriffsmatrix I0134 O1–O4): nur Browser-Eigenes — Aktion je Recht, Rückfrage mit Fokus,
// Abbrechen und Esc ohne Anfrage, Doppelklick gegen verzögerten Server, Statuszeile, Fokus, Meldungen, Fremdtext, Darstellung.
// Die Fachregeln selbst laufen über den Interactor und die API (PersonZustandApiTests).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class PersonZustandImBrowserTests
{
    private const string Fremdtext = "<img src=x onerror=\"window.__x=1\">";

    [Test]
    public async Task O1_Wenn_mi_und_der_Superadmin_alle_Zeilen_beider_Seiten_ansehen_dann_tragen_nur_Zeilen_mit_Recht_eine_Zustandsaktion()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.GegebenFuellagentenAsync(40);
        await welt.LegeStillAsync(welt.Mi, "entw");

        var alsMi = await AlleZeilenAsync(welt, false);
        var alsSuperadmin = await AlleZeilenAsync(welt, true);

        Assert.That(alsMi, Has.Count.EqualTo(49), "Positivkontrolle: beide Seiten gesehen");
        Assert.That(alsSuperadmin, Has.Count.EqualTo(49));
        foreach (var zeile in alsMi)
        {
            var teile = zeile.Split('|');
            var istAgent = teile[1] == "Agent";
            var erwartet = "";
            if (istAgent && teile[2] == "stillgelegt")
            {
                erwartet = "Zurückholen";
            }
            else if (istAgent)
            {
                erwartet = "Stilllegen";
            }

            Assert.That(teile[3], Is.EqualTo(erwartet), $"mi: {zeile}");
        }

        foreach (var zeile in alsSuperadmin)
        {
            var teile = zeile.Split('|');
            var beschriftung = "Stilllegen";
            if (teile[2] == "stillgelegt")
            {
                beschriftung = "Zurückholen";
            }

            var erwartet = "";
            if (teile[1] is "Agent" || teile[4] == "ohne")
            {
                erwartet = beschriftung;
            }

            Assert.That(teile[3], Is.EqualTo(erwartet), $"Superadmin: {zeile}");
        }

        Assert.That(alsSuperadmin.Single(zeile => zeile.StartsWith("Hanna Kurz|", StringComparison.Ordinal)), Is.EqualTo("Hanna Kurz|Mensch|aktiv|Stilllegen|ohne"));
        Assert.That(alsMi.Single(zeile => zeile.StartsWith("Hanna Kurz|", StringComparison.Ordinal)), Is.EqualTo("Hanna Kurz|Mensch|aktiv||ohne"));
        Assert.That(alsMi.Single(zeile => zeile.StartsWith("Tom Klein|", StringComparison.Ordinal)), Is.EqualTo("Tom Klein|Mensch|stillgelegt||gelöscht"));
        Assert.That(alsMi.Single(zeile => zeile.StartsWith("Entwickler|", StringComparison.Ordinal)), Is.EqualTo("Entwickler|Agent|stillgelegt|Zurückholen|—"));
    }

    [Test]
    public async Task O1_Wenn_nur_Menschen_auf_der_Seite_stehen_dann_fehlt_die_Spalte_Aktionen_fuer_mi_und_steht_fuer_den_Superadmin()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await using var mi = await welt.ImBrowserAsync(false);

        await mi.Personen.Filter("Mit Anmeldung").ClickAsync();
        await Expect(mi.Zustand.Zeilen).ToHaveCountAsync(3);
        await Expect(mi.Zustand.Aktionskopf).ToBeHiddenAsync();
        Assert.That(await mi.Zustand.AlleZustandsaktionen.CountAsync(), Is.Zero);

        await mi.Personen.Filter("Agenten").ClickAsync();
        await Expect(mi.Zustand.Aktionskopf).ToBeVisibleAsync();
        await Expect(mi.Zustand.Aktionskopf).ToHaveTextAsync("Aktionen");
    }

    [Test]
    public async Task K1_K2_O4_Wenn_mi_entw_stilllegt_dann_fragt_die_Rueckfrage_nach_und_Abbrechen_und_Esc_senden_nichts()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;

        await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();

        await Expect(zustand.Rueckfrage).ToBeVisibleAsync();
        await Expect(zustand.Titel).ToHaveTextAsync("Entwickler (entw) stilllegen?");
        await Expect(zustand.Rueckfrage).ToHaveAccessibleNameAsync("Entwickler (entw) stilllegen?");
        await Expect(zustand.Folgen).ToHaveTextAsync(
            ["Die Person bleibt in der Liste und an ihren bisherigen Aufgaben sichtbar.", "Sie fehlt in der Auswahl für neue Zuständigkeiten. Du kannst sie hier zurückholen."]);
        await Expect(zustand.Abbrechen).ToBeFocusedAsync();
        await Expect(zustand.Titel.Locator("bdi.mono")).ToHaveTextAsync("entw");

        await zustand.Abbrechen.ClickAsync();
        await Expect(zustand.Rueckfrage).ToBeHiddenAsync();
        await Expect(zustand.Aktion("Entwickler", "Stilllegen")).ToBeFocusedAsync();
        await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();
        await Expect(zustand.Abbrechen).ToBeFocusedAsync();
        await zustand.DrueckeAsync("Escape");
        await Expect(zustand.Rueckfrage).ToBeHiddenAsync();
        await Expect(zustand.Aktion("Entwickler", "Stilllegen")).ToBeFocusedAsync();

        Assert.That(zustand.Zustandsanfragen, Is.Zero, "Abbrechen und Esc senden nichts");
        Assert.That(await welt.ZustandDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"));
        await Expect(zustand.StillChipDerZeile("Entwickler")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task K1_US2_Wenn_mi_bestaetigt_und_doppelklickt_dann_sendet_es_einmal_meldet_in_der_Statuszeile_und_der_Fokus_liegt_auf_Zurueckholen_und_zurueck()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;
        await zustand.VerzoegereAntwortAsync(1200);
        await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();

        await zustand.Stilllegen.DblClickAsync();

        await Expect(zustand.Sendestatus).ToHaveTextAsync("Entwickler (entw) wird stillgelegt …");
        await Expect(zustand.Stilllegen).ToHaveAttributeAsync("aria-disabled", "true");
        await Expect(zustand.Statuszeile).ToHaveTextAsync("Entwickler (entw) ist stillgelegt.", new() { Timeout = 15000 });
        await Expect(zustand.Rueckfrage).ToBeHiddenAsync();
        await Expect(zustand.StillChipDerZeile("Entwickler")).ToHaveTextAsync("stillgelegt");
        await Expect(zustand.Aktion("Entwickler", "Zurückholen")).ToBeFocusedAsync();
        Assert.That(zustand.Zustandsanfragen, Is.EqualTo(1), "der Doppelklick sendet einmal");
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo("entw|person.stillgelegt|mi"));

        await zustand.Aktion("Entwickler", "Zurückholen").DblClickAsync();

        await Expect(zustand.Statuszeile).ToHaveTextAsync("Entwickler (entw) wird zurückgeholt …");
        await Expect(zustand.Statuszeile).ToHaveTextAsync("Entwickler (entw) ist wieder aktiv.", new() { Timeout = 15000 });
        await Expect(zustand.StillChipDerZeile("Entwickler")).ToHaveCountAsync(0);
        await Expect(zustand.Aktion("Entwickler", "Stilllegen")).ToBeFocusedAsync();
        Assert.That(zustand.Zustandsanfragen, Is.EqualTo(2), "auch das Zurückholen sendet einmal, ohne Rückfrage");
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo("entw|person.stillgelegt|mi;entw|person.zurueckgeholt|mi"));
    }

    [Test]
    public async Task US3_Wenn_der_Superadmin_Hanna_Kurz_stilllegt_dann_steht_sie_mit_dem_Chip_in_der_Liste()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var zustand = browser.Zustand;

        await zustand.Aktion("Hanna Kurz", "Stilllegen").ClickAsync();
        await Expect(zustand.Titel).ToHaveTextAsync("Hanna Kurz (hk) stilllegen?");
        await zustand.Stilllegen.ClickAsync();

        await Expect(zustand.Statuszeile).ToHaveTextAsync("Hanna Kurz (hk) ist stillgelegt.");
        await Expect(zustand.StillChipDerZeile("Hanna Kurz")).ToHaveTextAsync("stillgelegt");
        await Expect(zustand.Aktion("Hanna Kurz", "Zurückholen")).ToBeFocusedAsync();
        await Expect(browser.Kuerzel.ZeilenaktionDerPerson("hk")).ToBeVisibleAsync();
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo("hk|person.stillgelegt|sa"));
    }

    [TestCase(403, """{"fehler":"recht.fehlt"}""", "Du darfst den Zustand dieser Person nicht ändern.")]
    [TestCase(409, """{"fehler":"person.hat-benutzer"}""", "Diese Person hat einen Benutzer. Sie wird nur stillgelegt, wenn ihr Benutzer in den Einstellungen der Instanz gelöscht wird.")]
    [TestCase(409, """{"fehler":"person.benutzer-geloescht"}""", "Der Benutzer dieser Person wurde gelöscht. Die Person kann nicht zurückgeholt werden.")]
    [TestCase(404, """{"fehler":"person.unbekannt"}""", "Unter dem Kürzel „entw“ gibt es keine Person mehr. Die Liste wurde neu geladen.")]
    public async Task Wenn_der_Server_abweist_dann_steht_die_Meldung_in_Worten_der_Fokus_darauf_und_die_Liste_ist_neu_geladen(int status, string antwort, string meldung)
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;
        var abrufe = await browser.Personen.SammleListenabrufeAsync(async () =>
        {
            await zustand.BeantworteMitAsync(status, antwort);
            await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();
            await zustand.Stilllegen.ClickAsync();
            await Expect(zustand.Meldung).ToHaveTextAsync(meldung);
            await Expect(zustand.Meldung).ToBeFocusedAsync();
            await Expect(zustand.Rueckfrage).ToBeHiddenAsync();
        });

        Assert.That(abrufe, Has.Count.GreaterThanOrEqualTo(1), "die Liste wurde nach der Abweisung neu gelesen");
        await Expect(zustand.StillChipDerZeile("Entwickler")).ToHaveCountAsync(0);
        await Expect(zustand.Statuszeile).ToHaveTextAsync("");
        Assert.That(await welt.ZustandDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"), "Zeile unverändert");
    }

    [Test]
    public async Task Wenn_das_Kuerzel_nach_dem_Oeffnen_der_Rueckfrage_geaendert_wurde_dann_nennt_der_404_das_alte_Kuerzel_in_Festbreite_und_die_Person_steht_unter_dem_neuen()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;
        await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();
        await Expect(zustand.Rueckfrage).ToBeVisibleAsync();
        await welt.WennDasKuerzelGeaendertWirdAsync("entw", "devux");

        await zustand.Stilllegen.ClickAsync();

        await Expect(zustand.Meldung).ToHaveTextAsync("Unter dem Kürzel „entw“ gibt es keine Person mehr. Die Liste wurde neu geladen.");
        await Expect(zustand.Meldung.Locator("bdi.mono")).ToHaveTextAsync("entw");
        await Expect(zustand.Meldung).ToHaveAttributeAsync("role", "alert");
        await Expect(zustand.Meldung).ToBeFocusedAsync();
        await Expect(zustand.ZustandsaktionDerPerson("devux")).ToBeVisibleAsync();
        Assert.That(await welt.ZustandDerPersonAsync("devux"), Is.EqualTo("devux|Entwickler|2|aktiv"), "die Person unter dem neuen Kürzel wurde nicht angefasst");
        await Expect(zustand.Meldung.Locator("bdi.mono")).ToHaveCSSAsync("unicode-bidi", "isolate");
    }

    [TestCase("stillgelegt")]
    [TestCase("zurueckgeholt")]
    public async Task B1_Wenn_ein_Zustandswechsel_nicht_bestaetigt_wurde_dann_sendet_kein_weiterer_Klick_bis_die_Liste_neu_geladen_ist(string richtung)
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.LegeStillAsync(welt.Mi, "arch");
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;
        await zustand.BrichAbAsync();
        if (richtung == "stillgelegt")
        {
            await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();
            await zustand.Stilllegen.ClickAsync();
        }
        else
        {
            await zustand.Aktion("Architekt", "Zurückholen").ClickAsync();
        }

        await Expect(zustand.Unbestaetigt).ToBeVisibleAsync();
        Assert.That(zustand.Zustandsanfragen, Is.EqualTo(1));

        await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync(new() { Force = true });
        await zustand.Aktion("Architekt", "Zurückholen").ClickAsync(new() { Force = true });
        await zustand.Aktion("Entwickler", "Stilllegen").FocusAsync();
        await zustand.DrueckeAsync("Enter");
        await browser.Personen.WarteAsync(400);

        Assert.That(zustand.Zustandsanfragen, Is.EqualTo(1), "bis zum Neuladen sendet kein weiterer Klick");
        await Expect(zustand.Rueckfrage).ToBeHiddenAsync();
        await Expect(zustand.Unbestaetigt).ToBeVisibleAsync();
        await Expect(zustand.Aktion("Entwickler", "Stilllegen")).ToHaveAttributeAsync("aria-disabled", "true");

        await zustand.HebeAbfangenAufAsync();
        await zustand.ListeNeuLaden.ClickAsync();
        await Expect(zustand.Unbestaetigt).ToBeHiddenAsync();
        await Expect(zustand.Aktion("Entwickler", "Stilllegen")).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();
        await Expect(zustand.Rueckfrage).ToBeVisibleAsync();
    }

    [Test]
    public async Task B2_Wenn_das_Zurueckholen_auf_die_Antwort_wartet_dann_oeffnen_Kuerzel_aendern_und_Person_anlegen_nichts_und_der_Fokus_liegt_danach_auf_Stilllegen()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.LegeStillAsync(welt.Superadmin, "arch");
        await using var browser = await welt.ImBrowserAsync(true);
        var zustand = browser.Zustand;
        await zustand.VerzoegereAntwortAsync(1500);
        await zustand.Aktion("Architekt", "Zurückholen").ClickAsync();
        await Expect(zustand.Statuszeile).ToHaveTextAsync("Architekt (arch) wird zurückgeholt …");

        await zustand.Kuerzelaktion("arch").ClickAsync(new() { Force = true });
        await zustand.Kuerzelaktion("entw").ClickAsync(new() { Force = true });
        await zustand.NeuePerson.ClickAsync(new() { Force = true });
        await browser.Personen.WarteAsync(300);

        await Expect(zustand.Kuerzeldialog).ToBeHiddenAsync();
        await Expect(zustand.Anlegedialog).ToBeHiddenAsync();
        await Expect(zustand.Kuerzelaktion("arch")).ToHaveAttributeAsync("aria-disabled", "true");
        await Expect(zustand.NeuePerson).ToHaveAttributeAsync("aria-disabled", "true");
        await Expect(zustand.Statuszeile).ToHaveTextAsync("Architekt (arch) ist wieder aktiv.", new() { Timeout = 15000 });
        await Expect(zustand.Aktion("Architekt", "Stilllegen")).ToBeFocusedAsync();
        await Expect(zustand.Kuerzelaktion("arch")).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await Expect(zustand.NeuePerson).Not.ToHaveAttributeAsync("aria-disabled", "true");
        Assert.That(zustand.Zustandsanfragen, Is.EqualTo(1));
    }

    [TestCase(false, 1120)]
    [TestCase(true, 1120)]
    [TestCase(false, 320)]
    [TestCase(true, 320)]
    public async Task UX1_Wenn_per_Tastatur_stillgelegt_und_zurueckgeholt_wird_dann_stehen_beide_Ansageregionen_schon_vor_dem_Text_im_Barrierefreiheitsbaum(bool dunkel, int breite)
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.LegeStillAsync(welt.Mi, "arch");
        await using var browser = await welt.ImBrowserAsync(false, dunkel, breite);
        var zustand = browser.Zustand;
        await Expect(zustand.Zeilen.First).ToBeVisibleAsync();
        await Expect(zustand.ListenRegion).ToHaveCountAsync(1);
        await Expect(zustand.ListenRegion).ToHaveTextAsync("");
        await zustand.VerzoegereAntwortAsync(800);

        await zustand.Aktion("Entwickler", "Stilllegen").FocusAsync();
        await zustand.DrueckeAsync("Enter");
        await Expect(zustand.Rueckfrage).ToBeVisibleAsync();
        await Expect(zustand.DialogRegion).ToHaveCountAsync(1);
        await Expect(zustand.DialogRegion).ToHaveTextAsync("");
        await zustand.DrueckeAsync("Tab");
        await Expect(zustand.Stilllegen).ToBeFocusedAsync();
        await zustand.DrueckeAsync("Enter");

        await Expect(zustand.DialogRegion).ToHaveTextAsync("Entwickler (entw) wird stillgelegt …");
        Assert.That(await zustand.FokusBeschreibungAsync(), Is.Not.EqualTo("person-still-sendestatus"), "die Ansage lenkt den Fokus nicht auf die Meldung");
        await Expect(zustand.ListenRegion).ToHaveTextAsync("Entwickler (entw) ist stillgelegt.", new() { Timeout = 15000 });
        await Expect(zustand.ListenRegion).ToHaveCountAsync(1);
        await Expect(zustand.Aktion("Entwickler", "Zurückholen")).ToBeFocusedAsync();

        await zustand.Aktion("Architekt", "Zurückholen").FocusAsync();
        await zustand.DrueckeAsync("Enter");
        await Expect(zustand.ListenRegion).ToHaveTextAsync("Architekt (arch) wird zurückgeholt …");
        Assert.That(await zustand.FokusBeschreibungAsync(), Is.EqualTo("arch:zustand"), "der Fokus bleibt auf der Aktion, nicht auf der Meldung");
        await Expect(zustand.ListenRegion).ToHaveTextAsync("Architekt (arch) ist wieder aktiv.", new() { Timeout = 15000 });
    }

    [TestCase(0, "stillgelegt")]
    [TestCase(500, "zurueckgeholt")]
    public async Task Wenn_die_Antwort_ausbleibt_oder_ein_Serverfehler_kommt_dann_behauptet_die_Seite_keinen_Erfolg_und_bietet_Liste_neu_laden_an(int status, string richtung)
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.LegeStillAsync(welt.Mi, "arch");
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;
        var meldungstext = "Das Stilllegen konnte nicht bestätigt werden. Lade die Liste neu, um den Zustand zu prüfen.";
        if (status == 0)
        {
            await zustand.BrichAbAsync();
            await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();
            await zustand.Stilllegen.ClickAsync();
        }
        else
        {
            meldungstext = "Das Zurückholen konnte nicht bestätigt werden. Lade die Liste neu, um den Zustand zu prüfen.";
            await zustand.BeantworteMitAsync(500, """{"fehler":"server.fehler"}""");
            await zustand.Aktion("Architekt", "Zurückholen").ClickAsync();
        }

        await Expect(zustand.UnbestaetigtText).ToHaveTextAsync(meldungstext);
        await Expect(zustand.ListeNeuLaden).ToBeFocusedAsync();
        await Expect(zustand.Statuszeile).ToHaveTextAsync("");
        await Expect(zustand.Rueckfrage).ToBeHiddenAsync();
        Assert.That(zustand.Zustandsanfragen, Is.EqualTo(1), richtung);

        await zustand.HebeAbfangenAufAsync();
        await zustand.ListeNeuLaden.ClickAsync();
        await Expect(zustand.Unbestaetigt).ToBeHiddenAsync();
        await Expect(browser.Personen.Zeilen.First).ToBeVisibleAsync();
        Assert.That(await zustand.FokusBeschreibungAsync(), Is.EqualTo("personen-titel"), "der Fokus wartet auf der Überschrift, nie auf BODY");
    }

    [Test]
    public async Task O2_Wenn_Name_und_Kuerzel_Markup_tragen_dann_stehen_Zeile_Rueckfrage_und_Statuszeile_nur_als_Text()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.GegebenEinePersonAsync("mk134", Fremdtext, "agent");
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;

        await zustand.Aktion(Fremdtext, "Stilllegen").ClickAsync();
        await Expect(zustand.Titel).ToHaveTextAsync($"{Fremdtext} (mk134) stilllegen?");
        Assert.That(await zustand.ElementeAusServertextAsync(), Is.Zero);
        await zustand.Stilllegen.ClickAsync();

        await Expect(zustand.Statuszeile).ToHaveTextAsync($"{Fremdtext} (mk134) ist stillgelegt.");
        Assert.That(await zustand.ElementeAusServertextAsync(), Is.Zero);
        Assert.That(await zustand.MarkeGesetztAsync(), Is.False);
        var attribute = await browser.Personen.AttributeMitMarkeAsync("__x");
        Assert.That(attribute, Is.Empty);
    }

    [Test]
    public async Task O3_Wenn_die_Liste_ein_Kuerzel_mit_Pfadzeichen_nennt_dann_geht_genau_eine_Anfrage_an_den_kodierten_Pfad()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;
        await browser.Personen.BeantworteListeAsync(200, """
            {"eintraege":[{"kuerzel":"../benutzer/jb","name":"Pfadprobe","art":"agent","mitBenutzer":false,"zustand":"stillgelegt"}],"seite":1,"proSeite":40,"gesamt":1}
            """);
        await browser.Personen.SucheAsync("pfad");
        await Expect(zustand.Zeilen).ToHaveCountAsync(1);
        await zustand.BeantworteMitAsync(403, """{"fehler":"recht.fehlt"}""");

        await zustand.Aktion("Pfadprobe", "Zurückholen").ClickAsync();

        await Expect(zustand.Meldung).ToBeVisibleAsync();
        Assert.That(zustand.Putadressen, Is.EqualTo(new[] { $"{welt.Instanz.Adresse}/api/personen/..%2Fbenutzer%2Fjb/zustand" }));
    }

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    [TestCase(false, 320)]
    public async Task Wenn_die_Seite_hell_dunkel_und_schmal_gezeigt_wird_dann_scrollt_sie_nie_waagerecht_und_Rueckfrage_und_Chip_sind_sichtbar(bool dunkel, int breite)
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await welt.GegebenEinePersonAsync("lang", new string('W', 120), "agent");
        await using var browser = await welt.ImBrowserAsync(true, dunkel, breite);
        var zustand = browser.Zustand;
        await welt.LegeStillAsync(welt.Mi, "arch");
        await browser.NeuLadenAsync();
        await Expect(zustand.Zeilen.First).ToBeVisibleAsync();

        Assert.That(await browser.Personen.ScrolltWaagerechtAsync(), Is.False, "Liste mit Chips und zwei Aktionen");
        await Expect(zustand.StillChipDerZeile("Architekt")).ToBeVisibleAsync();
        await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();
        await Expect(zustand.Rueckfrage).ToBeVisibleAsync();
        Assert.That(await browser.Personen.ScrolltWaagerechtAsync(), Is.False, "mit offener Rückfrage");
        await Expect(zustand.Abbrechen).ToBeInViewportAsync();
        await Expect(zustand.Stilllegen).ToBeInViewportAsync();
    }

    [Test]
    public async Task Wenn_die_Sitzung_endet_oder_die_Seite_verlassen_wird_dann_zeigt_eine_spaete_Antwort_nichts_mehr()
    {
        await using var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        await using var browser = await welt.ImBrowserAsync(false);
        var zustand = browser.Zustand;
        await zustand.VerzoegereAntwortAsync(1500);
        await zustand.Aktion("Entwickler", "Stilllegen").ClickAsync();
        await zustand.Stilllegen.ClickAsync();
        await Expect(zustand.Sendestatus).ToHaveTextAsync("Entwickler (entw) wird stillgelegt …");

        await browser.Personen.OeffneAdresseAsync("#/keys");
        await browser.Personen.WarteAsync(2500);
        await browser.Personen.OeffneAdresseAsync(Personenmaske.Route);

        await Expect(zustand.Zeilen.First).ToBeVisibleAsync();
        await Expect(zustand.Statuszeile).ToHaveTextAsync("");
        await Expect(zustand.Meldung).ToBeHiddenAsync();
        await Expect(zustand.Rueckfrage).ToBeHiddenAsync();
        Assert.That(await welt.ZustandDerPersonAsync("entw"), Does.EndWith("|stillgelegt"), "die Anfrage lief; nur die Anzeige wurde verworfen");
    }

    private static async Task<List<string>> AlleZeilenAsync(PersonZustand welt, bool alsSuperadmin)
    {
        await using var browser = await welt.ImBrowserAsync(alsSuperadmin);
        var zustand = browser.Zustand;
        var zeilen = new List<string>();
        await Expect(zustand.Zeilen).ToHaveCountAsync(40);
        zeilen.AddRange(await zustand.AktionenJeZeileAsync());
        await browser.Personen.BlaettereWeiterAsync();
        await Expect(browser.Personen.Seitenangabe).ToContainTextAsync("Seite 2 von 2");
        await Expect(zustand.Zeilen).ToHaveCountAsync(9);
        zeilen.AddRange(await zustand.AktionenJeZeileAsync());
        return zeilen;
    }
}

using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Vorlieben;
using KanbanE.AcceptanceTests.Treiber;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static KanbanE.AcceptanceTests.Testsprache.Vorlieben.ThemaImBrowser;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0038 B0973 (R00099 US-1 bis US-4): der Testfall „Thema in anderem Browser“ und seine Nachbarn über die Oberfläche (Kontomenü → Anzeige).
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class ThemaImAnderenBrowserTests
{
    [Test]
    public async Task Wenn_mi_in_Browser_A_Dunkel_waehlt_dann_erscheint_kanbanE_in_Browser_B_dunkel_und_jb_sieht_in_C_System()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        Assert.That(await a.DataThemeAsync(), Is.Null, "ohne Wahl gilt System");
        await a.OeffneAnzeigeAsync();
        Assert.That(await a.GewaehltesThemaAsync(), Is.EqualTo("system"));

        await a.WaehleThemaAsync("dunkel");
        Assert.That(await a.DataThemeAsync(), Is.EqualTo("dark"), "die Wahl wirkt sofort");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");

        await using var b = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        Assert.That(await b.DataThemeAsync(), Is.EqualTo("dark"), "B: dunkel nach der Anmeldung");
        await b.OeffneAnzeigeAsync();
        Assert.That(await b.GewaehltesThemaAsync(), Is.EqualTo("dunkel"));
        Assert.That(await b.NameDerGewaehltenWahlAsync(), Is.EqualTo("Dunkel gewählt"), "ohne Farbe erkennbar, im zugänglichen Namen");
        Assert.That(await b.NameDerNichtGewaehltenWahlAsync("hell"), Is.EqualTo("Hell"));
        Assert.That(await b.SpiegelAsync(), Is.EqualTo("{\"thema\":\"dunkel\"}"));
        Assert.That(await b.SpeicherschluesselAsync(), Is.EqualTo(new[] { "kanbanE.anzeige" }), "K4/I12: kein weiterer Speicher, kein Name im Gerät");

        await using var c = await NeuerBrowserAngemeldetAsync(instanz, "jb", PasswortVonJb);
        Assert.That(await c.DataThemeAsync(), Is.Null, "jb behält System");
        await c.OeffneAnzeigeAsync();
        Assert.That(await c.GewaehltesThemaAsync(), Is.EqualTo("system"));
    }

    [Test]
    public async Task Wenn_mi_in_A_Hell_waehlt_und_B_neu_laedt_dann_erscheint_B_hell_nicht_live()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await using var b = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("dunkel");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");
        Assert.That(await b.DataThemeAsync(), Is.Null, "eine offene Sicht übernimmt die Wahl nicht live");

        await b.NeuLadenAsync();

        Assert.That(await b.DataThemeAsync(), Is.EqualTo("dark"));
    }

    [Test]
    public async Task Wenn_mi_System_gewaehlt_hat_dann_folgt_kanbanE_dem_System_in_beide_Richtungen_ohne_Neuladen()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("dunkel");
        await a.WaehleThemaAsync("system");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "system");
        var anfragen = a.Leseanfragen;

        await a.EmuliereFarbschemaAsync(ColorScheme.Dark);
        Assert.That(await a.Farbschemaderseite(), Is.EqualTo("dark"));
        await a.EmuliereFarbschemaAsync(ColorScheme.Light);
        Assert.That(await a.Farbschemaderseite(), Is.EqualTo("light"));
        await a.EmuliereFarbschemaAsync(ColorScheme.Dark);
        Assert.That(await a.Farbschemaderseite(), Is.EqualTo("dark"));

        Assert.That(await a.DataThemeAsync(), Is.Null, "System setzt kein Attribut, das Medium entscheidet");
        Assert.That(a.Leseanfragen, Is.EqualTo(anfragen), "ohne Neuladen und ohne Anfrage");
    }

    [Test]
    public async Task Wenn_das_Geraet_Hell_zeigte_und_das_Konto_Dunkel_sagt_dann_gilt_nach_der_Anmeldung_Dunkel()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("dunkel");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");

        await using var b = await NeuerBrowserAsync(instanz);
        await b.SetzeSpiegelRohAsync("{\"thema\":\"hell\"}");
        await b.NeuLadenAsync();
        Assert.That(await b.DataThemeAsync(), Is.EqualTo("light"), "vor der Anmeldung zeigt der Spiegel Hell");
        await b.MeldeAnAsync("mi", AnmeldenUndAbmelden.PasswortVonMi);

        Assert.That(await b.DataThemeAsync(), Is.EqualTo("dark"), "das Konto gewinnt");
        Assert.That(await b.SpiegelAsync(), Is.EqualTo("{\"thema\":\"dunkel\"}"));
    }

    [Test]
    public async Task Nach_dem_Abmelden_steht_die_Anmeldeseite_dunkel_und_ein_Browser_ohne_Spiegel_zeigt_System()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("dunkel");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");

        await a.MeldeAbAsync();
        Assert.That(await a.DataThemeAsync(), Is.EqualTo("dark"));
        await a.NeuLadenAsync();
        Assert.That(await a.DataThemeAsync(), Is.EqualTo("dark"), "auch nach dem Neuladen der Anmeldeseite");

        await using var d = await NeuerBrowserAsync(instanz);
        Assert.That(await d.DataThemeAsync(), Is.Null, "nie jemand angemeldet: nach der Systemeinstellung");

        await a.MeldeAnAsync("jb", PasswortVonJb);
        Assert.That(await a.DataThemeAsync(), Is.Null, "B8: jb ohne Wahl, der Server gewinnt; die Wahl von mi steht nirgends");
        Assert.That(await a.SpiegelAsync(), Is.EqualTo("{\"thema\":\"system\"}"));
    }

    [Test]
    public async Task Neuladen_mit_Dunkel_bei_vierfacher_Drosselung_setzt_das_Thema_vor_dem_ersten_Zug()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("dunkel");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");

        await using var neu = await instanz.Instanz.StarteAnmeldeseiteAsync();
        await neu.SpieleInitScriptAsync(ErstzugMessung);
        await neu.SchalteDrosselungAsync(4);
        await neu.OeffneAsync("/");
        await neu.SetzeSpiegelRohAsync("{\"thema\":\"dunkel\"}");
        await neu.NeuLadenAsync();

        var zug = await neu.LiesZugAsync();
        Assert.That(zug.ThemaUm, Is.Not.Null, "das Thema war gesetzt");
        Assert.That(zug.ErsterZug, Is.Not.Null, "der erste Zug wurde gezeichnet");
        Assert.That(zug.ThemaUm, Is.LessThanOrEqualTo(zug.ErsterZug), "das Thema stand schon vor dem ersten gezeichneten Zug");
    }

    [TestCase(503), TestCase(0)]
    public async Task Scheitert_das_Sichern_dann_kehrt_die_Anzeige_zurueck_und_nennt_Nicht_gespeichert_ohne_Fremdtext(int status)
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("hell");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "hell");
        await a.LasseSicherungScheiternAsync(status, 700);

        await a.WaehleThemaAsync("dunkel");

        Assert.That(await a.DataThemeAsync(), Is.EqualTo("dark"), "sofort dunkel");
        Assert.That(await a.StatusDerFlaecheAsync(), Is.EqualTo("Thema wird gespeichert …"));
        await Assertions.Expect(a.MeldungLocator).ToBeVisibleAsync();
        Assert.That(await a.DataThemeAsync(), Is.EqualTo("light"), "wieder Hell");
        Assert.That(await a.GewaehltesThemaAsync(), Is.EqualTo("hell"));
        Assert.That(await a.MeldungstextAsync(), Is.EqualTo("Nicht gespeichert\nDas bisherige Thema ist wieder aktiv."));
        Assert.That(await a.FremdeMarkeAsync(), Is.Null, "kein Servertext im Dokument");
        Assert.That(await a.SpiegelAsync(), Is.EqualTo("{\"thema\":\"hell\"}"));
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "hell");
    }

    [Test]
    public async Task Wahl_Dunkel_und_gleich_danach_System_bleibt_System_auch_wenn_nur_die_erste_Sicherung_scheitert()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("hell");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "hell");
        await a.LasseNurDieErsteSicherungVerzoegertScheiternAsync(900);

        await a.WaehleThemaAsync("dunkel");
        await a.WaehleThemaAsync("system");
        await a.WarteAufAbgeschlosseneVorliebenanfragenAsync(2);
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "system");

        Assert.That(await a.GewaehltesThemaAsync(), Is.EqualTo("system"));
        Assert.That(await a.DataThemeAsync(), Is.Null, "keine Rücknahme auf Hell nach dem späten Fehlschlag");
        Assert.That(await a.MeldungImPanelIstSichtbarAsync(), Is.False);
        Assert.That(await a.StreifenIstSichtbarAsync(), Is.False);
    }

    [Test]
    public async Task Wahl_Dunkel_und_gleich_danach_System_bei_angehaltener_erster_Anfrage_endet_in_Anzeige_Spiegel_Datenbank_und_neuer_Sitzung_bei_System()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("hell");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "hell");
        await a.HalteErsteSicherungAnAsync();

        await a.WaehleThemaAsync("dunkel");
        await a.WarteAufErsteSicherungAmTorAsync();
        await a.WaehleThemaAsync("system");
        a.GibErsteSicherungFrei();
        await Assertions.Expect(a.AnsageRegion).ToHaveTextAsync("");

        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "system");
        Assert.That(await a.GewaehltesThemaAsync(), Is.EqualTo("system"));
        Assert.That(await a.DataThemeAsync(), Is.Null);
        Assert.That(await a.SpiegelAsync(), Is.EqualTo("{\"thema\":\"system\"}"));
        Assert.That(await a.MeldungImPanelIstSichtbarAsync(), Is.False);
        await using var b = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        Assert.That(await b.DataThemeAsync(), Is.Null, "die frische Sitzung liest System");
        await b.OeffneAnzeigeAsync();
        Assert.That(await b.GewaehltesThemaAsync(), Is.EqualTo("system"));
    }

    [Test]
    public async Task Scheitert_nur_die_juengste_Sicherung_dann_bleiben_Anzeige_Spiegel_Datenbank_und_neue_Sitzung_bei_Dunkel_und_Nicht_gespeichert_steht_da()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("hell");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "hell");
        await a.HalteErsteSicherungAnAsync(statusDerZweiten: 503);

        await a.WaehleThemaAsync("dunkel");
        await a.WarteAufErsteSicherungAmTorAsync();
        await a.WaehleThemaAsync("system");
        a.GibErsteSicherungFrei();

        await Assertions.Expect(a.MeldungLocator).ToBeVisibleAsync();
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");
        Assert.That(await a.GewaehltesThemaAsync(), Is.EqualTo("dunkel"));
        Assert.That(await a.DataThemeAsync(), Is.EqualTo("dark"));
        Assert.That(await a.SpiegelAsync(), Is.EqualTo("{\"thema\":\"dunkel\"}"));
        Assert.That(await a.MeldungstextAsync(), Is.EqualTo("Nicht gespeichert\nDas bisherige Thema ist wieder aktiv."));
        await using var b = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        Assert.That(await b.DataThemeAsync(), Is.EqualTo("dark"), "die frische Sitzung liest Dunkel");
    }

    // Nacharbeit 2 I0163 (Code-Review Muss): mi wählt Dunkel und gleich System, die Antwort der ersten Anfrage ist zurückgehalten (sie hat den Server erreicht),
    // die zweite Wahl wartet. mi meldet sich ab, jb meldet sich im selben Browser an und behält Hell. Danach trifft die alte Antwort ein.
    // Das Tor hält die Antwort, nicht die Anfrage: die erste Anfrage trägt so sicher das Cookie von mi.
    [TestCase(null), TestCase(401)]
    public async Task Wartende_Wahl_von_mi_geht_nach_dem_Kontowechsel_nie_an_jb_und_die_alte_Antwort_aendert_dessen_Hell_nicht(int? statusDerAltenAntwort)
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using (var vorbereitung = await NeuerBrowserAngemeldetAsync(instanz, "jb", PasswortVonJb))
        {
            await vorbereitung.OeffneAnzeigeAsync();
            await vorbereitung.WaehleThemaAsync("hell");
            await WarteAufThemaInDerDatenbankAsync(instanz, "jb", "hell");
        }

        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await a.WaehleThemaAsync("hell");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "hell");
        await a.ZaehleSicherungenImBrowserAsync();
        await a.HalteAntwortDerErstenSicherungAnAsync(statusDerAltenAntwort);
        await a.WaehleThemaAsync("dunkel");
        await a.WarteAufErsteSicherungAmTorAsync();
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");
        await a.WaehleThemaAsync("system");
        Assert.That(await a.GestarteteSicherungenImBrowserAsync(), Is.EqualTo(1), "die zweite Wahl wartet hinter der ersten");

        await a.MeldeAbAsync();
        await a.MeldeAnAsync("jb", PasswortVonJb);
        Assert.That(await a.DataThemeAsync(), Is.EqualTo("light"), "jb beginnt bei seinem Hell");
        a.GibErsteSicherungFrei();
        await a.WarteAufBeendeteSicherungenImBrowserAsync(1);

        Assert.That(await a.GestarteteSicherungenImBrowserAsync(), Is.EqualTo(1), "kein alter Auftrag geht an die neue Sitzung");
        await WarteAufThemaInDerDatenbankAsync(instanz, "jb", "hell");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");
        Assert.That(await a.DataThemeAsync(), Is.EqualTo("light"), "Anzeige von jb");
        Assert.That(await a.SpiegelAsync(), Is.EqualTo("{\"thema\":\"hell\"}"), "Spiegel von jb");
        await a.OeffneAnzeigeAsync();
        Assert.That(await a.GewaehltesThemaAsync(), Is.EqualTo("hell"));
        Assert.That(await a.MeldungImPanelIstSichtbarAsync(), Is.False, "keine Rücknahme-Meldung der alten Sitzung");
        await using var frisch = await NeuerBrowserAngemeldetAsync(instanz, "jb", PasswortVonJb);
        Assert.That(await frisch.DataThemeAsync(), Is.EqualTo("light"), "die frische Sitzung von jb liest Hell");
    }

    [Test]
    public async Task Die_Ansagen_kommen_aus_Live_Regionen_der_Flaeche_Status_von_Anfang_an_da_Alarm_erst_beim_Fehlschlag()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.OeffneAnzeigeAsync();
        await Assertions.Expect(a.AnsageRegion).ToHaveTextAsync("");
        Assert.That(await a.AlarmRegion.CountAsync(), Is.Zero, "kein Alarm ohne Fehlschlag");
        await a.LasseSicherungScheiternAsync(503, 600);

        await a.WaehleThemaAsync("dunkel");

        await Assertions.Expect(a.AnsageRegion).ToHaveTextAsync("Thema wird gespeichert …");
        await Assertions.Expect(a.AlarmRegion).ToHaveTextAsync(new Regex("^Nicht gespeichert\\s*Das bisherige Thema ist wieder aktiv\\.$"));
        await Assertions.Expect(a.AnsageRegion).ToHaveTextAsync("");
        Assert.That(await a.FokusAsync(), Is.EqualTo("anzeige-thema:system"), "der Fokus bleibt in der Gruppe auf dem wieder gewählten Wert, nie in der Meldung");
    }

    [TestCase(1280), TestCase(320)]
    public async Task Das_Kontomenue_bietet_Anzeige_per_Tastatur_die_Wahl_wirkt_und_Esc_gibt_den_Fokus_an_den_Kontoknopf_zurueck(int breite)
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var a = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await a.SetzeBreiteAsync(breite);

        await a.OeffneAnzeigeMitTastaturAsync();
        Assert.That(await a.FokusAsync(), Is.EqualTo("anzeige-thema:system"), "Fokus auf den gewählten Radioknopf");
        await a.WaehleThemaMitPfeiltasteAsync("ArrowDown");
        Assert.That(await a.GewaehltesThemaAsync(), Is.EqualTo("hell"));
        Assert.That(await a.DataThemeAsync(), Is.EqualTo("light"), "wirkt sofort, auch per Tastatur");
        await a.WaehleThemaMitPfeiltasteAsync("ArrowDown");
        Assert.That(await a.NameDerGewaehltenWahlAsync(), Is.EqualTo("Dunkel gewählt"));
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");

        await a.SchliesseAnzeigeMitEscAsync();

        Assert.That(await a.PanelIstSichtbarAsync(), Is.False);
        Assert.That(await a.FokusAsync(), Is.EqualTo("kontoknopf"), "Esc: Fokus am Kontoknopf, nie auf BODY");
        await a.OeffneAnzeigeAsync();
        await a.KlickeAnzeigeSchliessenAsync();
        Assert.That(await a.FokusAsync(), Is.EqualTo("kontoknopf"), "Schließen: ebenso");
    }
}

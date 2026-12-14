using KanbanE.AcceptanceTests.Testsprache.Sitzungsende;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Sitzungsende;

// R00141 / I0255 (Karte #301): Browser-E2E, weil DOM-Sicherheit Browser-Eigenes ist (Regel „Interactor je Interaction, E2E nur für den Hot Path“). Die Testsprache und der
// Abtaster stehen in Testsprache/Sitzungsende und Treiber/Sitzungsscan.cs; die Fälle nennen nur Fachwörter.
[TestFixture]
[Category("Akzeptanz")]
public sealed partial class SitzungsendeImBrowserTests
{
    // 4 Auslöser × 2 Infostände = 8 Fälle (R00141, Abtastung).
    public static IEnumerable<TestCaseData> AchtFaelle()
    {
        foreach (var ausloeser in Enum.GetValues<Sitzungsausloeser>())
        {
            foreach (var infoOffen in new[] { true, false })
            {
                yield return new TestCaseData(ausloeser, infoOffen).SetName($"Sitzungsende_{ausloeser}_Info{(infoOffen ? "Offen" : "Zu")}_verwirft_alle_Boardinhalte");
            }
        }
    }

    [TestCaseSource(nameof(AchtFaelle))]
    public async Task Wenn_die_Sitzung_von_mi_endet_dann_findet_der_Scan_von_der_Anmeldeseite_bis_zum_Umschalter_von_jb_nichts_von_Personal(Sitzungsausloeser ausloeser, bool infoOffen)
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen);
        var vorDemEnde = await probe.StandVorDemEndeAsync();
        Assert.That(vorDemEnde.OffeneStroeme, Is.GreaterThanOrEqualTo(1), "Positivkontrolle: vor dem Ende ist mindestens ein Strom offen");

        await probe.LoeseAusAsync(ausloeser);
        await probe.WarteAufDieAnmeldeseiteAsync();

        var befunde = new List<string>();
        befunde.AddRange(await probe.BefundeAnDerAnmeldeseiteAsync("Anmeldeseite"));
        befunde.AddRange(await probe.BefundeZuStroemenUndTimernAsync("Anmeldeseite"));
        await Task.Delay(4000);
        befunde.AddRange(await probe.BefundeZuStroemenUndTimernAsync("4 s nach dem Ende"));
        if (await probe.ErzeugteStroemeSeitDemEndeAsync() != 0)
        {
            befunde.Add("4 s nach dem Ende: neue EventSource erzeugt");
        }

        await probe.HebeAbfangenAufAsync();
        await probe.MeldeJbAnAsync();
        await probe.ErreicheEntwicklungAsync();
        befunde.AddRange(await probe.BefundeAmGeladenenStandAsync("jb angemeldet"));
        await probe.OeffneUmschalterAlsJbAsync();
        befunde.AddRange(await probe.BefundeAmGeladenenStandAsync("Umschalter von jb geöffnet"));
        await probe.OeffneDasHauptmenuAlsJbAsync();
        befunde.AddRange(await probe.BefundeAmGeladenenStandAsync("Hauptmenü von jb geöffnet"));

        Assert.That(string.Join(Environment.NewLine, befunde), Is.Empty);
        Assert.That(probe.Mi.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_das_Abmelden_mit_401_antwortet_dann_ist_es_ein_Sitzungsende_mit_Ablaufmeldung_und_ohne_Reste()
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen: true);
        await probe.SchliesseDasAufgabenfensterMitDemEntwurfAsync();
        await probe.Seite.Context.RouteAsync("**/api/sitzung", route => route.Request.Method == "DELETE"
            ? route.FulfillAsync(new() { Status = 401, ContentType = "application/json", Body = """{"fehler":"anmeldung.erforderlich"}""" })
            : route.ContinueAsync());

        await probe.Mi.KlickeAbmeldenAsync();
        await probe.WarteAufDieAnmeldeseiteAsync();

        await Expect(probe.Seite.GetByText("Deine Sitzung ist abgelaufen.").Locator("visible=true").First).ToBeVisibleAsync();
        Assert.That(await probe.SichtbarerTextAsync(), Does.Not.Contain("Abmelden hat nicht geklappt"));
        Assert.That(string.Join(Environment.NewLine, await probe.BefundeAnDerAnmeldeseiteAsync("Abmelden mit 401")), Is.Empty);
    }

    [TestCase(Ausfall.Serverfehler)]
    [TestCase(Ausfall.Netzfehler)]
    public async Task Wenn_das_Abmelden_mit_5xx_oder_Netzfehler_endet_dann_bleibt_Personal_stehen_und_erst_ein_Abmelden_mit_204_verwirft(Ausfall ausfall)
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen: true);
        await probe.SchliesseDasAufgabenfensterMitDemEntwurfAsync();
        await probe.Mi.LasseAbmeldenScheiternAsync(ausfall);

        await probe.Mi.KlickeAbmeldenAsync();
        await probe.Mi.WarteAufAbgemeldetAsync();

        Assert.That(await probe.Mi.ZustandAsync(), Is.EqualTo("abmelden-fehlgeschlagen"));
        Assert.That(await probe.SichtbarerTextAsync(), Does.Contain("Abmelden hat nicht geklappt"));
        Assert.That(await probe.SichtbarerTextAsync(), Does.Contain("zqx7personal Aufgabe"), "Personal bleibt unverändert stehen");
        await probe.Mi.HebeAbfangenAufAsync();
        await probe.Seite.Context.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });

        await probe.Mi.KlickeErneutVersuchenAsync();
        await probe.WarteAufDieAnmeldeseiteAsync();
        Assert.That(string.Join(Environment.NewLine, await probe.BefundeAnDerAnmeldeseiteAsync("zweites Abmelden")), Is.Empty);
    }

    public static IEnumerable<TestCaseData> VierSpaetantworten()
    {
        foreach (var lesung in Enum.GetValues<Spaetlesung>())
        {
            foreach (var freigabe in Enum.GetValues<Freigabe>())
            {
                yield return new TestCaseData(lesung, freigabe).SetName($"Spaetantwort_{lesung}_{freigabe}_zeichnet_nichts");
            }
        }
    }

    [TestCaseSource(nameof(VierSpaetantworten))]
    public async Task Wenn_eine_Antwort_aus_der_Sitzung_von_mi_nach_dem_Ende_eintrifft_dann_zeichnet_sie_nichts_und_es_erscheint_keine_Fehlermeldung(Spaetlesung lesung, Freigabe freigabe)
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen: true);
        await probe.SchliesseDasAufgabenfensterMitDemEntwurfAsync();
        var spaetantwort = await probe.HalteEineLesungZurueckAsync(lesung);

        await probe.Mi.KlickeAbmeldenAsync();
        await probe.WarteAufDieAnmeldeseiteAsync();
        if (freigabe == Freigabe.ZwischenEndeUndAnmeldung)
        {
            await spaetantwort.GibFreiAsync();
        }

        await probe.MeldeJbAnAsync();
        if (freigabe == Freigabe.NachDerAnmeldung)
        {
            await spaetantwort.GibFreiAsync();
        }

        await probe.ErreicheEntwicklungAsync();
        await Task.Delay(1500);
        var befunde = new List<string>();
        befunde.AddRange(await probe.BefundeAmGeladenenStandAsync("nach der Spätantwort"));
        await probe.OeffneUmschalterAlsJbAsync();
        befunde.AddRange(await probe.BefundeAmGeladenenStandAsync("Umschalter von jb geöffnet"));
        await probe.OeffneDasHauptmenuAlsJbAsync();
        befunde.AddRange(await probe.BefundeAmGeladenenStandAsync("Hauptmenü von jb geöffnet"));
        Assert.That(string.Join(Environment.NewLine, befunde), Is.Empty);
        Assert.That(spaetantwort.GehalteneAnfragen, Is.GreaterThan(0));
        Assert.That(await probe.SichtbarerTextAsync(), Does.Not.Contain("nicht geklappt").And.Not.Contain("konnte nicht geladen werden"), "keine Fehlermeldung durch die Spätantwort");
    }

    [Test]
    public async Task Wenn_jb_nach_dem_Ende_von_mi_Zurueck_waehlt_dann_findet_der_Scan_nichts_von_Personal()
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen: true);
        await probe.LoeseAusAsync(Sitzungsausloeser.AbmeldenVomBoard);
        await probe.WarteAufDieAnmeldeseiteAsync();
        await probe.MeldeJbAnAsync();
        await probe.ErreicheEntwicklungAsync();

        await probe.Mi.ZurueckAsync();
        await Task.Delay(800);

        Assert.That(string.Join(Environment.NewLine, await probe.BefundeAmGeladenenStandAsync("nach Zurück")), Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_sich_nach_dem_Ende_wieder_anmeldet_dann_kehrt_sie_zu_Personal_zurueck_mit_neu_geladenen_Inhalten_und_dem_Thema_der_Anzeige()
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen: true);
        await probe.LoeseAusAsync(Sitzungsausloeser.AbmeldenVomBoard);
        await probe.WarteAufDieAnmeldeseiteAsync();

        await probe.MeldeMiWiederAnAsync();

        await Expect(probe.Seite.Locator("#bahnen a.karte-link").Filter(new() { HasText = "zqx7personal Aufgabe" })).ToBeVisibleAsync();
        Assert.That(probe.Seite.Url, Does.Contain("/#/board/zqx7personal"));
        await Expect(probe.Seite.GetByRole(AriaRole.Region, new() { Name = "Info", Exact = true })).ToBeHiddenAsync();
    }
}

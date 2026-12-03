using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelBrowserTests
{
    [Test]
    public async Task R4_Wenn_Anwendungen_Personen_und_Benutzer_den_Dialog_oeffnen_dann_sendet_jede_Ansicht_nur_an_ihren_Weg()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.LegeGleichlautendenBenutzerAnAsync("kx", "Person zum Kürzel");
        var anwendung = KanbanD with { Kuerzel = "kx" };
        await register.TrageEinAsync(anwendung);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Kuerzel.PruefeWechselwegDerAnwendungAsync(anwendung.Name, "kx", "ka");
        await browser.Personen.OeffneUeberKontomenueAsync();
        await browser.Kuerzel.PruefeWechselwegDerPersonAsync("Person zum Kürzel", "kx", "kb");
        await browser.Benutzer.OeffneUeberKontoUndNavigationAsync();
        await browser.Kuerzel.PruefeWechselwegDesBenutzersAsync("kb", "kc");

        await register.ErwarteRegisterAsync(anwendung with { Kuerzel = "ka" });
    }

    [TestCase("Name mit <em>Daten</em>")]
    [TestCase("יישום")]
    public async Task O2_Wenn_ein_Name_Fremdtext_enthaelt_dann_bleibt_er_im_Dialog_und_im_Erfolg_ein_isolierter_Text(string name)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        var anwendung = KanbanD with { Name = name };
        await register.TrageEinAsync(anwendung);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.PruefeFremdtextBeimKuerzelwechselAsync(anwendung, "kx");

        await register.ErwarteRegisterAsync(anwendung with { Kuerzel = "kx" });
    }

    [Test]
    public async Task N7_Wenn_sich_die_Eingabe_nach_Bestaetigung_aendert_dann_gilt_die_Bestaetigung_nicht_mehr()
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await using var browser = await register.MeldeImBrowserAnAsync(false, 1120);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.WechsleErstNachNeuerBestaetigungAsync(KanbanD, "kx", "ky");

        await register.ErwarteRegisterAsync(KanbanD with { Kuerzel = "ky" });
    }

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    [TestCase(false, 320)]
    public async Task Wenn_die_Folgen_angezeigt_werden_dann_schreibt_nur_Bestaetigen_und_der_Fokus_folgt_dem_Kuerzel(bool dunkel, int breite)
    {
        await using var register = await GegebenEingerichteteInstanzAsync();
        await register.TrageEinAsync(KanbanD);
        await register.TrageEinAsync(Gitreview);
        await using var browser = await register.MeldeImBrowserAnAsync(dunkel, breite);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Anwendungen.ErwarteKuerzelaktionenAsync(KanbanD, Gitreview);
        await browser.Anwendungen.PruefeFolgenUndBrichAbAsync(KanbanD, "kx");
        await register.ErwarteRegisterAsync(Gitreview, KanbanD);
        await browser.Anwendungen.BestaetigeKuerzelwechselAsync(KanbanD, "kx");

        await register.ErwarteRegisterAsync(Gitreview, KanbanD with { Kuerzel = "kx" });
    }
}

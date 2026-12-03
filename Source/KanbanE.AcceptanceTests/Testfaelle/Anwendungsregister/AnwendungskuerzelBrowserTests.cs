using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Registerpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelBrowserTests
{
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

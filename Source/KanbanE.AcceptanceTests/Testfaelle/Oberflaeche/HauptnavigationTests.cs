using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture, Category("Browser"), Category("Akzeptanz")]
public sealed class HauptnavigationTests
{
    [TestCase("superadmin", true)]
    [TestCase("mi", true)]
    [TestCase("tk", false)]
    [TestCase("jb", false)]
    [TestCase("jk", false)]
    public async Task Wenn_die_Rolle_wechselt_dann_stimmen_Menue_Hilfe_und_alle_dreizehn_Kuerzel(string person, bool verwaltet)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("tk", "bearbeiten");
        await welt.GegebenHatAsync("jb", "eingeladen");
        await using var seite = await welt.MeldeImBrowserAnAsync(person);
        var kenntBoard = person != "jk";
        if (kenntBoard) await seite.ZeigeEntwicklungFuerNavigationAsync();

        await seite.PruefeSeitenkuerzelAsync(verwaltet, kenntBoard);
        if (kenntBoard) await seite.ZeigeEntwicklungFuerNavigationAsync();
        await seite.PruefeHauptmenueAsync(verwaltet, kenntBoard);
    }

    [TestCase("Menü")]
    [TestCase("Kürzel")]
    public async Task Wenn_das_Recht_nach_dem_Lesen_entfaellt_dann_sperrt_die_Einrichtung(string weg)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("ab", "administrator");
        await using var seite = await welt.MeldeImBrowserAnAsync("ab");
        await seite.ZeigeEntwicklungFuerNavigationAsync();
        await seite.BereiteEinrichtenVorAsync(weg);
        await welt.GegebenHatAsync("ab", "bearbeiten");
        await seite.PruefeGesperrtesEinrichtenAsync(weg);
    }
}

using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture, Category("Browser"), Category("Akzeptanz")]
public sealed class HauptnavigationTests
{
    [Test]
    public async Task Wenn_die_Sitzung_fehlt_oder_das_Passwort_gewechselt_werden_muss_dann_bleiben_die_Kuerzel_gesperrt()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync();
        await seite.OeffneAsync("/");
        await seite.WarteAufAnmeldeseiteAsync();
        await seite.PruefeGesperrteNavigationAsync();
        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/board/entwicklung");
        await seite.PruefePflichtseiteAsync(VergebenesPasswort.Jb);
        await seite.PruefeGesperrteNavigationAsync();
    }

    [Test]
    public async Task Wenn_das_Aufgabenfenster_offen_ist_dann_bleiben_Seite_und_Fenster_stehen()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await welt.GegebenMiImBrowserAsync();
        await seite.Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await seite.PruefeUnwirksameKuerzelAsync();
        await seite.Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
    }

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

    [Test]
    public async Task Wenn_kein_Umschalter_sichtbar_ist_dann_tut_b_nichts_und_die_uebrigen_Kuerzel_wirken()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("superadmin");
        await seite.PruefeBOhneUmschalterAufInstanzseitenAsync(new[]
        {
            "#/instanz/signale", "#/instanz/ablage", "#/instanz/klassen", "#/instanz/anwendungen",
            "#/instanz/git-remotes", "#/instanz/transkripte", "#/instanz/nummernkreise"
        });
    }

    [TestCase("allgemein")]
    [TestCase("rechte")]
    [TestCase("spalten")]
    [TestCase("klassen")]
    [TestCase("anwendungen")]
    [TestCase("berichte")]
    [TestCase("termine")]
    [TestCase("transkripte")]
    public async Task Wenn_eine_Einrichtungsseite_neu_geladen_wird_dann_bleibt_Einrichten_in_Menue_und_Kuerzel(string einrichtungsseite)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi");
        await seite.PruefeEinrichtenNachNeuladenAsync(einrichtungsseite);
    }

    [Test]
    public async Task Wenn_ein_Nichtverwalter_die_Rechteseite_neu_laedt_dann_wird_Einrichten_nicht_angeboten()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("tk", "bearbeiten");
        await using var seite = await welt.MeldeImBrowserAnAsync("tk");
        await seite.PruefeKeinEinrichtenNachNeuladenDerRechteseiteAsync();
    }
}

using KanbanE.AcceptanceTests.Testsprache.Personen;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// B0827 (R00085 K7; Angriffsmatrix I0199 G50–G54): die Bestätigung gilt der gewarnten Person. Der Stand der Warnung wird per Route
// umgeschrieben, die Abweisung kommt vom echten Server. Browser-Eigenes: Wortlaut, Fokus, nur „Liste neu laden“, genau ein Wechsel.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KuerzelBindungImBrowserTests
{
    private const string PersonenSatz = "Unter diesem Kürzel gibt es jetzt eine andere Person. Lade die Liste neu, bevor du ein Kürzel änderst.";
    private const string AllgemeineAbweisung = "Die Änderung konnte nicht bestätigt werden. Lade die Liste neu, bevor du es erneut versuchst.";
    private const string Fremdtext = "<img src=x onerror=\"window.__x=1\">";

    [Test]
    public async Task G50_Wenn_die_Warnung_den_Stand_einer_anderen_Person_traegt_dann_sagt_die_Seite_Personen_es_in_Worten_und_sendet_genau_einen_Wechsel()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", Fremdtext);
        await welt.GegebenEinAgentAsync(welt.Superadmin, "entw", "Entwickler");
        var standEntw = await welt.StandDerFolgenAsync("entw", "entw2");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();
        await dialog.SchreibeStandDerWarnungUmAsync(standEntw);

        await dialog.Zeilenaktion(Fremdtext).ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync(PersonenSatz);
        await Expect(dialog.Dialogmeldung).ToBeFocusedAsync();
        await Expect(dialog.ListeNeuLaden).ToBeEnabledAsync();
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        await Expect(dialog.FolgenPruefen).ToBeHiddenAsync();
        await dialog.NeuesKuerzel.PressAsync("Enter");
        await dialog.Dialogmeldung.PressAsync("Enter");
        Assert.That((dialog.Pruefanfragen, dialog.Wechselanfragen), Is.EqualTo((1, 1)), "weder Enter im Feld noch Enter in der Meldung sendet etwas");
        Assert.That(dialog.StandDerLetztenBestaetigung, Is.EqualTo(standEntw), "der Wechsel trägt den Stand aus der Warnung");
        Assert.That(await dialog.FremdtextAusgefuehrtAsync(), Is.Null, "der Name der Person wird nie als HTML gelesen");
        await dialog.ListeNeuLaden.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(dialog.ZeilenaktionDerPerson("pk")).ToBeVisibleAsync();
        Assert.That(await welt.PersonenMitKuerzelAsync("pk"), Has.Count.EqualTo(1), "pk heißt weiter pk");
    }

    [Test]
    public async Task G50_Kontrolle_Wenn_die_Warnung_den_eigenen_Stand_traegt_dann_gelingt_derselbe_Ablauf_mit_dem_Stand_der_Person()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        var standPk = await welt.StandDerFolgenAsync("pk", "pko");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();

        await dialog.Zeilenaktion("Prüfagent").ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(browser.Personen.Status).ToHaveTextAsync("„Prüfagent“ heißt jetzt pko.");
        Assert.That(dialog.StandDerLetztenBestaetigung, Is.EqualTo(standPk));
        Assert.That(dialog.Wechselanfragen, Is.EqualTo(1));
    }

    [Test]
    public async Task G51_Wenn_die_Warnung_in_der_Benutzerverwaltung_den_Stand_einer_anderen_Person_traegt_dann_ist_die_Meldung_dieselbe()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        var standMi = await welt.StandDerFolgenAsync("mi", "mix");
        await using var browser = await welt.ImBrowserAsync(true);
        var benutzer = browser.Benutzer;
        var dialog = browser.Kuerzel;
        await benutzer.OeffneUeberKontoUndNavigationAsync();
        await dialog.SchreibeStandDerWarnungUmAsync(standMi);

        await benutzer.ZeileVon("jb").Locator("button[data-aktion=kuerzel]").ClickAsync();
        await dialog.PruefeFolgenAsync("jbx");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync(PersonenSatz);
        await Expect(dialog.Dialogmeldung).ToBeFocusedAsync();
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        Assert.That((dialog.Pruefanfragen, dialog.Wechselanfragen), Is.EqualTo((1, 1)));
        Assert.That(dialog.StandDerLetztenBestaetigung, Is.EqualTo(standMi));
        await dialog.ListeNeuLaden.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(benutzer.ZeileVon("jb")).ToBeVisibleAsync();
        Assert.That(await welt.PersonenMitKuerzelAsync("jb"), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task G53_Wenn_nacheinander_zwei_Dialoge_und_eine_geaenderte_Eingabe_kommen_dann_traegt_der_Wechsel_nur_den_Stand_seiner_Warnung()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await welt.GegebenEinAgentAsync(welt.Superadmin, "entw", "Entwickler");
        var standEntw = await welt.StandDerFolgenAsync("entw", "entw2");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();

        await dialog.Zeilenaktion("Prüfagent").ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Abbrechen.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await dialog.Zeilenaktion("Entwickler").ClickAsync();
        await dialog.PruefeFolgenAsync("entw3");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.NeuesKuerzel.FillAsync("entw4");
        await Expect(dialog.KuerzelAendern).ToBeHiddenAsync();
        Assert.That(dialog.Wechselanfragen, Is.Zero, "nach geänderter Eingabe geht nichts hinaus, bevor neue Folgen geladen sind");
        await dialog.FolgenPruefen.ClickAsync();
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialog).ToBeHiddenAsync();
        Assert.That(dialog.StandDerLetztenBestaetigung, Is.EqualTo(standEntw), "der Stand des vorigen Dialogs wird nie mitgenommen");
        Assert.That((dialog.Pruefanfragen, dialog.Wechselanfragen), Is.EqualTo((3, 1)));
    }

    [Test]
    public async Task G52_Wenn_ein_Dialog_den_Code_des_anderen_Namensraums_erhaelt_dann_zeigt_er_die_allgemeine_Abweisung_statt_eines_Zielsatzes()
    {
        await using var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        await welt.GegebenEinAgentAsync(welt.Superadmin, "pk", "Prüfagent");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Kuerzel;
        await browser.Personen.OeffneUeberKontomenueAsync();
        await dialog.MeldeAusgetauschtesZielAsync("anwendung.ausgetauscht");

        await dialog.Zeilenaktion("Prüfagent").ClickAsync();
        await dialog.PruefeFolgenAsync("pko");
        await dialog.Bestaetigung.CheckAsync();
        await dialog.KuerzelAendern.ClickAsync();

        await Expect(dialog.Dialogmeldung).ToHaveTextAsync(AllgemeineAbweisung);
        await Expect(dialog.Dialogmeldung).Not.ToContainTextAsync("Anwendung");
        await Expect(dialog.ListeNeuLaden).ToBeEnabledAsync();
    }
}

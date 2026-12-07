using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Remotepflege;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// B0670–B0673 (R00058 K4–K6, I0205): Klon-Adresse in der Liste und der Dialog der Zuordnungen im Browser gegen das echte Programm.
[TestFixture, Category("Akzeptanz")]
public sealed class ZuordnungenBrowserTests
{
    private static readonly Anwendungszeile Kd = new("kd", "kanbanD", "ssh://host/kanbanD");
    private static readonly Anwendungszeile Gw = new("gw", "gitreviewA", null);

    [Test]
    public async Task K4_Wenn_der_Superadmin_Zuordnungen_festlegt_dann_zeigt_die_Vorschau_die_Adresse_vor_dem_Speichern_und_die_Liste_sie_als_Text_mit_Kopieren()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Gw, Kd);
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        await browser.Zuordnungen.VerzoegereZuordnungenAsync(500);
        var gesendet = browser.Zuordnungen.ZaehleZuordnungsanfragen();
        await browser.Zuordnungen.ErwarteKeineKlonadresseAsync("gw");

        await browser.Zuordnungen.OeffneAsync("gw");
        await Expect(browser.Zuordnungen.Vorschau).ToHaveTextAsync("Keine Klon-Adresse.");
        await Expect(browser.Zuordnungen.Dialog).ToContainTextAsync("Noch keine Zuordnungen.");
        await browser.Zuordnungen.FuegeZeileHinzuAsync("gitnas", "gitreviewA.git", false);
        await Expect(browser.Zuordnungen.Vorschau).ToHaveTextAsync("Wähle zuerst „klonen von“.");
        await browser.Zuordnungen.FuegeZeileHinzuAsync("github", "gitreviewA.git", true);
        await Expect(browser.Zuordnungen.Vorschau).ToHaveTextAsync("git@github.com:organisation/gitreviewA.git");
        await browser.Zuordnungen.SpeichereAsync();
        await browser.Zuordnungen.Dialog.EvaluateAsync("d => { const k = d.querySelector('[type=submit]'); k.click(); k.click(); }");

        await Expect(browser.Zuordnungen.Dialog).ToBeHiddenAsync();
        Assert.That(gesendet(), Is.EqualTo(1), "das Speichern sendet die Liste genau einmal");
        await browser.Zuordnungen.ErwarteKlonadresseAsync("gw", "git@github.com:organisation/gitreviewA.git");
        await browser.Zuordnungen.ErwarteKeineKlonadresseAsync("kd");
        await browser.Zuordnungen.KopiereAsync("gw");
        var zwischenablage = await browser.Zuordnungen.ZwischenablageAsync();
        Assert.That(zwischenablage, Is.EqualTo("git@github.com:organisation/gitreviewA.git"));
        var key = await welt.GegebenEinKeyAsync(welt.Superadmin, "factory");
        using var api = System.Text.Json.JsonDocument.Parse((await welt.Zuordnungen.LiesAsync("gw", null, key)).Inhalt);
        Assert.That(zwischenablage, Is.EqualTo(api.RootElement.GetProperty("klonAdresse").GetString()), "S3: byte-gleich zur Antwort der API, ohne Zeilenumbruch");
        await Expect(browser.Zuordnungen.Zeile("gw").Locator("a")).ToHaveCountAsync(0);
        await welt.ErwarteRegisterAsync(welt.Superadmin, null, Github, Gitnas);
    }

    [Test]
    public async Task K5_Wenn_der_Server_die_Liste_abweist_dann_stehen_die_Saetze_am_Feld_und_die_Eingaben_bleiben()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Gw);
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        await browser.Zuordnungen.OeffneAsync("gw");

        await browser.Zuordnungen.FuegeZeileHinzuAsync("github", "../x", true);
        await browser.Zuordnungen.SpeichereAsync();
        await Expect(browser.Zuordnungen.Zeilen.First).ToContainTextAsync("Trage einen relativen Git-Pfad ohne „..“ ein.");
        await Expect(browser.Zuordnungen.Zeilen.First.GetByLabel("Pfad", new() { Exact = true })).ToHaveValueAsync("../x");
        await Expect(browser.Zuordnungen.Zeilen.First.GetByLabel("Pfad", new() { Exact = true })).ToBeFocusedAsync();

        await browser.Zuordnungen.AbbrechenAsync();
        await browser.Zuordnungen.OeffneAsync("gw");
        await browser.Zuordnungen.FuegeZeileHinzuAsync("github", "gw.git", false);
        await browser.Zuordnungen.FuegeZeileHinzuAsync("gitnas", "gw.git", false);
        await browser.Zuordnungen.SpeichereAsync();
        await Expect(browser.Zuordnungen.Dialog).ToContainTextAsync("Wähle genau eine Zeile als Klonquelle.");
        await Expect(browser.Zuordnungen.Zeilen.Nth(0).GetByLabel("Pfad", new() { Exact = true })).ToHaveValueAsync("gw.git");

        await browser.Zuordnungen.Zeilen.Nth(1).GetByLabel("klonen von").CheckAsync();
        await browser.Zuordnungen.Zeilen.Nth(0).GetByLabel("klonen von").CheckAsync();
        await Expect(browser.Zuordnungen.Zeilen.Nth(1).GetByLabel("klonen von")).Not.ToBeCheckedAsync();
        Assert.That((await welt.Api.EntferneAsync(welt.Superadmin, "gitnas")).Status, Is.EqualTo(204), "in einem zweiten Fenster entfernt");
        await browser.Zuordnungen.SpeichereAsync();

        await Expect(browser.Zuordnungen.Dialog).ToContainTextAsync("Dieser Remote ist nicht mehr verfügbar.");
        await Expect(browser.Zuordnungen.Zeilen.Nth(1).GetByLabel("Pfad", new() { Exact = true })).ToHaveValueAsync("gw.git");
        await browser.Zuordnungen.NeuLadenAsync();
        await Expect(browser.Zuordnungen.Zeilen.Nth(0).GetByLabel("Remote", new() { Exact = true }).Locator("option[value=gitnas]")).ToHaveCountAsync(0);
        await Expect(browser.Zuordnungen.Zeilen.Nth(1).GetByLabel("Remote", new() { Exact = true })).ToHaveValueAsync("");
        await Expect(browser.Zuordnungen.Zeilen.Nth(1).GetByLabel("Pfad", new() { Exact = true })).ToHaveValueAsync("gw.git");
    }

    [Test]
    public async Task M1_Wenn_die_Remotes_noch_laden_dann_sendet_Speichern_per_Klick_und_Enter_nichts_und_nach_dem_Laden_ist_bewusstes_Leeren_moeglich()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd);
        await welt.SetzeZuordnungenAsync("kd", new Zuordnungszeile("gitnas", "kanbanD.git", true), new Zuordnungszeile("github", "kanbanD.git", false));
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        var gesendet = browser.Zuordnungen.ZaehleZuordnungsanfragen();
        var freigeben = await browser.Zuordnungen.HalteRemoteAbrufAsync();

        await browser.Zuordnungen.OeffneOhneZuWartenAsync("kd");
        await Expect(browser.Zuordnungen.Dialog).Not.ToContainTextAsync("Noch keine Zuordnungen.");
        await browser.Zuordnungen.SpeichereTrotzSperreAsync();
        await browser.Zuordnungen.SpeichereMitEnterAsync();
        freigeben();

        await Expect(browser.Zuordnungen.Zeilen).ToHaveCountAsync(2);
        await Expect(browser.Zuordnungen.Dialog).ToBeVisibleAsync();
        Assert.That(gesendet(), Is.Zero, "vor dem Laden geht weder bei Klick noch bei Enter ein PUT hinaus");
        await ErwarteKlonadresseUnveraendertAsync(welt);

        await browser.Zuordnungen.Zeilen.Nth(1).GetByRole(AriaRole.Button, new() { Name = "Zeile entfernen" }).ClickAsync();
        await browser.Zuordnungen.Zeilen.Nth(0).GetByRole(AriaRole.Button, new() { Name = "Zeile entfernen" }).ClickAsync();
        await browser.Zuordnungen.SpeichereAsync();
        await Expect(browser.Zuordnungen.Dialog).ToBeHiddenAsync();
        Assert.That(gesendet(), Is.EqualTo(1), "Positivkontrolle: nach dem Laden genau ein PUT");
        await browser.Zuordnungen.ErwarteKeineKlonadresseAsync("kd");
    }

    [Test]
    public async Task M1_Wenn_das_Laden_der_Remotes_scheitert_dann_sagt_der_Dialog_es_und_Speichern_sendet_nichts()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd);
        await welt.SetzeZuordnungenAsync("kd", new Zuordnungszeile("gitnas", "kanbanD.git", true));
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        var gesendet = browser.Zuordnungen.ZaehleZuordnungsanfragen();
        await browser.Zuordnungen.LasseRemoteAbrufScheiternAsync();

        await browser.Zuordnungen.OeffneOhneZuWartenAsync("kd");
        await Expect(browser.Zuordnungen.Dialog).ToContainTextAsync("Die Git-Remotes konnten nicht geladen werden.");
        await Expect(browser.Zuordnungen.Dialog).Not.ToContainTextAsync("Noch keine Zuordnungen.");
        await browser.Zuordnungen.SpeichereTrotzSperreAsync();
        await browser.Zuordnungen.SpeichereMitEnterAsync();
        await browser.Zuordnungen.AbbrechenAsync();

        Assert.That(gesendet(), Is.Zero, "nach einem Ladefehler geht kein PUT hinaus");
        await ErwarteKlonadresseUnveraendertAsync(welt);
    }

    [Test]
    public async Task M2_Wenn_der_Remote_hinter_dem_offenen_Dialog_umbenannt_und_das_Kuerzel_neu_vergeben_wird_dann_meldet_Speichern_den_Konflikt_und_erst_die_bewusste_Auswahl_bindet_den_neuen()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Github);
        await welt.LegeAnwendungenAnAsync(Gw);
        await welt.SetzeZuordnungenAsync("gw", new Zuordnungszeile("github", "gw.git", true));
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.Anwendungen.OeffneUeberKontoAsync();
        await browser.Zuordnungen.OeffneAsync("gw");
        var zeile = browser.Zuordnungen.Zeilen.First;
        await Expect(zeile.GetByLabel("Remote", new() { Exact = true })).ToHaveValueAsync("github");
        Assert.That((await welt.Api.AendereAsync(welt.Superadmin, "github", Github with { Kuerzel = "github2" })).Status, Is.EqualTo(200), "zweite Sitzung: umbenannt");
        Assert.That((await welt.Api.LegeAnAsync(welt.Superadmin, new("github", "Fremdes GitHub", "ssh://fremd/git/"))).Status, Is.EqualTo(201), "das Kürzel ist neu vergeben");

        await browser.Zuordnungen.SpeichereAsync();

        await Expect(browser.Zuordnungen.Dialog).ToContainTextAsync("Dieser Remote hat sich geändert. Lade die Remotes neu und wähle ihn erneut.");
        await ErwarteKlonadresseDerAnwendungAsync(welt, "gw", "git@github.com:organisation/gw.git");
        await browser.Zuordnungen.NeuLadenAsync();
        await Expect(zeile.GetByLabel("Remote", new() { Exact = true })).ToHaveValueAsync("");
        await Expect(zeile.GetByLabel("Pfad", new() { Exact = true })).ToHaveValueAsync("gw.git");
        await Expect(browser.Zuordnungen.Vorschau).ToHaveTextAsync("Wähle zuerst den Remote.");

        await zeile.GetByLabel("Remote", new() { Exact = true }).SelectOptionAsync("github");
        await browser.Zuordnungen.SpeichereAsync();
        await Expect(browser.Zuordnungen.Dialog).ToBeHiddenAsync();
        await ErwarteKlonadresseDerAnwendungAsync(welt, "gw", "ssh://fremd/git/gw.git");
    }

    private static async Task ErwarteKlonadresseUnveraendertAsync(KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Remotepflege welt) =>
        await ErwarteKlonadresseDerAnwendungAsync(welt, "kd", "ssh://gitnas/srv/git/kanbanD.git");

    private static async Task ErwarteKlonadresseDerAnwendungAsync(KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Remotepflege welt, string kuerzel, string erwartet)
    {
        var antwort = await welt.Zuordnungen.LiesAsync(kuerzel, welt.Superadmin);
        using var dokument = System.Text.Json.JsonDocument.Parse(antwort.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("klonAdresse").GetString(), Is.EqualTo(erwartet), antwort.Inhalt);
    }

    [TestCase(false, 1024)]
    [TestCase(true, 360)]
    public async Task K6_Wenn_die_Zuordnungen_von_kd_geoeffnet_werden_dann_steht_die_Notiz_daneben_die_Radiogruppe_folgt_den_Pfeiltasten_und_alles_ist_Text(
        bool dunkel, int breite)
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd);
        await welt.SetzeZuordnungenAsync("kd", new Zuordnungszeile("gitnas", "kanbanD.git", true), new Zuordnungszeile("github", "kanbanD.git", false));
        await using var browser = await welt.MeldeImBrowserAnAsync(dunkel, breite);
        await browser.Anwendungen.OeffneUeberKontoAsync();

        await browser.Zuordnungen.OeffneAsync("kd");

        await Expect(browser.Zuordnungen.Dialog).ToContainTextAsync("Remotes · kanbanD (kd)");
        await Expect(browser.Zuordnungen.Dialog).ToContainTextAsync("ssh://host/kanbanD");
        await Expect(browser.Zuordnungen.Vorschau).ToHaveTextAsync("ssh://gitnas/srv/git/kanbanD.git");
        var github = browser.Zuordnungen.Zeilen.Nth(0).GetByLabel("klonen von");
        var gitnas = browser.Zuordnungen.Zeilen.Nth(1).GetByLabel("klonen von");
        await Expect(gitnas).ToBeCheckedAsync();
        await gitnas.FocusAsync();
        await gitnas.PressAsync("ArrowUp");
        await Expect(github).ToBeCheckedAsync();
        await Expect(browser.Zuordnungen.Vorschau).ToHaveTextAsync("git@github.com:organisation/kanbanD.git");
        var imDialog = await browser.Zuordnungen.Dialog.EvaluateAsync<bool>("d => d.contains(document.activeElement)");
        Assert.That(imDialog, Is.True, "der Fokus bleibt im Dialog");
        await Expect(browser.Zuordnungen.Dialog.Locator("a, [href], [src]")).ToHaveCountAsync(0);
        await browser.Zuordnungen.ErwarteKeinWaagrechtesScrollenAsync();
        await browser.Zuordnungen.ErwarteFokusBleibtBeiTabAmRandImDialogAsync();
    }
}

using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static KanbanE.AcceptanceTests.Testsprache.Anwendungsregister.Remotepflege;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// B0666–B0669 (R00058 K1–K3, I0204): der Abschnitt „Git-Remotes“ der Einstellungen der Instanz im Browser gegen das echte Programm.
[TestFixture, Category("Akzeptanz")]
public sealed class GitRemotesBrowserTests
{
    private static readonly Anwendungszeile Kd = new("kd", "kanbanD", null);

    [TestCase(false, 1024)]
    [TestCase(true, 360)]
    public async Task K1_Wenn_der_Superadmin_einen_Remote_anlegt_dann_zeigt_die_Liste_alle_mit_Zahl_der_Anwendungen_und_der_Fokus_steht_auf_der_neuen_Zeile(
        bool dunkel, int breite)
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(dunkel, breite);
        await browser.GitRemotes.OeffneUeberKontoAsync();
        await browser.GitRemotes.ErwarteLeerAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd);
        await welt.SetzeZuordnungenAsync("kd", new Zuordnungszeile("gitnas", "kanbanD.git", true));
        await browser.NeuLadenAsync();
        await browser.GitRemotes.OeffneUeberKontoAsync();
        var gitlab = new Remotezeile("gitlab", "GitLab", "git@gitlab.com:team/");

        await browser.GitRemotes.LegeAnAsync(gitlab);

        await Expect(browser.GitRemotes.Zeile("gitlab")).ToBeFocusedAsync();
        await browser.GitRemotes.ErwarteZeilenAsync(Github, gitlab, Gitnas);
        await browser.GitRemotes.ErwarteAnzahlAsync("github", "0 Anwendungen");
        await browser.GitRemotes.ErwarteAnzahlAsync("gitlab", "0 Anwendungen");
        await browser.GitRemotes.ErwarteAnzahlAsync("gitnas", "1 Anwendung");
        await Expect(browser.GitRemotes.Abschnitt.Locator("a")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task K1_Wenn_ein_Name_wie_Markup_aussieht_dann_erscheint_er_als_Text_und_Basis_und_Name_sind_kein_Link()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        var markup = new Remotezeile("xs", "<img src=x onerror=alert(1)>", "ssh://javascript-alert/1/");
        await welt.TrageEinAsync(markup);
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.GitRemotes.OeffneUeberKontoAsync();

        await browser.GitRemotes.ErwarteZeilenAsync(markup);

        await Expect(browser.GitRemotes.Abschnitt.Locator("img")).ToHaveCountAsync(0);
        await Expect(browser.GitRemotes.Abschnitt.Locator("a")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task K2_Wenn_die_Basis_eines_verwendeten_Remotes_geaendert_wird_dann_steht_vor_dem_Speichern_der_Folgenhinweis_und_nur_dann()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd, new("gw", "gitreviewA", null));
        await welt.SetzeZuordnungenAsync("kd", new Zuordnungszeile("gitnas", "kanbanD.git", true));
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.GitRemotes.OeffneUeberKontoAsync();
        const string neueBasis = "ssh://gitnas2/git/";

        await browser.GitRemotes.OeffneAendernAsync("gitnas");
        await Expect(browser.GitRemotes.Folgenhinweis).ToHaveTextAsync("");
        await browser.GitRemotes.FuelleNameAsync("GitNAS neu");
        await Expect(browser.GitRemotes.Folgenhinweis).ToHaveTextAsync("", new() { Timeout = 500 });
        await browser.GitRemotes.FuelleBasisAsync(neueBasis);
        await Expect(browser.GitRemotes.Folgenhinweis).ToHaveTextAsync("Diese Änderung wirkt auf 1 Anwendung: Agenten erhalten sofort die neue Klon-Adresse.");
        await browser.GitRemotes.FuelleKuerzelAsync("nas");
        await Expect(browser.GitRemotes.Folgenhinweis).ToHaveTextAsync("Diese Änderung wirkt auf 1 Anwendung: Agenten erhalten sofort die neue Klon-Adresse und sehen das neue Kürzel.");
        await browser.GitRemotes.FuelleBasisAsync(Gitnas.Basis);
        await Expect(browser.GitRemotes.Folgenhinweis).ToHaveTextAsync("Diese Änderung wirkt auf 1 Anwendung: Agenten sehen sofort das neue Kürzel.");
        await browser.GitRemotes.FuelleKuerzelAsync("gitnas");
        await Expect(browser.GitRemotes.Folgenhinweis).ToHaveTextAsync("", new() { Timeout = 500 });
        await browser.GitRemotes.FuelleBasisAsync(neueBasis);
        await Expect(browser.GitRemotes.Folgenhinweis).ToHaveTextAsync("Diese Änderung wirkt auf 1 Anwendung: Agenten erhalten sofort die neue Klon-Adresse.");
        await browser.GitRemotes.SpeichereAsync();

        await Expect(browser.GitRemotes.Dialog).ToBeHiddenAsync();
        await browser.GitRemotes.ErwarteZeilenAsync(new Remotezeile("gitnas", "GitNAS neu", neueBasis), Github with { Kuerzel = "github" });
        await Expect(browser.GitRemotes.Zeile("gitnas")).ToBeFocusedAsync();
        await browser.GitRemotes.OeffneAendernAsync("github");
        await browser.GitRemotes.FuelleBasisAsync("git@github.com:andere/");
        await Expect(browser.GitRemotes.Folgenhinweis).ToHaveTextAsync("", new() { Timeout = 500 });
    }

    [Test]
    public async Task Wenn_der_Abschnitt_und_die_Dialoge_oeffnen_dann_stehen_Einleitung_Basishilfe_und_Knopf_wie_in_D0004()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas);
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.GitRemotes.OeffneUeberKontoAsync();

        await Expect(browser.GitRemotes.Einleitung).ToHaveTextAsync("Git-Remotes liefern die Basis für die Klon-Adressen der Anwendungen.");
        await browser.GitRemotes.OeffneAnlegenAsync();
        await Expect(browser.GitRemotes.Dialog).ToContainTextAsync(Remotesansicht.Basishilfe);
        await Expect(browser.GitRemotes.Dialog).ToContainTextAsync("Keine Zugangsdaten — Agenten verwenden ihre eigenen Schlüssel.");
        await Expect(browser.GitRemotes.Anlegeknopf).ToHaveCountAsync(1);
        await Expect(browser.GitRemotes.Dialog.GetByRole(AriaRole.Button, new() { Name = "Git-Remote anlegen", Exact = true })).ToHaveCountAsync(0);
        await browser.GitRemotes.Dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" }).ClickAsync();

        await browser.GitRemotes.OeffneAendernAsync("gitnas");
        await Expect(browser.GitRemotes.Dialog).ToContainTextAsync(Remotesansicht.Basishilfe);
    }

    [Test]
    public async Task K2_Wenn_die_Basis_Zugangsdaten_oder_eine_fremde_Form_hat_dann_steht_der_Satz_als_Alert_am_Feld_und_die_Eingaben_bleiben()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.GitRemotes.OeffneUeberKontoAsync();
        var gitlab = new Remotezeile("gitlab", "GitLab", "https://user:pass@github.com/o/");

        await browser.GitRemotes.LegeAnAsync(gitlab);
        await browser.GitRemotes.FeldHatFehlerAsync("basis", Remotesansicht.Zugangsdatensatz);
        await Expect(browser.GitRemotes.Dialog.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Zugangsdaten" })).ToBeVisibleAsync();
        await Expect(browser.GitRemotes.Eingabe("basis")).ToHaveValueAsync(gitlab.Basis);
        await Expect(browser.GitRemotes.Eingabe("name")).ToHaveValueAsync("GitLab");
        await Expect(browser.GitRemotes.Dialog).ToContainTextAsync("Keine Zugangsdaten — Agenten verwenden ihre eigenen Schlüssel.");

        await browser.GitRemotes.FuelleBasisAsync("ssh://ghp_abc@github.com/o/");
        await browser.GitRemotes.SendeAsync();
        await browser.GitRemotes.FeldHatFehlerAsync("basis", Remotesansicht.Zugangsdatensatz);

        await browser.GitRemotes.FuelleBasisAsync("ext::sh -c x");
        await browser.GitRemotes.SendeAsync();
        await browser.GitRemotes.FeldHatFehlerAsync("basis", Remotesansicht.Formsatz);
        await Expect(browser.GitRemotes.Dialog).ToContainTextAsync("ssh://[benutzer@]host[:port]/pfad/");
        await welt.ErwarteRegisterAsync(welt.Superadmin, null);
    }

    [Test]
    public async Task K2_Wenn_Kuerzel_oder_Name_vergeben_sind_dann_steht_der_Satz_am_Feld_und_ein_Doppelklick_sendet_nur_einmal()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas);
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.GitRemotes.OeffneUeberKontoAsync();
        await browser.GitRemotes.VerzoegereSchreibanfragenAsync(600);
        var gesendet = browser.GitRemotes.ZaehleSchreibanfragen();

        await browser.GitRemotes.LegeAnAsync(Gitnas with { Name = "Anders" });
        await Expect(browser.GitRemotes.Dialog.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("Wird angelegt") })).ToBeVisibleAsync();
        await browser.GitRemotes.Dialog.EvaluateAsync("d => { const k = d.querySelector('[type=submit]'); k.click(); k.click(); }");

        await browser.GitRemotes.FeldHatFehlerAsync("kuerzel", "Dieses Kürzel ist bereits vergeben.");
        Assert.That(gesendet(), Is.EqualTo(1), "Doppelklick und Enter während des Sendens senden nicht noch einmal");
        await browser.GitRemotes.FuelleKuerzelAsync("zweites");
        await browser.GitRemotes.FuelleNameAsync("gitnas");
        await browser.GitRemotes.SendeAsync();
        await browser.GitRemotes.SendeAsync();
        await browser.GitRemotes.FeldHatFehlerAsync("name", "Dieser Name ist bereits vergeben.");
        await Expect(browser.GitRemotes.Eingabe("name")).ToBeFocusedAsync();
    }

    [Test]
    public async Task K3_Wenn_ein_Remote_nach_Bestaetigung_entfernt_wird_dann_fehlt_die_Zeile_und_ein_verwendeter_bleibt_mit_Hinweis_in_der_Zeile()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await welt.LegeAnwendungenAnAsync(Kd, new("gw", "gitreviewA", null));
        await welt.SetzeZuordnungenAsync("kd", new Zuordnungszeile("gitnas", "kanbanD.git", true));
        await welt.SetzeZuordnungenAsync("gw", new Zuordnungszeile("gitnas", "gitreviewA.git", true));
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.GitRemotes.OeffneUeberKontoAsync();
        var gesendet = browser.GitRemotes.ZaehleSchreibanfragen();

        await browser.GitRemotes.OeffneEntfernenAsync("github");
        await Expect(browser.GitRemotes.Entferndialog).ToContainTextAsync("Git-Remote „github“ entfernen?");
        await Expect(browser.GitRemotes.Entferndialog).ToContainTextAsync("Der Remote wird aus dem Register entfernt.");
        await browser.GitRemotes.BrichEntfernenAbAsync();
        Assert.That(gesendet(), Is.Zero, "Abbrechen sendet nichts");
        await Expect(browser.GitRemotes.Zeile("github")).ToBeFocusedAsync().WaitAsync(TimeSpan.FromSeconds(5)).ContinueWith(_ => { });

        await browser.GitRemotes.OeffneEntfernenAsync("github");
        await browser.GitRemotes.BestaetigeEntfernenAsync();
        await Expect(browser.GitRemotes.Zeile("github")).ToHaveCountAsync(0);

        await browser.GitRemotes.OeffneEntfernenAsync("gitnas");
        await browser.GitRemotes.BestaetigeEntfernenAsync();
        await Expect(browser.GitRemotes.Zeile("gitnas")).ToContainTextAsync("Der Remote „gitnas“ wird von 2 Anwendungen verwendet. Entferne zuerst die Zuordnungen.");
        await Expect(browser.GitRemotes.Zeile("gitnas").GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" entfernen$") })).ToBeFocusedAsync();
        await browser.GitRemotes.ErwarteAnzahlAsync("gitnas", "2 Anwendungen");
    }

    [Test]
    public async Task K3_Wenn_der_Remote_in_einem_zweiten_Fenster_entfernt_wurde_dann_zeigt_Aendern_den_Hinweis_mit_Neu_laden_und_danach_fehlt_die_Zeile()
    {
        await using var welt = await GegebenEingerichteteInstanzAsync();
        await welt.TrageEinAsync(Gitnas, Github);
        await using var browser = await welt.MeldeImBrowserAnAsync(false, 1024);
        await browser.GitRemotes.OeffneUeberKontoAsync();
        Assert.That((await welt.Api.EntferneAsync(welt.Superadmin, "github")).Status, Is.EqualTo(204));

        await browser.GitRemotes.OeffneAendernAsync("github");
        await browser.GitRemotes.FuelleNameAsync("GitHub neu");
        await browser.GitRemotes.SpeichereAsync();

        await Expect(browser.GitRemotes.Dialog).ToContainTextAsync("Der Remote „github“ wurde inzwischen entfernt.");
        await Expect(browser.GitRemotes.Eingabe("name")).ToHaveValueAsync("GitHub neu");
        await browser.GitRemotes.Dialog.GetByRole(AriaRole.Button, new() { Name = "Neu laden", Exact = true }).ClickAsync();
        await Expect(browser.GitRemotes.Dialog).ToBeHiddenAsync();
        await Expect(browser.GitRemotes.Zeile("github")).ToHaveCountAsync(0);
        await browser.GitRemotes.ErwarteZeilenAsync(Gitnas);
    }
}

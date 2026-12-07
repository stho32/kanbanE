using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

// Der Abschnitt „Git-Remotes“ in den Einstellungen der Instanz (R00058): Rollen, Beschriftungen und Selektoren stehen nur hier.
internal sealed class Remotesansicht(IPage seite)
{
    public const string Zugangsdatensatz = "Diese Adresse enthält Zugangsdaten. kanbanE speichert keine Passwörter oder Token; Agenten verwenden ihre eigenen Schlüssel. Trage die Adresse ohne Passwort oder Token ein.";
    // Wortlaut aus D0004 (Rechtschreib-Prüfung der Nacharbeit 1): Schreibweise, Endzeichen und drei Beispiele.
    public const string Basishilfe = "Schemata kleingeschrieben; Host und Pfad nur mit ASCII-Zeichen. Die Basis endet auf / (bzw. :). " +
        "Beispiele: ssh://gitnas/srv/git/, git@github.com:organisation/, https://github.com/organisation/.";
    public const string Formsatz = "Die Basis hat keine zulässige Form. Verwende eine der unten gezeigten Formen.";

    public ILocator Liste => seite.Locator("#git-remotes-liste");
    public ILocator Dialog => seite.Locator("#git-remote-eingabedialog");
    public ILocator Entferndialog => seite.Locator("#git-remote-entfernendialog");
    public ILocator Folgenhinweis => seite.Locator("#git-remote-folgen");
    public ILocator Abschnitt => seite.Locator("#git-remotes-inhalt");
    public ILocator Einleitung => seite.Locator("#git-remotes-inhalt .signale-kopf p");
    public ILocator Anlegeknopf => Dialog.GetByRole(AriaRole.Button, new() { Name = "Anlegen", Exact = true });

    private ILocator Feld(string name) => Dialog.GetByLabel(name, new() { Exact = true });
    private ILocator Knopf(string name) => seite.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    public ILocator Zeile(string kuerzel) => seite.Locator($"#git-remote-zeilen > li[data-kuerzel='{kuerzel}']");

    public async Task OeffneUeberKontoAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" }).ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
        var auswahl = seite.Locator("#signale-bereich");
        if (await auswahl.IsVisibleAsync())
        {
            await auswahl.SelectOptionAsync("#/instanz/git-remotes", new() { Timeout = 4000 });
        }
        else
        {
            await seite.GetByRole(AriaRole.Link, new() { Name = "Git-Remotes", Exact = true }).ClickAsync(new() { Timeout = 4000 });
        }

        await Expect(Liste).ToBeVisibleAsync();
    }

    public Task ErwarteLeerAsync() => Expect(seite.Locator("#git-remotes-leer")).ToHaveTextAsync(new Regex("^Noch keine Git-Remotes eingetragen\\."));

    public async Task ErwarteZeilenAsync(params Remotezeile[] remotes)
    {
        await Expect(seite.Locator("#git-remote-zeilen > li")).ToHaveCountAsync(remotes.Length);
        foreach (var remote in remotes)
        {
            var zeile = Zeile(remote.Kuerzel);
            await Expect(zeile).ToContainTextAsync(remote.Name);
            await Expect(zeile.Locator(".git-remote-basis")).ToHaveTextAsync(remote.Basis);
        }
    }

    public Task ErwarteAnzahlAsync(string kuerzel, string erwartet) => Expect(Zeile(kuerzel).Locator(".git-remote-anzahl")).ToHaveTextAsync(erwartet);

    public async Task OeffneAnlegenAsync()
    {
        await Knopf("+ Git-Remote").ClickAsync();
        await Expect(Feld("Kürzel")).ToBeFocusedAsync();
    }

    public async Task LegeAnAsync(Remotezeile remote)
    {
        await OeffneAnlegenAsync();
        await Feld("Kürzel").FillAsync(remote.Kuerzel);
        await Feld("Name").FillAsync(remote.Name);
        await Feld("Basis").FillAsync(remote.Basis);
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Anlegen", Exact = true }).ClickAsync();
    }

    public async Task OeffneAendernAsync(string kuerzel)
    {
        await Zeile(kuerzel).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" ändern$") }).ClickAsync();
        await Expect(Feld("Name")).ToBeFocusedAsync();
    }

    public Task FuelleBasisAsync(string basis) => Feld("Basis").FillAsync(basis);

    public Task FuelleKuerzelAsync(string kuerzel) => Feld("Kürzel").FillAsync(kuerzel);

    public Task FuelleNameAsync(string name) => Feld("Name").FillAsync(name);

    public Task SendeAsync() => Dialog.Locator("[type=submit]").ClickAsync();

    public Task SpeichereAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true }).ClickAsync();

    public Task FeldHatFehlerAsync(string feld, string satz) =>
        Expect(Dialog.Locator($"#git-remote-{feld}-fehler")).ToHaveTextAsync(satz);

    public ILocator Eingabe(string feld) => Dialog.Locator($"#git-remote-{feld}");

    public async Task OeffneEntfernenAsync(string kuerzel)
    {
        await Zeile(kuerzel).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" entfernen$") }).ClickAsync();
        await Expect(Entferndialog).ToBeVisibleAsync();
        await Expect(Entferndialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true })).ToBeFocusedAsync();
    }

    public Task BestaetigeEntfernenAsync() => Entferndialog.GetByRole(AriaRole.Button, new() { Name = "Entfernen", Exact = true }).ClickAsync();

    public Task BrichEntfernenAbAsync() => Entferndialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true }).ClickAsync();

    // Zählt jede Anfrage an die Wege der Remotes und Zuordnungen mit anderer Methode als GET: Abbrechen darf nichts senden, Doppelklick nur einmal.
    public Func<int> ZaehleSchreibanfragen()
    {
        var anzahl = 0;
        seite.Request += (_, anfrage) =>
        {
            var ziel = anfrage.Url.Contains("/api/git-remotes", StringComparison.Ordinal) || anfrage.Url.Contains("/remotes", StringComparison.Ordinal);
            if (ziel && anfrage.Method != "GET")
            {
                Interlocked.Increment(ref anzahl);
            }
        };
        return () => Volatile.Read(ref anzahl);
    }

    // Hält jede Schreibanfrage an die Remotes um die Frist zurück: das Senden bleibt lange genug offen, um es zu bedrängen.
    public Task VerzoegereSchreibanfragenAsync(int millisekunden) =>
        seite.RouteAsync("**/api/git-remotes**", async route =>
        {
            if (route.Request.Method != "GET")
            {
                await Task.Delay(millisekunden);
            }

            await route.ContinueAsync();
        });
}

using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Klon-Adresse in der Liste der Anwendungen und der Dialog „Remotes · <Name> (<Kürzel>)“ (R00058, I0205).
internal sealed class Zuordnungsdialog(IPage seite)
{
    public ILocator Dialog => seite.Locator("#anwendung-remotes-dialog");
    public ILocator Vorschau => seite.Locator("#anwendung-remotes-vorschau");
    public ILocator Zeilen => Dialog.Locator("li.anwendung-remotes-zeile");

    public ILocator Zeile(string kuerzel) => seite.Locator($"#anwendung-zeilen > li[data-kuerzel='{kuerzel}']");

    public async Task OeffneAsync(string kuerzel)
    {
        await Zeile(kuerzel).GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Remotes · ") }).ClickAsync();
        await Expect(Dialog).ToBeVisibleAsync();
        await Expect(Dialog.GetByRole(AriaRole.Button, new() { Name = "Zeile hinzufügen", Exact = true })).ToBeFocusedAsync();
    }

    public async Task FuegeZeileHinzuAsync(string remote, string pfad, bool klonenVon)
    {
        var vorher = await Zeilen.CountAsync();
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Zeile hinzufügen", Exact = true }).ClickAsync();
        await Expect(Zeilen).ToHaveCountAsync(vorher + 1);
        var zeile = Zeilen.Nth(vorher);
        await Expect(zeile.GetByLabel("Remote", new() { Exact = true })).ToBeFocusedAsync();
        await zeile.GetByLabel("Remote", new() { Exact = true }).SelectOptionAsync(remote);
        await zeile.GetByLabel("Pfad", new() { Exact = true }).FillAsync(pfad);
        if (klonenVon)
        {
            await zeile.GetByLabel("klonen von").CheckAsync();
        }
    }

    public Task SpeichereAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true }).ClickAsync();

    public async Task AbbrechenAsync()
    {
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true }).ClickAsync();
        await Expect(Dialog).ToBeHiddenAsync();
    }

    public Task NeuLadenAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Neu laden", Exact = true }).ClickAsync();

    public async Task ErwarteKlonadresseAsync(string kuerzel, string adresse)
    {
        await Expect(Zeile(kuerzel).Locator("[data-klonadresse]")).ToHaveTextAsync(adresse);
        await Expect(Zeile(kuerzel).GetByRole(AriaRole.Button, new() { NameRegex = new Regex("kopieren$") })).ToHaveCountAsync(1);
    }

    public async Task ErwarteKeineKlonadresseAsync(string kuerzel)
    {
        await Expect(Zeile(kuerzel)).ToContainTextAsync("Keine Klon-Adresse.");
        await Expect(Zeile(kuerzel).GetByRole(AriaRole.Button, new() { NameRegex = new Regex("kopieren$") })).ToHaveCountAsync(0);
    }

    public async Task KopiereAsync(string kuerzel)
    {
        await seite.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await Zeile(kuerzel).GetByRole(AriaRole.Button, new() { NameRegex = new Regex("kopieren$") }).ClickAsync();
        await Expect(Zeile(kuerzel).GetByText("Kopiert.", new() { Exact = true })).ToBeVisibleAsync();
    }

    public Task<string> ZwischenablageAsync() => seite.EvaluateAsync<string>("() => navigator.clipboard.readText()");

    public async Task ErwarteKeinWaagrechtesScrollenAsync()
    {
        var passt = await seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth + 1");
        Assert.That(passt, Is.True, "waagrechtes Scrollen bei dieser Breite");
        var dialogPasst = await Dialog.EvaluateAsync<bool>("d => d.scrollWidth <= d.clientWidth + 1");
        Assert.That(dialogPasst, Is.True, "waagrechtes Scrollen im Dialog");
    }

    // Zählt jede Schreibanfrage an die Zuordnungen einer Anwendung; Doppelklick und Enter während des Sendens zählen nicht doppelt.
    public Func<int> ZaehleZuordnungsanfragen()
    {
        var anzahl = 0;
        seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "PUT" && anfrage.Url.EndsWith("/remotes", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref anzahl);
            }
        };
        return () => Volatile.Read(ref anzahl);
    }

    public Task VerzoegereZuordnungenAsync(int millisekunden) =>
        seite.RouteAsync("**/api/anwendungen/*/remotes", async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });
}

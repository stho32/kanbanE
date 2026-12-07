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

    // Öffnet den Dialog, ohne auf das Ende des Ladens der Remotes zu warten (M1).
    public async Task OeffneOhneZuWartenAsync(string kuerzel)
    {
        await Zeile(kuerzel).GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Remotes · ") }).ClickAsync();
        await Expect(Dialog).ToBeVisibleAsync();
    }

    // Hält die Antwort auf das Lesen der Remotes fest, bis der Test sie freigibt; spätere Abrufe laufen ungehindert durch.
    public async Task<Action> HalteRemoteAbrufAsync()
    {
        var freigabe = new TaskCompletionSource();
        var gehalten = false;
        await seite.RouteAsync("**/api/git-remotes", async route =>
        {
            if (route.Request.Method == "GET" && !gehalten)
            {
                gehalten = true;
                await freigabe.Task;
            }

            await route.ContinueAsync();
        });
        return () => freigabe.TrySetResult();
    }

    public Task LasseRemoteAbrufScheiternAsync() =>
        seite.RouteAsync("**/api/git-remotes", route => route.FulfillAsync(new()
        {
            Status = 503, ContentType = "application/json", Body = """{"fehler":"anfrage.nicht-verfuegbar"}"""
        }));

    // Klick auf „Speichern“, auch wenn der Knopf als gesperrt gilt: die Sperre muss halten, nicht der Treiber.
    public Task SpeichereTrotzSperreAsync() =>
        Dialog.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true }).ClickAsync(new() { Force = true });

    public async Task SpeichereMitEnterAsync()
    {
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true }).EvaluateAsync("knopf => knopf.focus()");
        await seite.Keyboard.PressAsync("Enter");
    }

    // Tab hinter dem letzten und Umschalt+Tab vor dem ersten Element: der Fokus bleibt im Dialog und fällt nie auf BODY.
    public async Task ErwarteFokusBleibtBeiTabAmRandImDialogAsync()
    {
        await Dialog.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true }).EvaluateAsync("knopf => knopf.focus()");
        await seite.Keyboard.PressAsync("Tab");
        await ErwarteFokusImDialogAsync("Tab hinter Speichern");
        await Zeilen.First.GetByLabel("Remote", new() { Exact = true }).EvaluateAsync("auswahl => auswahl.focus()");
        await seite.Keyboard.PressAsync("Shift+Tab");
        await ErwarteFokusImDialogAsync("Umschalt+Tab vor dem ersten Feld");
    }

    private async Task ErwarteFokusImDialogAsync(string weg)
    {
        var fokus = await Dialog.EvaluateAsync<string>(
            "d => (d !== document.activeElement && d.contains(document.activeElement) ? 'im Dialog' : 'außerhalb') + ' · ' + document.activeElement.tagName + '#' + document.activeElement.id");
        Assert.That(fokus, Does.StartWith("im Dialog"), $"{weg}: der Fokus liegt im Dialog, nicht auf BODY");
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

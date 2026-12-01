using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Signalansicht(IPage seite)
{
    private ILocator Liste => seite.Locator("#signale-liste");
    private ILocator Formular => seite.GetByRole(AriaRole.Dialog, new() { Name = "Signal anlegen" });

    public async Task OeffneUeberKontoAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" })
            .ClickAsync(new() { Timeout = 4000 });
        await Expect(Liste).ToBeVisibleAsync();
    }

    public async Task PruefeKeinenZugangAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Menuitem, new() { Name = "Passwort ändern" })).ToBeVisibleAsync();
        await Expect(seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" })).ToHaveCountAsync(0);
        await seite.EvaluateAsync("() => location.hash = '#/instanz/signale'");
        await Expect(seite).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/#?$"));
        await Expect(Liste).ToBeHiddenAsync();
    }

    public Task StellBreiteEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public async Task LegeAnAsync(string schluessel, string bezeichnung, string farbe)
    {
        await seite.GetByRole(AriaRole.Button, new() { Name = "+ Signal", Exact = true }).ClickAsync();
        await Expect(Formular.GetByLabel("Schlüssel", new() { Exact = true })).ToBeFocusedAsync();
        await Formular.GetByLabel("Schlüssel", new() { Exact = true }).FillAsync(schluessel);
        await Formular.GetByLabel("Bezeichnung", new() { Exact = true }).FillAsync(bezeichnung);
        await Expect(Formular.GetByRole(AriaRole.Radio)).ToHaveCountAsync(16);
        await Formular.GetByRole(AriaRole.Radio, new() { Name = farbe, Exact = true }).CheckAsync();
        await Formular.GetByRole(AriaRole.Button, new() { Name = "Anlegen", Exact = true }).ClickAsync();
    }

    public async Task PruefeReihenfolgeAsync(params string[] bezeichnungen)
    {
        await Expect(Liste.Locator("li [data-signalname]")).ToHaveTextAsync(bezeichnungen);
        var faellig = Zeile("Fällig");
        await Expect(faellig.GetByText("eingebaut", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(faellig.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
    }

    public async Task PruefeDoppelteBezeichnungUndBrichAbAsync(string bezeichnung)
    {
        var feld = Formular.GetByLabel("Bezeichnung", new() { Exact = true });
        await Expect(Formular.GetByText("Die Bezeichnung ist schon vergeben. Groß- und Kleinschreibung zählt nicht.")).ToBeVisibleAsync();
        await Expect(feld).ToHaveValueAsync(bezeichnung);
        await Expect(feld).ToBeFocusedAsync();
        await feld.PressAsync("Escape");
        await Expect(Formular).ToBeHiddenAsync();
    }

    public async Task PruefeTextAsync(string bezeichnung)
    {
        await Expect(Zeile(bezeichnung).GetByText(bezeichnung, new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Zeile(bezeichnung).Locator("[data-signalname] b")).ToHaveCountAsync(0);
    }

    public async Task EntferneMitBestaetigungAsync(string bezeichnung)
    {
        await Zeile(bezeichnung).GetByRole(AriaRole.Button, new() { Name = "Entfernen" }).ClickAsync();
        var dialog = seite.GetByRole(AriaRole.Alertdialog);
        await Expect(dialog.GetByText("Karten, die es tragen, behalten es als Text ohne Farbe.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" })).ToBeFocusedAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Entfernen" }).ClickAsync();
        await Expect(Zeile(bezeichnung)).ToHaveCountAsync(0);
    }

    private ILocator Zeile(string bezeichnung) =>
        Liste.GetByRole(AriaRole.Listitem).Filter(new() { Has = seite.GetByText(bezeichnung, new() { Exact = true }) });
}

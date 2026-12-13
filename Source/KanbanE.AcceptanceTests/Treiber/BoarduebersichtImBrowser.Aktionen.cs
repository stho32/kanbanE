using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class BoarduebersichtImBrowser
{
    public async Task PruefeLetzteZeilenBeimArchivierenAsync()
    {
        await Expect(Zeilen.GetByRole(AriaRole.Link)).ToHaveTextAsync(new[] { "Altsystem", "Entwicklung" });
        await Knopf("Aktionen für Entwicklung").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Archivieren …" }).ClickAsync();
        await ImDialog("Archivieren").ClickAsync();
        await Expect(Link("Altsystem")).ToBeFocusedAsync();
        await Expect(Archiv(1)).ToBeVisibleAsync();
        await BeginneArchivierungAsync();
        await ImDialog("Archivieren").ClickAsync();
        await Expect(Archiv(2)).ToBeVisibleAsync();
        await Expect(Zeilen).ToHaveCountAsync(0);
        await Expect(Bereich.GetByRole(AriaRole.Heading, new() { Name = "Boardübersicht" })).ToBeFocusedAsync();
    }

    public async Task PruefeMitteAsync()
    {
        await Expect(Zeilen.GetByRole(AriaRole.Link)).ToHaveTextAsync(new[] { "Bau", "Altsystem", "Planung", "Entwicklung" });
        await WaehleAsync("Löschen …");
        await PruefeLoeschenAsync("Planung");
    }

    private ILocator Aktionen => Knopf("Aktionen für Altsystem");
    private ILocator Eintraege => seite.GetByRole(AriaRole.Menuitem);
    private ILocator Link(string titel) => Zeilen.GetByRole(AriaRole.Link, new() { Name = titel, Exact = true });
    private ILocator Dialog => seite.GetByRole(AriaRole.Dialog);
    private ILocator ImDialog(string text) => Dialog.GetByRole(AriaRole.Button, new() { Name = text, Exact = true });

    public async Task PruefeAngebotAsync(string titel, bool verwaltet)
    {
        await Expect(Link(titel)).ToBeVisibleAsync();
        var zeile = Zeilen.Filter(new() { Has = seite.GetByRole(AriaRole.Link, new() { Name = titel, Exact = true }) });
        if (!verwaltet)
        {
            await Expect(zeile.Locator("button, a")).ToHaveCountAsync(1);
            return;
        }
        var knopf = Knopf("Aktionen für " + titel);
        await Expect(knopf).ToBeVisibleAsync();
        await knopf.PressAsync("Enter");
        await Expect(Eintraege).ToHaveTextAsync(new[] { "Öffnen", "Einrichten", "Duplizieren …", "Archivieren …", "Löschen …" });
        await seite.Keyboard.PressAsync("Escape");
        await Expect(knopf).ToBeFocusedAsync();
    }

    private async Task WaehleAsync(string text)
    {
        await Expect(Aktionen).ToBeVisibleAsync();
        await Aktionen.ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = text, Exact = true }).ClickAsync();
    }

    public Task BeginneArchivierungAsync() => WaehleAsync("Archivieren …");

    public async Task PruefeArchivierungAsync()
    {
        await BeginneArchivierungAsync();
        await Expect(Dialog.Locator("#archiv-dialog-rueckfrage")).ToContainTextAsync("Du kannst das Board unter „Boardübersicht → Archiviert“ zurückholen.");
        await ImDialog("Abbrechen").ClickAsync();
        await Expect(Aktionen).ToBeFocusedAsync();
        await Expect(Archiv(0)).ToBeVisibleAsync();
        await VerzoegereAsync("**/api/boards/altsystem/archivierung");
        await BeginneArchivierungAsync();
        await ImDialog("Archivieren").ClickAsync();
        await Expect(Archiv(1)).ToBeVisibleAsync();
        await Expect(Link("Altsystem")).ToHaveCountAsync(0);
        await Expect(Bereich.GetByText("Board „Altsystem“ archiviert.", new() { Exact = true })).ToBeVisibleAsync();
        await Knopf("Rückgängig").ClickAsync();
        await Expect(Archiv(0)).ToBeVisibleAsync();
        await Expect(Link("Altsystem")).ToBeVisibleAsync();
    }

    private Task VerzoegereAsync(string weg) => seite.RouteAsync(weg, async route =>
    {
        await seite.EvaluateAsync("() => new Promise(ok => requestAnimationFrame(() => requestAnimationFrame(() => ok())))");
        await route.ContinueAsync();
    });

    public async Task PruefeAktionAsync(string aktion)
    {
        await Expect(Aktionen).ToBeVisibleAsync();
        await Aktionen.PressAsync("Space");
        await Expect(Eintraege.First).ToBeFocusedAsync();
        var lage = await Aktionen.BoundingBoxAsync();
        Assert.That((await Eintraege.First.BoundingBoxAsync())?.Y, Is.GreaterThanOrEqualTo(lage!.Y + lage.Height - 1));
        foreach (var (taste, ziel) in new[] { ("ArrowDown", 1), ("ArrowUp", 0), ("End", 4), ("Home", 0) })
        {
            await seite.Keyboard.PressAsync(taste);
            await Expect(Eintraege.Nth(ziel)).ToBeFocusedAsync();
        }
        await seite.Keyboard.PressAsync("Tab");
        await Expect(Eintraege).ToHaveCountAsync(0);
        await Expect(Link("Entwicklung")).ToBeFocusedAsync();
        await VerzoegereAsync("**/api/boards/altsystem**");
        await WaehleAsync(aktion);
        switch (aktion)
        {
            case "Öffnen": await seite.WaitForURLAsync("**/#/board/altsystem"); break;
            case "Einrichten": await Expect(seite.Locator("#allgemein-titel")).ToHaveValueAsync("Altsystem"); break;
            case "Duplizieren …": await PruefeKopieAsync(); break;
            case "Löschen …": await PruefeLoeschenAsync("Entwicklung"); break;
            default: Assert.Fail(aktion); break;
        }
    }

    private async Task PruefeKopieAsync()
    {
        await Dialog.GetByRole(AriaRole.Textbox).FillAsync("Zweitboard");
        await ImDialog("Duplizieren").ClickAsync();
        await Expect(Dialog.GetByRole(AriaRole.Link)).ToHaveAttributeAsync("href", "#/board/zweitboard");
        await ImDialog("Schließen").ClickAsync();
        await Expect(Aktionen).ToBeFocusedAsync();
        await Expect(Link("Zweitboard")).ToBeVisibleAsync();
    }

    private async Task PruefeLoeschenAsync(string nachfolger)
    {
        await ImDialog("Abbrechen").ClickAsync();
        await Expect(Aktionen).ToBeFocusedAsync();
        await WaehleAsync("Löschen …");
        await Dialog.GetByRole(AriaRole.Textbox).FillAsync("altsystem");
        await seite.Locator("#loesch-senden").ClickAsync();
        await Expect(Link(nachfolger)).ToBeFocusedAsync();
        await Expect(Link("Altsystem")).ToHaveCountAsync(0);
    }

    public async Task PruefeEntfallAsync(string aktion)
    {
        await WaehleAsync(aktion);
        if (aktion == "Duplizieren …") await ImDialog("Duplizieren").ClickAsync();
        await PruefeEntfernungAsync();
    }

    public async Task PruefeVerlustAsync(int status)
    {
        if (status == 401) await seite.RouteAsync("**/archivierung", route => route.FulfillAsync(new() { Status = 401, Body = "{}" }));
        await ImDialog("Archivieren").ClickAsync();
        if (status == 401) await Expect(seite.Locator("#anmeldung")).ToBeVisibleAsync();
        if (status == 403)
        {
            await Expect(Zeilen.Filter(new() { HasText = "Altsystem" })).ToContainTextAsync("Bearbeiter");
            await PruefeAngebotAsync("Altsystem", false);
        }
        if (status == 404) await PruefeEntfernungAsync();
    }

    private async Task PruefeEntfernungAsync()
    {
        await Expect(Dialog).ToHaveCountAsync(0);
        await Expect(Bereich.GetByText("Das Board ist nicht mehr verfügbar. Die Liste wurde aktualisiert.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Link("Entwicklung")).ToBeVisibleAsync();
        await Expect(Bereich).Not.ToContainTextAsync("Altsystem");
    }

    public async Task LegePlanungAnAsync(bool mitKonflikt)
    {
        var neu = Knopf("Neues Board");
        await Expect(neu).ToBeVisibleAsync();
        await neu.ClickAsync();
        var titel = Dialog.GetByRole(AriaRole.Textbox);
        await Expect(titel).ToBeFocusedAsync();
        await ImDialog("Abbrechen").ClickAsync();
        await Expect(neu).ToBeFocusedAsync();
        await neu.ClickAsync();
        await VerzoegereAsync("**/api/boards");
        await ImDialog("Anlegen").ClickAsync();
        await Expect(Dialog.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Bitte einen Titel eingeben.");
        if (mitKonflikt)
        {
            await titel.FillAsync("Altsystem");
            await titel.PressAsync("Enter");
            await Expect(Dialog.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Es gibt schon ein Board unter der Adresse altsystem.");
            await Expect(titel).ToBeFocusedAsync();
        }
        await titel.FillAsync("Planung 2027");
        await titel.PressAsync("Enter");
        await seite.WaitForURLAsync("**/#/board/planung-2027");
    }
}

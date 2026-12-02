using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Anwendungsansicht(IPage seite)
{
    private ILocator Liste => seite.Locator("#anwendungen-liste");
    private ILocator Feld(string name) => seite.GetByRole(AriaRole.Dialog).GetByLabel(name, new() { Exact = true });
    private ILocator Knopf(string name) => seite.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    public async Task OeffneUeberKontoAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" }).ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
        var auswahl = seite.Locator("#signale-bereich");
        if (await auswahl.IsVisibleAsync())
        {
            await auswahl.SelectOptionAsync("#/instanz/anwendungen", new() { Timeout = 4000 });
        }
        else
        {
            await seite.GetByRole(AriaRole.Link, new() { Name = "Anwendungen", Exact = true }).ClickAsync(new() { Timeout = 4000 });
        }

        await Expect(Liste).ToBeVisibleAsync();
    }

    public Task PruefeLeeresRegisterAsync() => Expect(seite.Locator("#anwendungen-leer")).ToBeVisibleAsync();

    public async Task LegeAnAsync(Anwendungszeile anwendung)
    {
        await Knopf("+ Anwendung").ClickAsync();
        await Expect(Feld("Kürzel")).ToBeFocusedAsync();
        await Feld("Kürzel").FillAsync(anwendung.Kuerzel);
        await FuellNameUndTextAsync(anwendung);
        await Knopf("Anwendung anlegen").ClickAsync();
    }

    public async Task AendereBeiFestemKuerzelAsync(Anwendungszeile anwendung)
    {
        await Zeile(anwendung).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" ändern$") }).ClickAsync();
        await Expect(Feld("Kürzel")).ToHaveAttributeAsync("readonly", "");
        await Expect(Feld("Kürzel")).ToHaveValueAsync(anwendung.Kuerzel);
        await Expect(seite.GetByText("Das Kürzel bleibt fest. Soll die Anwendung anders heißen, lege eine neue an.",
            new() { Exact = true })).ToBeVisibleAsync();
        await FuellNameUndTextAsync(anwendung);
        await Knopf("Speichern").ClickAsync();
    }

    public async Task AendereLetzteZeilePerTastaturUndPruefeSichtbarenFokusAsync(Anwendungszeile geaendert)
    {
        var aendern = Zeile(geaendert).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" ändern$") });
        await aendern.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await Expect(Feld("Name")).ToBeFocusedAsync();
        await Feld("Name").FillAsync(geaendert.Name);
        await Feld("Name").PressAsync("Enter");
        await Expect(seite.Locator("#anwendungen-erfolg")).ToBeVisibleAsync();

        var zeile = seite.Locator("#anwendung-zeilen > li:focus");
        await Expect(zeile).ToHaveCountAsync(1);
        await Expect(zeile).ToContainTextAsync(geaendert.Name);
        var sichtbar = await zeile.EvaluateAsync<bool>(
            "z => { const r = z.getBoundingClientRect(); return r.top >= 0 && r.bottom <= window.innerHeight && z.matches(':focus-visible'); }");
        Assert.That(sichtbar, Is.True, "geänderte Zeile samt Fokusring liegt nicht im Sichtbereich");
    }

    public async Task WechsleZuBereichUndPruefeKopfAsync(string bereich)
    {
        await seite.EvaluateAsync("hash => { window.location.hash = hash; }", $"#/instanz/{bereich}");
        await Expect(seite.Locator($"#{bereich}-liste")).ToBeVisibleAsync();
        var breiten = await seite.EvaluateAsync<int[]>(
            "() => [document.documentElement.scrollWidth, window.innerWidth, Math.ceil(document.getElementById('kontoknopf').getBoundingClientRect().right)]");
        Assert.That(breiten[0], Is.LessThanOrEqualTo(breiten[1]), $"{bereich}: Dokument breiter als der Sichtbereich");
        Assert.That(breiten[2], Is.LessThanOrEqualTo(breiten[1]), $"{bereich}: Kontoknopf ragt aus dem Sichtbereich");
    }

    public async Task PruefeReinenTextAsync(Anwendungszeile anwendung)
    {
        var zeile = Zeile(anwendung);
        await Expect(zeile.GetByText(anwendung.Name, new() { Exact = true })).ToBeVisibleAsync();
        await Expect(zeile.GetByRole(AriaRole.Link)).ToHaveCountAsync(0);
        var text = anwendung.Repository;
        if (text is null)
        {
            text = "kein Repository-Text";
        }

        var textfeld = zeile.Locator("[data-repositorytext]");
        await Expect(textfeld).ToHaveTextAsync(text);
        await Expect(textfeld.Locator("*")).ToHaveCountAsync(0);
    }

    public async Task PruefeKuerzelkonfliktUndBrichAbAsync(string kuerzel, string name)
    {
        await Expect(seite.GetByText("Das Kürzel ist schon vergeben. Wähle ein anderes.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Feld("Kürzel")).ToBeFocusedAsync();
        await Expect(Feld("Kürzel")).ToHaveValueAsync(kuerzel);
        await Expect(Feld("Name")).ToHaveValueAsync(name);
        await Knopf("Abbrechen").ClickAsync();
        await Expect(Knopf("+ Anwendung")).ToBeFocusedAsync();
    }

    public async Task EntferneNachAbbruchUndBestaetigungAsync(Anwendungszeile anwendung)
    {
        var entferne = Zeile(anwendung).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" entfernen$") });
        var dialog = seite.GetByRole(AriaRole.Alertdialog);
        await entferne.ClickAsync();
        var abbruch = dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen" });
        await Expect(abbruch).ToBeFocusedAsync();
        await abbruch.ClickAsync();
        await Expect(entferne).ToBeFocusedAsync();
        await entferne.ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Entfernen", Exact = true }).ClickAsync();
        await PruefeFehltAsync(anwendung);
    }

    // 409 anwendung.verwendet (PO #108, D0004 #anwendungen-in-gebrauch): der Eintrag bleibt, die Meldung steht als Text in seiner Zeile.
    public async Task EntferneInGebrauchAsync(Anwendungszeile anwendung, string satz)
    {
        var entferne = Zeile(anwendung).GetByRole(AriaRole.Button, new() { NameRegex = new Regex(" entfernen$") });
        await entferne.ClickAsync();
        await seite.GetByRole(AriaRole.Alertdialog).GetByRole(AriaRole.Button, new() { Name = "Entfernen", Exact = true }).ClickAsync();
        var meldung = Zeile(anwendung).GetByRole(AriaRole.Alert);
        await Expect(meldung).ToHaveTextAsync("Anwendung in Gebrauch " + satz);
        await Expect(meldung.Locator("b")).ToHaveTextAsync("Anwendung in Gebrauch");
        await Expect(meldung.Locator("*")).ToHaveCountAsync(2);
        await Expect(entferne).ToBeFocusedAsync();
        await Expect(entferne).ToHaveAttributeAsync("aria-describedby", await meldung.GetAttributeAsync("id") ?? "");
        await Expect(seite.GetByRole(AriaRole.Alertdialog)).ToBeHiddenAsync();
    }

    public async Task<bool> SkriptLiefAsync() => await seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public async Task PruefeFehltAsync(Anwendungszeile anwendung)
    {
        await Expect(Liste).ToBeVisibleAsync();
        await Expect(Zeile(anwendung)).ToHaveCountAsync(0);
    }

    public async Task PruefeVerzoegertenRechtsverlustAsync(Anwendungszeile neue, Anwendungszeile bestehende)
    {
        var unterwegs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antworte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        await seite.RouteAsync("**/api/anwendungen", async route =>
        {
            if (route.Request.Method != "POST")
            {
                await route.ContinueAsync();
                return;
            }

            Interlocked.Increment(ref anfragen);
            unterwegs.TrySetResult();
            await antworte.Task;
            await route.FulfillAsync(new() { Status = 403, Json = new { fehler = "recht.fehlt" } });
        });

        try
        {
            await LegeAnAsync(neue);
            await unterwegs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Expect(Feld("Name")).ToHaveAttributeAsync("readonly", "");
            await Feld("Name").PressAsync("Enter");
            antworte.SetResult();

            await Expect(seite.GetByRole(AriaRole.Dialog)).ToBeHiddenAsync();
            await Expect(seite.GetByText("Du darfst das Register der Anwendungen nicht mehr pflegen. Nur der Superadmin ändert es. Die Liste bleibt zum Lesen.",
                new() { Exact = true })).ToBeFocusedAsync();
            await PruefeReinenTextAsync(bestehende);
            await Expect(Knopf("+ Anwendung")).ToBeHiddenAsync();
            await Expect(Liste.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
            await Expect(seite.Locator("#signale-superadmin")).ToBeHiddenAsync();
            Assert.That(Volatile.Read(ref anfragen), Is.EqualTo(1));
        }
        finally
        {
            antworte.TrySetResult();
        }
    }

    private async Task FuellNameUndTextAsync(Anwendungszeile anwendung)
    {
        await Feld("Name").FillAsync(anwendung.Name);
        var repository = anwendung.Repository;
        if (repository is null)
        {
            repository = "";
        }

        await Feld("Repository-Text").FillAsync(repository);
    }

    private ILocator Zeile(Anwendungszeile anwendung) => Liste.GetByRole(AriaRole.Listitem)
        .Filter(new() { Has = seite.GetByText(anwendung.Kuerzel, new() { Exact = true }) });
}

using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Zustaendigenauswahl(IPage seite)
{
    private const string Suche = "**/api/personen-suche?*";
    private ILocator Fenster => seite.GetByRole(AriaRole.Dialog, new() { Name = "Neue Aufgabe" });
    private ILocator Feld => seite.GetByLabel("Zuständige", new() { Exact = true });
    private ILocator Liste => Fenster.GetByRole(AriaRole.Listbox, new() { Name = "Personentreffer" });
    private ILocator Status => seite.Locator("#aufgabe-zustaendige-suchstatus");

    public Task TippeAsync(string text) => Feld.FillAsync(text);
    public Task EscapeAsync() => seite.Keyboard.PressAsync("Escape");
    public Task TabAsync() => seite.Keyboard.PressAsync("Tab");
    public Task EnterAsync() => seite.Keyboard.PressAsync("Enter");
    public Task HalteEscapeAsync(int wiederholungen, string? zwischentaste = null) => HalteTasteAsync("Escape", wiederholungen, zwischentaste);
    public Task KlickeAsync(string option) => Liste.GetByRole(AriaRole.Option, new() { Name = option, Exact = true }).ClickAsync();
    public Task SetzeBreiteAsync(int breite) => seite.SetViewportSizeAsync(breite, 640);

    public async Task TippeAmEndeAsync(string text)
    {
        await Feld.PressAsync("End");
        await Feld.PressSequentiallyAsync(text);
    }

    public async Task ZeigtTrefferAsync(params string[] treffer)
    {
        await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-autocomplete", "list");
        await Assertions.Expect(Fenster.GetByRole(AriaRole.Combobox, new() { Name = "Zuständige" })).ToBeFocusedAsync();
        await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-expanded", "true");
        var listeId = await Liste.GetAttributeAsync("id");
        Assert.That(listeId, Is.Not.Null.And.Not.Empty);
        await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-controls", listeId!);
        await Assertions.Expect(Liste.GetByRole(AriaRole.Option)).ToHaveTextAsync(treffer);
    }

    public async Task WaehleErstenMitEnterAsync()
    {
        await Feld.PressAsync("ArrowDown");
        var erster = Liste.GetByRole(AriaRole.Option).First;
        await Assertions.Expect(erster).ToHaveAttributeAsync("aria-selected", "true");
        var ersterId = await erster.GetAttributeAsync("id");
        Assert.That(ersterId, Is.Not.Null.And.Not.Empty);
        await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-activedescendant", ersterId!);
        await Feld.PressAsync("ArrowUp");
        await KeinAktiverTrefferAsync();
        await Feld.PressAsync("ArrowDown");
        await Feld.PressAsync("Enter");
    }

    public async Task AktiviereErstenUndHalteEnterAsync(int wiederholungen, string? zwischentaste = null)
    {
        await Feld.PressAsync("ArrowDown");
        await Assertions.Expect(Liste.GetByRole(AriaRole.Option).First).ToHaveAttributeAsync("aria-selected", "true");
        await HalteTasteAsync("Enter", wiederholungen, zwischentaste);
    }

    // Playwright setzt „repeat“ ab dem zweiten Niederdrücken derselben Taste, wie das Halten einer Taste es tut.
    // Mit zwischentaste wird sie nach dem ersten Niederdrücken gedrückt und losgelassen, während die gehaltene Taste unten bleibt.
    private async Task HalteTasteAsync(string taste, int wiederholungen, string? zwischentaste)
    {
        for (var druck = 0; druck < wiederholungen; druck++)
        {
            await seite.Keyboard.DownAsync(taste);
            if (druck == 0 && zwischentaste is not null)
            {
                await seite.Keyboard.DownAsync(zwischentaste);
                await seite.Keyboard.UpAsync(zwischentaste);
            }
        }

        await seite.Keyboard.UpAsync(taste);
        await seite.EvaluateAsync("() => new Promise(fertig => setTimeout(fertig, 150))");
    }

    public Task KeinAktiverTrefferAsync() => Assertions.Expect(Feld).Not.ToHaveAttributeAsync("aria-activedescendant", new System.Text.RegularExpressions.Regex(".+"));

    public async Task IstGeschlossenAsync(string feldtext, bool fokusImFeld)
    {
        await Assertions.Expect(Fenster).ToBeVisibleAsync();
        await Assertions.Expect(Liste).ToBeHiddenAsync();
        await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(Feld).ToHaveValueAsync(feldtext);
        if (fokusImFeld)
        {
            await Assertions.Expect(Feld).ToBeFocusedAsync();
        }
    }

    public Task ZeigtAnsageAsync(string text) => Assertions.Expect(Status).ToHaveTextAsync(text);

    public async Task ZeigtOptionenMitNamenAsync(params string[] namen)
    {
        foreach (var name in namen)
        {
            await Assertions.Expect(Liste.GetByRole(AriaRole.Option, new() { Name = name, Exact = true })).ToHaveCountAsync(1);
        }

        await Assertions.Expect(Liste.GetByRole(AriaRole.Option)).ToHaveCountAsync(namen.Length);
    }

    public async Task NameIstKeinMarkupAsync(string treffer)
    {
        await ZeigtTrefferAsync(treffer);
        await Assertions.Expect(Liste.Locator("img")).ToHaveCountAsync(0);
    }

    public async Task IstLeerAsync()
    {
        await Assertions.Expect(Liste).ToBeHiddenAsync();
        await Assertions.Expect(Status).ToBeEmptyAsync();
    }

    public Task ZustaendigeSindNurLesbarAsync() => Assertions.Expect(Feld).Not.ToBeEditableAsync();

    public async Task ZwanzigTrefferSindErreichbarAsync()
    {
        var optionen = Liste.GetByRole(AriaRole.Option);
        await Assertions.Expect(optionen).ToHaveCountAsync(20);
        for (var index = 0; index < 21; index++)
        {
            await Feld.PressAsync("ArrowDown");
        }

        var letzter = optionen.Last;
        await Assertions.Expect(letzter).ToHaveAttributeAsync("aria-selected", "true");
        var rechteck = await letzter.BoundingBoxAsync();
        Assert.That(rechteck, Is.Not.Null);
        var getroffen = await letzter.EvaluateAsync<bool>("element => { const r = element.getBoundingClientRect(); return element.contains(document.elementFromPoint(r.x + r.width / 2, r.y + r.height / 2)); }");
        Assert.That(getroffen, Is.True, "der letzte Treffer liegt in der sichtbaren Liste und im Dialog");
    }

    public Task LenkeSucheUmAsync(int status) => seite.RouteAsync(Suche, route =>
    {
        if (status == 0)
        {
            return route.AbortAsync();
        }

        return route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = "{}" });
    });

    public Task LiefereSucheAsync(string json) => seite.RouteAsync(Suche, route =>
        route.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = json }));

    public Task HalteAntwortZuAnAsync(string suchtext) => seite.EvaluateAsync("""
        suchtext => {
          const seite = window.kanbanE.seite;
          const frage = seite.frage;
          const freigabe = new Promise(gibFrei => { window.gibAltePersonensucheFrei = gibFrei; });
          seite.frage = async (...argumente) => {
            const antwort = await frage(...argumente);
            if (argumente[0] === "/api/personen-suche?q=" + encodeURIComponent(suchtext)) {
              window.altePersonensucheWartet = true;
              await freigabe;
              setTimeout(() => { window.altePersonensucheBeantwortet = true; }, 0);
            }
            return antwort;
          };
        }
        """, suchtext);

    public Task WarteAufAlteSucheAsync() => seite.WaitForFunctionAsync("() => window.altePersonensucheWartet === true", null, new() { Timeout = 5000 });

    public async Task GibAlteAntwortFreiAsync()
    {
        await seite.EvaluateAsync("() => window.gibAltePersonensucheFrei()");
        await seite.WaitForFunctionAsync("() => window.altePersonensucheBeantwortet === true");
    }
}

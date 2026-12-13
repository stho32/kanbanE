using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    public BoarduebersichtImBrowser Uebersicht => new(_seite);
}

internal sealed partial class BoarduebersichtImBrowser(IPage seite)
{
    private ILocator Bereich => seite.Locator("#boards-seite");
    private ILocator Zeilen => Bereich.GetByRole(AriaRole.Listitem);
    private ILocator Suche => Bereich.GetByLabel("Boards suchen");
    private ILocator Status => Bereich.GetByRole(AriaRole.Status);
    private ILocator Knopf(string name) => Bereich.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
    private ILocator Archiv(int anzahl) => Bereich.GetByRole(AriaRole.Link, new() { Name = $"Archiviert ({anzahl})" });

    public async Task PruefeArchivsucheAsync()
    {
        await Expect(Zeilen).ToHaveCountAsync(25);
        await Knopf("Mehr laden").ClickAsync();
        await Expect(Zeilen).ToHaveCountAsync(27);
        await Suche.FillAsync("Altsys");
        await Expect(Zeilen.GetByRole(AriaRole.Heading)).ToHaveTextAsync(new[] { "Altsystem" });
        await Expect(Archiv(27)).ToHaveAttributeAsync("aria-current", "page");
        Assert.That(seite.Url, Does.EndWith("#/archiv?q=Altsys"));
    }

    public async Task PruefeArchivmitteAsync()
    {
        await Expect(Zeilen.GetByRole(AriaRole.Heading)).ToHaveTextAsync(new[] { "Altsystem", "Altakte", "Archiv 2019" });
        await seite.Locator("#board-umschalter").ClickAsync();
        await Expect(seite.Locator("#board-optionen")).ToHaveAttributeAsync("aria-busy", "false");
        await PruefeLetzteZeilenAsync(seite.Locator("#board-popover"));
        await seite.Keyboard.PressAsync("Escape");
        var anker = Knopf("Aktionen für Altakte");
        foreach (var knopf in new[] { "Abbrechen", "Löschen" })
        {
            await anker.ClickAsync();
            await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Löschen …" }).ClickAsync();
            await Dialog.GetByRole(AriaRole.Textbox).FillAsync("altakte");
            await ImDialog(knopf).ClickAsync();
            if (knopf == "Abbrechen")
            {
                await Expect(anker).ToBeFocusedAsync();
                await Expect(Zeilen).ToHaveCountAsync(3);
            }
        }
        await Expect(Archiv(2)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(Zeilen.GetByRole(AriaRole.Heading)).ToHaveTextAsync(new[] { "Altsystem", "Archiv 2019" });
        await Expect(Knopf("Aktionen für Archiv 2019")).ToBeFocusedAsync();
        await Expect(Bereich.Locator("[aria-live=polite]")).ToHaveTextAsync("Board „Altakte“ gelöscht.");
    }

    public async Task PruefeReiterwechselAsync(int verzoegerung)
    {
        await Expect(Link("Entwicklung")).ToBeVisibleAsync();
        var wartet = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync("**/api/board-uebersicht?zustand=archiviert*", route =>
        {
            wartet.SetResult(route);
            return Task.CompletedTask;
        }, new() { Times = 1 });
        await Archiv(0).PressAsync("Enter");
        var alt = await wartet.Task.WaitAsync(TimeSpan.FromSeconds(8));
        Assert.That(alt.Request.Url, Does.EndWith("seite=1&proSeite=25"));
        await Bereich.GetByText("Aktiv", new() { Exact = true }).PressAsync("Enter");
        await Expect(Link("Entwicklung")).ToBeVisibleAsync();
        await Task.Delay(verzoegerung);
        await seite.RunAndWaitForRequestFinishedAsync(() => alt.FulfillAsync(new() { Status = 503 }),
            new() { Predicate = r => r.Url == alt.Request.Url });
        await seite.EvaluateAsync("() => new Promise(ok => requestAnimationFrame(() => requestAnimationFrame(() => ok())))");
        await Expect(Link("Entwicklung")).ToBeVisibleAsync();
        await Expect(seite.Locator("#boards-fehler")).ToBeEmptyAsync();
        await seite.GoBackAsync();
        await Expect(Archiv(0)).ToHaveAttributeAsync("aria-current", "page");
        await seite.RouteAsync("**/api/board-uebersicht?*", route => route.FulfillAsync(new() { Status = 401 }));
        await Suche.FillAsync("Altsys");
        await Expect(seite.Locator("form#anmeldung")).ToBeVisibleAsync();
    }

    public async Task PruefeArchivangebotAsync(bool erlaubt)
    {
        await Expect(Archiv(erlaubt ? 2 : 0)).ToHaveAttributeAsync("aria-current", "page");
        if (!erlaubt)
        {
            await Expect(Bereich.GetByText("Kein archiviertes Board.")).ToBeVisibleAsync();
            await Expect(Zeilen).ToHaveCountAsync(0);
            return;
        }
        foreach (var titel in new[] { "Altsystem", "Loeschprobe" })
        {
            await Knopf("Aktionen für " + titel).ClickAsync();
            await Expect(Eintraege).ToHaveTextAsync(new[] { "Zurückholen", "Löschen …" });
            await seite.Keyboard.PressAsync("Escape");
        }
    }

    public async Task PruefeArchivReiterAsync()
    {
        await Expect(Archiv(2)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(Zeilen).ToHaveCountAsync(2);
        foreach (var (titel, zahl) in new[] { ("Altsystem", "3"), ("Altakte", "0") })
        {
            var zeile = Zeilen.Filter(new() { HasText = titel });
            await Expect(zeile.GetByRole(AriaRole.Heading)).ToHaveTextAsync(titel);
            await Expect(zeile).ToContainTextAsync("Archiviert von Mira Imhof (mi) am ");
            await Expect(zeile.Locator("dt:text-is('Karten gesamt') + dd")).ToHaveTextAsync(zahl);
            await Expect(zeile.GetByRole(AriaRole.Link)).ToHaveCountAsync(0);
        }
        await Bereich.GetByText("Aktiv", new() { Exact = true }).PressAsync("Enter");
        await Expect(Link("Entwicklung")).ToBeVisibleAsync();
        await Archiv(2).PressAsync("Enter");
        await Expect(Archiv(2)).ToHaveAttributeAsync("aria-current", "page");
        await WaehleAsync("Zurückholen");
        await Expect(Archiv(1)).ToBeVisibleAsync();
        await Expect(Bereich.GetByText("Board „Altsystem“ ist wieder da.")).ToBeVisibleAsync();
        await Expect(Bereich.GetByRole(AriaRole.Link, new() { Name = "Board öffnen" })).ToHaveAttributeAsync("href", "#/board/altsystem");
        await Bereich.GetByText("Aktiv", new() { Exact = true }).ClickAsync();
        await Expect(Link("Altsystem")).ToBeVisibleAsync();
        await Archiv(1).ClickAsync();
        await Expect(Archiv(1)).ToHaveAttributeAsync("aria-current", "page");
        await Knopf("Aktionen für Altakte").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Löschen …" }).ClickAsync();
        await Dialog.GetByRole(AriaRole.Textbox).FillAsync("altakte");
        await seite.Locator("#loesch-senden").ClickAsync();
        await Expect(Archiv(0)).ToBeVisibleAsync();
        await Expect(Bereich.GetByText("Kein archiviertes Board.")).ToBeVisibleAsync();
        await Expect(seite.Locator("#boards-titel")).ToBeFocusedAsync();
    }

    public async Task OeffneAlleAsync(int archivierte)
    {
        var popover = seite.Locator("#board-popover");
        var alle = popover.GetByText("Alle Boards", new() { Exact = true });
        await Expect(alle).ToBeVisibleAsync();
        if (archivierte > 0)
        {
            await PruefeLetzteZeilenAsync(popover);
            await alle.ClickAsync();
        }
        else
        {
            await seite.Keyboard.PressAsync("ArrowDown");
            await Expect(alle).ToBeFocusedAsync();
            await seite.Keyboard.PressAsync("Enter");
        }
        await Expect(popover).ToBeHiddenAsync();
        await PruefeEinstiegAsync();
    }

    private static async Task PruefeLetzteZeilenAsync(ILocator popover)
    {
        var letzte = await popover.EvaluateAsync<string[]>("""
            element => Array.from(element.querySelectorAll('button, a, [role=option]'))
              .filter(e => e.getBoundingClientRect().height > 0)
              .sort((a, b) => a.getBoundingClientRect().top - b.getBoundingClientRect().top)
              .slice(-1).map(e => e.textContent.trim())
            """);
        await Expect(popover.GetByRole(AriaRole.Option, new() { Name = "Archivierte Boards" })).ToHaveCountAsync(0);
        Assert.That(letzte, Is.EqualTo(new[] { "Alle Boards" }));
    }

    public async Task PruefeEinstiegAsync()
    {
        await Expect(Bereich.GetByRole(AriaRole.Heading, new() { Name = "Boardübersicht" })).ToBeFocusedAsync();
        await Expect(Bereich.GetByText("Aktiv", new() { Exact = true })).ToHaveAttributeAsync("aria-current", "page");
        Assert.That(seite.Url, Does.EndWith("#/boards"));
    }

    public async Task PruefeListeUndSucheAsync()
    {
        await Expect(Status).ToHaveTextAsync("25 Boards angezeigt");
        await Expect(Zeilen).ToHaveCountAsync(25);
        await Expect(Bereich.GetByText("Die Kartenzahl umfasst auch archivierte Karten.")).ToBeVisibleAsync();
        await Expect(Zeilen.First).ToContainTextAsync("Bearbeiter");
        await Expect(Zeilen.First.GetByRole(AriaRole.Link)).ToHaveTextAsync("Bau");
        var alt = Zeilen.Nth(1);
        await Expect(alt.GetByRole(AriaRole.Link)).ToHaveAttributeAsync("href", "#/board/altsystem");
        foreach (var text in new[] { "Altsystem", "Adresse: altsystem", "Administrator", "3", "altsystem" })
        {
            await Expect(alt.GetByText(text, new() { Exact = true }).First).ToBeVisibleAsync();
        }
        await Knopf("Mehr laden").ClickAsync();
        await Expect(Zeilen).ToHaveCountAsync(27);
        await Expect(Zeilen.Nth(25).GetByRole(AriaRole.Link)).ToBeFocusedAsync();
        await Expect(Knopf("Mehr laden")).ToBeHiddenAsync();
        await Expect(Bereich).Not.ToContainTextAsync("Geheim");
        await Expect(Zeilen.Filter(new() { HasText = "Planung" })).ToContainTextAsync("Nie benutzt");
        var sortierung = Bereich.GetByLabel("Sortieren nach");
        await sortierung.FocusAsync();
        await sortierung.SelectOptionAsync("titel");
        await Expect(Zeilen).ToHaveCountAsync(25);
        await Expect(sortierung).ToBeFocusedAsync();
        await Expect(Zeilen.GetByRole(AriaRole.Link)).ToHaveTextAsync(new[] { "Altsystem", "Bau", "Entwicklung", "Planung" }
            .Concat(Enumerable.Range(1, 23).Select(i => $"Zusatz {i}").Order(StringComparer.Ordinal).Take(21)));
        await Suche.FillAsync("Geheim");
        await Expect(Status).ToHaveTextAsync("Keine Boards für „Geheim“ gefunden.");
        await Expect(Zeilen).ToHaveCountAsync(0);
        await Knopf("Suche leeren").ClickAsync();
        await Expect(Zeilen).ToHaveCountAsync(25);
        await Expect(Zeilen.First.GetByRole(AriaRole.Link)).ToHaveTextAsync("Altsystem");
        await Suche.FillAsync("Alt");
        await Expect(Zeilen.GetByRole(AriaRole.Link)).ToHaveTextAsync(new[] { "Altsystem" });
        await Expect(Bereich.GetByText("Reihenfolge: beste Treffer zuerst")).ToBeVisibleAsync();
    }

    public async Task PruefeArchivUndVerlaufAsync(int anzahl = 1)
    {
        var vorher = seite.Url;
        var suche = await Suche.InputValueAsync();
        await Archiv(anzahl).ClickAsync();
        await Expect(Archiv(anzahl)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(seite.Locator("#boards-titel")).ToBeFocusedAsync();
        Assert.That(seite.Url, Does.EndWith("#/archiv"));
        await seite.GoBackAsync();
        await Expect(Bereich.GetByText("Aktiv", new() { Exact = true })).ToHaveAttributeAsync("aria-current", "page");
        await Expect(Archiv(anzahl)).ToBeVisibleAsync();
        await Expect(Suche).ToHaveValueAsync(suche);
        Assert.That(seite.Url, Is.EqualTo(vorher));
        await seite.GoForwardAsync();
        await Expect(Archiv(anzahl)).ToHaveAttributeAsync("aria-current", "page");
        await Expect(seite.Locator("#boards-titel")).ToBeFocusedAsync();
    }

    public async Task PruefeLeerAsync()
    {
        await Expect(Archiv(0)).ToBeVisibleAsync();
        await Expect(Status).ToHaveTextAsync("Kein Board gefunden.");
        await Expect(Bereich.GetByText("Lege ein neues Board an, um loszulegen.")).ToBeVisibleAsync();
    }

    private const string Leseweg = "**/api/board-uebersicht?*";
    private const string Fremdtext = "<img src=x onerror=alert(1)>";

    public async Task PruefeLadezustaendeAsync(int verzoegerung)
    {
        var anfragen = new List<string>();
        var dialoge = 0;
        seite.Dialog += async (_, dialog) => { dialoge++; await dialog.DismissAsync(); };
        await seite.RouteAsync(Leseweg, async route =>
        {
            anfragen.Add(route.Request.Method + " " + new Uri(route.Request.Url).Query);
            var nummer = anfragen.Count;
            await Task.Delay(verzoegerung);
            switch (nummer)
            {
                case 1: await AntworteAsync(route, Fremdtext, 25); break;
                case 2: await route.FulfillAsync(new() { Status = 503 }); break;
                case 3: await route.AbortAsync(); break;
                case 4: await AntworteAsync(route, "Nachtrag"); break;
                default: await route.FulfillAsync(new() { Status = 401 }); break;
            }
        });
        await seite.EvaluateAsync("() => location.hash = '#/boards'");
        if (verzoegerung > 0) await Expect(Status).ToHaveTextAsync("Boards werden geladen …");
        await Expect(Zeilen).ToHaveCountAsync(25);
        await Expect(Zeilen.First.GetByRole(AriaRole.Link)).ToHaveTextAsync(Fremdtext);
        Assert.That(await Bereich.Locator("img").CountAsync(), Is.Zero);
        Assert.That(dialoge, Is.Zero);
        Assert.That(await Bereich.EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth"), Is.True);
        await Knopf("Mehr laden").EvaluateAsync("b => { b.click(); b.click(); }");
        if (verzoegerung > 0) await Expect(Status).ToHaveTextAsync("Weitere Boards werden geladen …");
        for (var versuch = 2; versuch <= 3; versuch++)
        {
            await Expect(Bereich.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Boards konnten nicht geladen werden.");
            await Expect(Zeilen).ToHaveCountAsync(25);
            Assert.That(anfragen, Has.Count.EqualTo(versuch));
            await Knopf("Erneut versuchen").ClickAsync();
        }
        await Expect(Zeilen.Last.GetByRole(AriaRole.Link)).ToHaveTextAsync("Nachtrag");
        await Expect(Zeilen).ToHaveCountAsync(26);
        Assert.That(anfragen.Skip(1), Is.All.EqualTo("GET ?zustand=aktiv&sortierung=zuletzt&seite=2&proSeite=25"));
        await Suche.FillAsync("Ende");
        await Expect(seite.GetByText("Deine Sitzung ist abgelaufen.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(seite.Locator("form#anmeldung")).ToBeVisibleAsync();
        await Expect(Bereich).ToBeHiddenAsync();
    }

    public async Task PruefeSuchwechselAsync()
    {
        await Expect(Zeilen).ToHaveCountAsync(1);
        var alt = new TaskCompletionSource<IRoute>(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync(Leseweg, route =>
        {
            if (route.Request.Url.Contains("q=Alt")) return AntworteAsync(route, "Altsystem");
            alt.SetResult(route);
            return Task.CompletedTask;
        });
        await Suche.FillAsync("Bau");
        var erste = await alt.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Suche.FillAsync("Alt");
        await Expect(Zeilen.GetByRole(AriaRole.Link)).ToHaveTextAsync("Altsystem");
        await seite.RunAndWaitForRequestFinishedAsync(() => AntworteAsync(erste, "Bau"), new() { Predicate = r => r.Url == erste.Request.Url });
        await seite.EvaluateAsync("() => new Promise(ok => requestAnimationFrame(() => requestAnimationFrame(() => ok())))");
        await Expect(Zeilen.GetByRole(AriaRole.Link)).ToHaveTextAsync("Altsystem");
        await Expect(Suche).ToBeFocusedAsync();
    }

    private static Task AntworteAsync(IRoute route, string titel, int anzahl = 1)
    {
        var boards = Enumerable.Range(1, anzahl).Select(i => new { titel, slug = $"test-{i}", rolle = "administrator", karten = 3, kennung = "alt" });
        return route.FulfillAsync(new() { Json = new { boards, weiter = anzahl == 25, archivierte = 1 } });
    }
}

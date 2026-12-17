using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    public async Task LoescheBoardMitBestaetigungAsync(string titel, string slug, bool ausArchiv, string? folgezeile = null)
    {
        var ausloeser = Loeschausloeser(titel, ausArchiv);
        var dialog = await OeffneLoeschdialogAsync(ausloeser);
        var feld = Loeschadresse(dialog);
        var loeschen = Loeschknopf(dialog);
        await Assertions.Expect(dialog.GetByText("3 Karten liegen auf diesem Board.", new() { Exact = false })).ToBeVisibleAsync();
        await Assertions.Expect(dialog.GetByText("2 Aufgaben liegen nur hier", new() { Exact = false })).ToBeVisibleAsync();
        await Assertions.Expect(feld).ToBeFocusedAsync();
        foreach (var falsch in new[] { "Altsystem", "altsystem ", "altsyste", "bau" })
        {
            await feld.FillAsync(falsch);
            await Assertions.Expect(loeschen).ToBeDisabledAsync();
        }

        await feld.PressAsync("Escape");
        await Assertions.Expect(dialog).ToBeHiddenAsync();
        await Assertions.Expect(ausloeser).ToBeFocusedAsync();
        Assert.That(ApiAnfragen, Has.None.EqualTo($"DELETE /api/boards/{slug}"));
        await OeffneLoeschdialogAsync(ausloeser);
        await feld.FillAsync(slug);
        await BetaetigeMitEnterAsync(dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true }));
        await Assertions.Expect(dialog).ToBeHiddenAsync();
        await Assertions.Expect(ausloeser).ToBeFocusedAsync();
        Assert.That(ApiAnfragen, Has.None.EqualTo($"DELETE /api/boards/{slug}"));
        await OeffneLoeschdialogAsync(ausloeser);
        await Assertions.Expect(feld).ToBeFocusedAsync();
        await Assertions.Expect(feld).ToHaveValueAsync("");
        Assert.That(await dialog.EvaluateAsync<bool>("dialog => dialog.scrollWidth <= dialog.clientWidth"), Is.True);
        await feld.FillAsync(slug);
        await feld.PressAsync("Enter");
        Assert.That(ApiAnfragen, Has.None.EqualTo($"DELETE /api/boards/{slug}"));
        await BestaetigeMitGehaltenemDoppelaufrufAsync(dialog, loeschen, slug);

        await Assertions.Expect(dialog).ToBeHiddenAsync();
        await Assertions.Expect(_seite.GetByText($"Board „{titel}“ gelöscht.", new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(_seite.GetByRole(AriaRole.Button, new() { Name = "Rückgängig", Exact = true })).ToHaveCountAsync(0);
        Assert.That(ApiAnfragen.Count(anfrage => anfrage == $"DELETE /api/boards/{slug}"), Is.EqualTo(1));
        var angesagt = _seite.Locator("[role=status], [aria-live=polite]").Filter(new() { HasText = $"Board „{titel}“ gelöscht." });
        await Assertions.Expect(angesagt.First).ToBeAttachedAsync();
        if (ausArchiv)
        {
            // Die Löschmeldung erscheint vor dem Nachlesen der Archivliste.
            await PruefeArchivfokusNachDemLoeschenAsync(titel, folgezeile);
        }

        Assert.That(await _seite.EvaluateAsync<string>("document.activeElement.tagName"), Is.Not.EqualTo("BODY"));
        Assert.That(await _seite.EvaluateAsync<bool>("document.documentElement.scrollWidth <= document.documentElement.clientWidth"), Is.True,
            "kein waagerechtes Scrollen");
        Assert.That(Konsolenfehler, Is.Empty);
        if (ausArchiv)
        {
            await PruefeArchivImUmschalterAsync(folgezeile);
            return;
        }

        Assert.That(new Uri(_seite.Url).Fragment, Is.EqualTo("#/"));
        await BetaetigeMitEnterAsync(_seite.Locator("#board-umschalter"));
        await Assertions.Expect(_seite.GetByRole(AriaRole.Option, new() { Name = titel })).ToHaveCountAsync(0);
        await _seite.Keyboard.PressAsync("Escape");
        await OeffneHashAsync($"#/board/{slug}");
        await PruefeBoardNichtGefundenAsync();
    }

    private async Task PruefeArchivfokusNachDemLoeschenAsync(string titel, string? folgezeile)
    {
        Assert.That(new Uri(_seite.Url).Fragment, Is.EqualTo("#/archiv"));
        await Assertions.Expect(Loeschausloeser(titel, true)).ToHaveCountAsync(0);
        if (folgezeile is null)
        {
            await Assertions.Expect(_seite.Locator("#boards-leer")).ToBeVisibleAsync();
            await Assertions.Expect(_seite.Locator("#boards-titel")).ToBeFocusedAsync();
            return;
        }

        await Assertions.Expect(Loeschausloeser(folgezeile, true)).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#boards-archiv")).ToHaveTextAsync("Archiviert (1)");
    }

    private async Task PruefeArchivImUmschalterAsync(string? folgezeile)
    {
        if (folgezeile is null)
        {
            await PruefeArchivFehltImUmschalterAsync();
            return;
        }

        await BetaetigeMitEnterAsync(_seite.Locator("#board-umschalter"));
        await Assertions.Expect(_seite.Locator("#board-optionen")).ToHaveAttributeAsync("aria-busy", "false");
        await Assertions.Expect(_seite.GetByRole(AriaRole.Option, new() { Name = "Archivierte Boards" })).ToHaveCountAsync(0);
    }

    private async Task BestaetigeMitGehaltenemDoppelaufrufAsync(ILocator dialog, ILocator loeschen, string slug)
    {
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _seite.RouteAsync($"**/api/boards/{slug}", async route =>
        {
            if (route.Request.Method == "DELETE")
            {
                await freigabe.Task.WaitAsync(TimeSpan.FromSeconds(15));
            }

            await route.ContinueAsync();
        });
        try
        {
            await BetaetigeMitEnterAsync(loeschen);
            await Assertions.Expect(dialog.GetByText("Board wird gelöscht …", new() { Exact = true })).ToBeVisibleAsync();
            await Assertions.Expect(loeschen).ToBeFocusedAsync();
            await loeschen.PressAsync("Enter");
            await loeschen.DispatchEventAsync("click");
            await loeschen.PressAsync("Tab");
            await Assertions.Expect(loeschen).ToBeFocusedAsync();
            await loeschen.PressAsync("Shift+Tab");
            await Assertions.Expect(loeschen).ToBeFocusedAsync();
        }
        finally
        {
            freigabe.TrySetResult();
        }
    }

    public async Task PruefeLoeschwiederholungAsync(string slug, int status)
    {
        var folgenFreigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pfad = $"**/api/boards/{slug}";
        await _seite.RouteAsync(pfad + "/loeschfolgen", async route =>
        {
            await folgenFreigabe.Task.WaitAsync(TimeSpan.FromSeconds(15));
            await route.ContinueAsync();
        }, new() { Times = 1 });
        await _seite.RouteAsync(pfad, route => AntworteAufLoeschversuchAsync(route, status));

        var dialog = await OeffneLoeschdialogAsync(Loeschausloeser("Altsystem", false));
        try
        {
            await Assertions.Expect(dialog.GetByText("Folgen werden geladen …", new() { Exact = true })).ToBeVisibleAsync();
            await Assertions.Expect(dialog.GetByText("0 Karten", new() { Exact = true })).ToHaveCountAsync(0);
        }
        finally
        {
            folgenFreigabe.TrySetResult();
        }

        var feld = Loeschadresse(dialog);
        await feld.FillAsync(slug);
        await BetaetigeMitEnterAsync(Loeschknopf(dialog));
        var meldung = dialog.GetByRole(AriaRole.Alert);
        await Assertions.Expect(meldung).ToHaveTextAsync("Das Löschen konnte nicht bestätigt werden. Das Board kann trotzdem gelöscht worden sein.");
        await BetaetigeMitEnterAsync(dialog.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true }));
        await Assertions.Expect(feld).ToHaveValueAsync("");
        await Assertions.Expect(Loeschknopf(dialog)).ToBeDisabledAsync();
        Assert.That(ApiAnfragen.Count(anfrage => anfrage == $"GET /api/boards/{slug}/loeschfolgen"), Is.EqualTo(2));
        Assert.That(ApiAnfragen.Count(anfrage => anfrage == $"DELETE /api/boards/{slug}"), Is.EqualTo(1));
    }

    private static Task AntworteAufLoeschversuchAsync(IRoute route, int status)
    {
        if (route.Request.Method == "DELETE")
        {
            return AntworteMitArchivfehlerAsync(route, status);
        }

        return route.ContinueAsync();
    }

    public async Task PruefeLoeschzoneFehltAsync(string slug)
    {
        await OeffneHashAsync($"#/board/{slug}/allgemein");
        await Assertions.Expect(_seite.GetByText("Du darfst den Titel dieses Boards nicht ändern.", new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(_seite.GetByRole(AriaRole.Region, new() { Name = "Gefahrenzone", Exact = true })).ToHaveCountAsync(0);
    }

    public async Task PruefeKeineLoeschaktionImArchivAsync()
    {
        await OeffneHashAsync("#/archiv");
        await Assertions.Expect(_seite.Locator("#boards-leer")).ToBeVisibleAsync();
        await Assertions.Expect(_seite.Locator("#boards-liste button")).ToHaveCountAsync(0);
    }

    public async Task PruefeLoeschfehlerAsync(string slug, bool folgen, int status, string code, string meldung)
    {
        var pfad = $"**/api/boards/{slug}";
        if (folgen) pfad += "/loeschfolgen";
        await _seite.RouteAsync(pfad, async route =>
        {
            if (!folgen && route.Request.Method != "DELETE")
            {
                await route.ContinueAsync();
                return;
            }

            if (status == 0)
            {
                await route.AbortAsync();
                return;
            }

            var body = JsonSerializer.Serialize(new { fehler = code });
            await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = body });
        });
        if (status == 401 && folgen)
        {
            await BetaetigeMitEnterAsync(Loeschausloeser("Altsystem", false));
            await Assertions.Expect(AnmeldeformularLocator).ToBeVisibleAsync();
            return;
        }

        var dialog = await OeffneLoeschdialogAsync(Loeschausloeser("Altsystem", false));
        if (!folgen)
        {
            await Loeschadresse(dialog).FillAsync(slug);
            await BetaetigeMitEnterAsync(Loeschknopf(dialog));
        }

        if (status == 401)
        {
            await Assertions.Expect(dialog).ToBeHiddenAsync();
            await Assertions.Expect(AnmeldeformularLocator).ToBeVisibleAsync();
            return;
        }

        var fehler = dialog.GetByRole(AriaRole.Alert);
        await Assertions.Expect(fehler).ToHaveTextAsync(meldung);
        await Assertions.Expect(fehler).ToBeFocusedAsync();
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        var erneut = dialog.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });
        var darfWiederholen = status == 0 || status >= 500;
        if (darfWiederholen)
        {
            await Assertions.Expect(erneut).ToBeVisibleAsync();
        }
        else
        {
            await Assertions.Expect(erneut).ToHaveCountAsync(0);
        }
    }

    public async Task PruefeLoeschtitelBleibtTextAsync(string titel, string slug)
    {
        var dialog = await OeffneLoeschdialogAsync(Loeschausloeser(titel, false));
        await Assertions.Expect(dialog.GetByText(titel, new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(dialog.Locator("img")).ToHaveCountAsync(0);
        await Assertions.Expect(dialog.GetByText("Keine Karten.", new() { Exact = false })).ToBeVisibleAsync();
        await Assertions.Expect(dialog.GetByText("bleibt ohne Board bestehen", new() { Exact = false })).ToHaveCountAsync(0);
        await Loeschadresse(dialog).FillAsync(slug);
        await BetaetigeMitEnterAsync(Loeschknopf(dialog));
        var hinweis = _seite.Locator("#archiv-hinweistext");
        await Assertions.Expect(hinweis).ToHaveTextAsync($"Board „{titel}“ gelöscht.");
        await Assertions.Expect(hinweis.Locator("img")).ToHaveCountAsync(0);
        Assert.That(await _seite.EvaluateAsync<string>("typeof window.__x"), Is.EqualTo("undefined"));
    }
    public async Task OeffneGemeinsameKarteFuerLoeschprobeAsync(Guid aufgabe, string weiteresBoard)
    {
        await OeffneHashAsync($"#/board/bau/aufgabe/{aufgabe:D}");
        var dialog = _seite.Locator("#aufgabe-fenster");
        await Assertions.Expect(dialog.GetByText(weiteresBoard, new() { Exact = true })).ToBeVisibleAsync();
        Assert.That(_seite.Url, Does.Contain(aufgabe.ToString()).IgnoreCase);
    }

    public async Task PruefeBoardFehltBeiDerOffenenKarteAsync(string titel)
    {
        var dialog = _seite.Locator("#aufgabe-fenster");
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        await Assertions.Expect(dialog.GetByText(titel, new() { Exact = true })).ToHaveCountAsync(0);
    }

    private ILocator Loeschausloeser(string titel, bool ausArchiv)
    {
        var name = "Board löschen …";
        if (ausArchiv)
        {
            name = $"Aktionen für {titel}";
        }

        return _seite.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
    }

    private async Task<ILocator> OeffneLoeschdialogAsync(ILocator knopf)
    {
        await BetaetigeMitEnterAsync(knopf);
        if (await knopf.GetAttributeAsync("aria-haspopup") == "menu")
        {
            await BetaetigeMitEnterAsync(_seite.GetByRole(AriaRole.Menuitem, new() { Name = "Löschen …" }));
        }
        var dialog = _seite.GetByRole(AriaRole.Dialog, new() { Name = "Board löschen", Exact = true });
        await Assertions.Expect(dialog).ToBeVisibleAsync();
        return dialog;
    }

    private static ILocator Loeschadresse(ILocator dialog) => dialog.GetByLabel("Adresse zum Bestätigen eintippen");

    private static ILocator Loeschknopf(ILocator dialog) =>
        dialog.GetByRole(AriaRole.Button, new() { Name = "Löschen", Exact = true });
}

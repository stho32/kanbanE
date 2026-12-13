using Microsoft.Playwright;
using System.Text.Json;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    public Task StelleArchivansichtEinAsync(int breite) => _seite.SetViewportSizeAsync(breite, 800);

    public async Task ArchiviereDasBoardAsync(string titel)
    {
        var rueckfrage = await OeffneArchivierungsdialogAsync(titel);
        await Assertions.Expect(rueckfrage.Locator("#archiv-dialog-rueckfrage")).ToContainTextAsync("Du kannst das Board unter „Boardübersicht → Archiviert“ zurückholen.");
        await BetaetigeMitEnterAsync(rueckfrage.GetByRole(AriaRole.Button, new() { Name = "Archivieren", Exact = true }));
        await Assertions.Expect(_seite.GetByText($"Board „{titel}“ archiviert.", new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(_seite.GetByRole(AriaRole.Button, new() { Name = "Rückgängig", Exact = true })).ToBeVisibleAsync();
    }

    public async Task MacheArchivierungRueckgaengigAsync(string titel)
    {
        await BetaetigeMitEnterAsync(_seite.GetByRole(AriaRole.Button, new() { Name = "Rückgängig", Exact = true }));
        await Assertions.Expect(_seite.Locator("#archiv-hinweistext")).ToHaveTextAsync($"Board „{titel}“ ist wieder da.");
        await BetaetigeMitEnterAsync(_seite.Locator("#board-umschalter"));
        await Assertions.Expect(_seite.GetByRole(AriaRole.Option, new() { Name = titel, Exact = true })).ToBeVisibleAsync();
    }

    public async Task BrichDieRueckfrageZumArchivierenAbAsync(string titel)
    {
        var rueckfrage = await OeffneArchivierungsdialogAsync(titel);
        await rueckfrage.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true }).PressAsync("Escape");

        await Assertions.Expect(rueckfrage).ToBeHiddenAsync();
        await Assertions.Expect(Archivierungsausloeser()).ToBeFocusedAsync();
        Assert.That(ApiAnfragen, Has.None.StartWith("PUT /api/boards/altsystem/archivierung"));
    }

    public async Task OeffneArchivUeberDenBoardumschalterAsync(string archivierterTitel, int anzahl)
    {
        await BetaetigeMitEnterAsync(_seite.Locator("#board-umschalter"));
        await Assertions.Expect(_seite.Locator("#board-optionen")).ToHaveAttributeAsync("aria-busy", "false");
        await Assertions.Expect(_seite.GetByRole(AriaRole.Option, new() { Name = "Archivierte Boards" })).ToHaveCountAsync(0);
        await Assertions.Expect(_seite.GetByRole(AriaRole.Option, new() { Name = archivierterTitel, Exact = true })).ToHaveCountAsync(0);
        var anzahlOptionen = await _seite.Locator("#board-optionen").GetByRole(AriaRole.Option).CountAsync();
        for (var index = 0; index < Math.Max(1, anzahlOptionen); index++) await _seite.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(_seite.Locator("#board-alle")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Enter");
        var reiter = _seite.GetByRole(AriaRole.Link, new() { Name = $"Archiviert ({anzahl})", Exact = true });
        await BetaetigeMitEnterAsync(reiter);
        await Assertions.Expect(_seite.Locator("#boards-archiv")).ToHaveAttributeAsync("aria-current", "page");
        await Assertions.Expect(_seite.Locator("#boards-titel")).ToBeFocusedAsync();
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= document.documentElement.clientWidth"), Is.True);
    }

    public async Task HoleDasBoardAusDemArchivAsync(string titel, int anzahl)
    {
        var karten = _seite.Locator("#boards-liste dt:text-is('Karten gesamt') + dd");
        await Assertions.Expect(karten).ToHaveTextAsync(anzahl.ToString());
        await Assertions.Expect(karten).ToBeVisibleAsync();
        await BetaetigeMitEnterAsync(_seite.GetByRole(AriaRole.Button, new() { Name = $"Aktionen für {titel}" }));
        var zurueckholen = _seite.GetByRole(AriaRole.Menuitem, new() { Name = "Zurückholen" });
        await HoleMitGehaltenerAntwortZurueckAsync(zurueckholen);
        await Assertions.Expect(_seite.Locator("#boards-liste li")).ToHaveCountAsync(0);
        await Assertions.Expect(_seite.Locator("#boards-leer")).ToHaveTextAsync("Kein archiviertes Board.");
        await Assertions.Expect(_seite.GetByText($"Board „{titel}“ ist wieder da.", new() { Exact = true })).ToBeVisibleAsync();
        await BetaetigeMitEnterAsync(_seite.GetByRole(AriaRole.Link, new() { Name = "Board öffnen", Exact = true }));
        await Boardsicht.ZeigtTitelAsync(titel);
    }

    public async Task PruefeBoardNichtGefundenAsync()
    {
        await Assertions.Expect(_seite.GetByRole(AriaRole.Heading, new() { Name = "Board nicht gefunden", Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(_seite.GetByText("Unter dieser Adresse gibt es kein Board, das du sehen kannst.", new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(_seite.GetByRole(AriaRole.Link, new() { Name = "Zur Startseite", Exact = true })).ToBeVisibleAsync();
        Assert.That(Konsolenfehler, Is.Empty);
    }

    public async Task PruefeFehlerBeimZurueckholenAsync(string titel, int antwortstatus)
    {
        if (antwortstatus is 403 or 404)
        {
            await _seite.RouteAsync("**/api/board-uebersicht?*", route => route.FulfillAsync(new()
            {
                Json = new { boards = Array.Empty<object>(), weiter = false, archivierte = 0 }
            }));
        }
        await _seite.RouteAsync("**/api/boards/altsystem/archivierung", route => AntworteMitArchivfehlerAsync(route, antwortstatus),
            new() { Times = 1 });
        var zeile = _seite.Locator("#boards-liste li").Filter(new() { HasText = titel });
        await BetaetigeMitEnterAsync(zeile.GetByRole(AriaRole.Button, new() { Name = $"Aktionen für {titel}" }));
        await BetaetigeMitEnterAsync(_seite.GetByRole(AriaRole.Menuitem, new() { Name = "Zurückholen" }));
        if (antwortstatus == 401)
        {
            await Assertions.Expect(_seite.Locator("form#anmeldung")).ToBeVisibleAsync();
            return;
        }
        if (antwortstatus is 403 or 404)
        {
            await Assertions.Expect(zeile).ToHaveCountAsync(0);
            await Assertions.Expect(_seite.Locator("#boards-leer")).ToBeVisibleAsync();
            await Assertions.Expect(_seite.GetByRole(AriaRole.Link, new() { Name = "Board öffnen" })).ToHaveCountAsync(0);
            if (antwortstatus == 404) await Assertions.Expect(_seite.Locator("#boards-hinweistext")).ToHaveTextAsync("Das Board ist nicht mehr im Archiv.");
            else await Assertions.Expect(_seite.Locator("#boards-aktionsfehler")).ToBeVisibleAsync();
            return;
        }

        const string unbestaetigt = "Das Zurückholen konnte nicht bestätigt werden. Das Board kann trotzdem bereits zurückgeholt worden sein.";
        await Assertions.Expect(zeile.GetByRole(AriaRole.Alert)).ToHaveTextAsync(unbestaetigt);
        var erneut = zeile.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });
        await Assertions.Expect(erneut).ToBeFocusedAsync();
        await BetaetigeMitEnterAsync(erneut);
        await Assertions.Expect(zeile).ToHaveCountAsync(0);
        await Assertions.Expect(_seite.Locator("#boards-hinweistext")).ToHaveTextAsync($"Board „{titel}“ ist wieder da.");
    }

    private static Task AntworteMitArchivfehlerAsync(IRoute route, int antwortstatus)
    {
        if (antwortstatus == 0)
        {
            return route.AbortAsync();
        }

        return route.FulfillAsync(new() { Status = antwortstatus, ContentType = "application/json", Body = "{}" });
    }

    public async Task PruefeLadenWiederholenUndBlaetternImArchivAsync(string titel)
    {
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aufrufe = 0;
        await _seite.RouteAsync(adresse => adresse.Contains("/api/board-uebersicht?zustand=archiviert", StringComparison.Ordinal), async route =>
        {
            if (Interlocked.Increment(ref aufrufe) == 1)
            {
                await freigabe.Task.WaitAsync(TimeSpan.FromSeconds(8));
                await AntworteMitArchivfehlerAsync(route, 500);
                return;
            }

            await SendeProbeArchivseiteAsync(route);
        });
        try
        {
            await OeffneArchivUeberDenBoardumschalterAsync(titel, 1);
            await Assertions.Expect(_seite.Locator("#boards-status")).ToHaveTextAsync("Boards werden geladen …");
            await Assertions.Expect(_seite.Locator("#boards-leer")).ToBeHiddenAsync();
        }
        finally
        {
            freigabe.TrySetResult();
        }

        await Assertions.Expect(_seite.Locator("#boards-fehler")).ToHaveTextAsync("Boards konnten nicht geladen werden.");
        await BetaetigeMitEnterAsync(_seite.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true }));
        var zeilen = _seite.Locator("#boards-liste li");
        await Assertions.Expect(zeilen).ToHaveCountAsync(20);
        await BetaetigeMitEnterAsync(_seite.GetByRole(AriaRole.Button, new() { Name = "Mehr laden", Exact = true }));
        await Assertions.Expect(zeilen).ToHaveCountAsync(21);
        await Assertions.Expect(zeilen.First).ToContainTextAsync("<img src=x onerror=alert(1)>");
        await Assertions.Expect(zeilen.Locator("img")).ToHaveCountAsync(0);
        await NeuLadenAsync();
        await Assertions.Expect(zeilen).ToHaveCountAsync(21);
    }

    public async Task PruefeArchiveintragIstNurTextAsync(string titel)
    {
        var archiv = _seite.Locator("#boards-liste");
        await Assertions.Expect(archiv.GetByRole(AriaRole.Heading, new() { Name = titel, Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(archiv.Locator("img")).ToHaveCountAsync(0);
        Assert.That(await _seite.EvaluateAsync<bool>("() => typeof window.__x === 'undefined'"), Is.True);
    }

    public async Task PruefeDialogKannWaehrendDesArchivierensSchliessenAsync(string titel)
    {
        var dialog = await OeffneArchivierungsdialogAsync(titel);
        await BetaetigeMitEnterAsync(dialog.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true }));
        await Assertions.Expect(Archivierungsausloeser()).ToBeFocusedAsync();
        Assert.That(ApiAnfragen, Has.None.StartWith("PUT /api/boards/altsystem/archivierung"));

        var anfrageLiefEin = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        await _seite.RouteAsync("**/api/boards/altsystem/archivierung", async route =>
        {
            Interlocked.Increment(ref anfragen);
            anfrageLiefEin.TrySetResult();
            await freigabe.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await route.ContinueAsync();
        });
        try
        {
            dialog = await OeffneArchivierungsdialogAsync(titel);
            var archivieren = dialog.GetByRole(AriaRole.Button, new() { Name = "Archivieren", Exact = true });
            await BetaetigeMitEnterAsync(archivieren);
            await anfrageLiefEin.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await Assertions.Expect(dialog.GetByRole(AriaRole.Status)).ToHaveTextAsync("Board wird archiviert …");
            await archivieren.DispatchEventAsync("click");
            await archivieren.DispatchEventAsync("click");
            await BetaetigeMitEnterAsync(dialog.GetByRole(AriaRole.Button, new() { Name = "Schließen", Exact = true }));
            await Assertions.Expect(dialog).ToBeHiddenAsync();
            await Assertions.Expect(Archivierungsausloeser()).ToBeFocusedAsync();
        }
        finally
        {
            freigabe.TrySetResult();
        }

        await Assertions.Expect(_seite.Locator("#archiv-hinweistext")).ToHaveTextAsync($"Board „{titel}“ archiviert.");
        Assert.That(anfragen, Is.EqualTo(1));
    }

    // Wer das Board nicht verwaltet, bekommt auf „Allgemein“ die Sperrmeldung statt der Zeile mit „Board archivieren …“ (R00108, Umschalter-Kriterium).
    public async Task PruefeArchivierenFehltAufAllgemeinAsync(string slug)
    {
        await _seite.EvaluateAsync("hash => { window.location.hash = hash; }", $"#/board/{slug}/allgemein");
        await Assertions.Expect(_seite.Locator("#allgemein-fehler")).Not.ToBeEmptyAsync();
        await Assertions.Expect(Archivierungsausloeser()).ToHaveCountAsync(0);
    }

    public async Task PruefeArchivierenIstAufAllgemeinDaAsync(string slug)
    {
        await _seite.EvaluateAsync("hash => { window.location.hash = hash; }", $"#/board/{slug}/allgemein");
        await Assertions.Expect(Archivierungsausloeser()).ToBeVisibleAsync();
    }

    public async Task PruefeArchivFehltImUmschalterAsync()
    {
        await BetaetigeMitEnterAsync(_seite.Locator("#board-umschalter"));
        await Assertions.Expect(_seite.Locator("#board-suchstatus")).ToHaveTextAsync("Noch kein Board benutzt. Suche nach einem Namen.");
        await Assertions.Expect(_seite.GetByRole(AriaRole.Option, new() { Name = "Archivierte Boards" })).ToHaveCountAsync(0);
    }

    private static Task SendeProbeArchivseiteAsync(IRoute route)
    {
        var ersteSeite = new Uri(route.Request.Url).Query.Contains("seite=1&", StringComparison.Ordinal);
        var nummern = Enumerable.Range(1, 20);
        if (!ersteSeite)
        {
            nummern = Enumerable.Range(21, 1);
        }

        var boards = nummern.Select(nummer => new
        {
            slug = $"probe-{nummer}", titel = $"Archivprobe {nummer}", archiviertAm = "2026-12-09T10:30:00Z",
            archiviertVon = new { kuerzel = "mi", name = "<img src=x onerror=alert(1)>" }, karten = nummer
        });
        var antwort = JsonSerializer.Serialize(new { boards, weiter = ersteSeite, archivierte = 21 });
        return route.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = antwort });
    }

    private async Task HoleMitGehaltenerAntwortZurueckAsync(ILocator ausloeser)
    {
        var ersteAnfrage = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gibFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = 0;
        var frist = TimeSpan.FromSeconds(8);
        await _seite.RouteAsync("**/api/boards/altsystem/archivierung", async route =>
        {
            if (route.Request.Method == "DELETE")
            {
                Interlocked.Increment(ref anfragen);
                ersteAnfrage.TrySetResult();
                await gibFrei.Task.WaitAsync(frist);
            }

            await route.ContinueAsync();
        });
        try
        {
            await BetaetigeMitEnterAsync(ausloeser);
            await ersteAnfrage.Task.WaitAsync(frist);
            var wartenderKnopf = _seite.GetByRole(AriaRole.Button, new() { Name = "Wird zurückgeholt …", Exact = true });
            await Assertions.Expect(wartenderKnopf).ToBeFocusedAsync();
            await Assertions.Expect(wartenderKnopf).ToHaveAttributeAsync("aria-disabled", "true");
            await wartenderKnopf.DispatchEventAsync("click");
            await wartenderKnopf.DispatchEventAsync("click");
        }
        finally
        {
            gibFrei.TrySetResult();
        }

        await Assertions.Expect(_seite.GetByRole(AriaRole.Link, new() { Name = "Board öffnen", Exact = true })).ToBeVisibleAsync();
        Assert.That(anfragen, Is.EqualTo(1));
    }

    private async Task<ILocator> OeffneArchivierungsdialogAsync(string titel)
    {
        await BetaetigeMitEnterAsync(Archivierungsausloeser());
        return _seite.GetByRole(AriaRole.Dialog, new() { Name = $"Board „{titel}“ archivieren?", Exact = true });
    }

    private ILocator Archivierungsausloeser() =>
        _seite.GetByRole(AriaRole.Button, new() { Name = "Board archivieren …", Exact = true });

    private static async Task BetaetigeMitEnterAsync(ILocator ausloeser)
    {
        await ausloeser.FocusAsync();
        await ausloeser.PressAsync("Enter");
    }
}

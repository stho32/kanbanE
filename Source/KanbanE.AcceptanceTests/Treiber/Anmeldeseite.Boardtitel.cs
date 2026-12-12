using Microsoft.Playwright;
using System.Text.Json;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private ILocator Boardtitelfeld => _seite.GetByLabel("Titel", new() { Exact = true }).And(_seite.Locator("#allgemein-titel"));

    public async Task OeffneAllgemeinUeberEinrichtenAsync()
    {
        var einrichten = await ZeigeEinrichtenAsync(false);
        await einrichten.ClickAsync();
        await Assertions.Expect(Boardtitelfeld).ToBeVisibleAsync();
    }

    private async Task<ILocator> ZeigeEinrichtenAsync(bool mitTastatur)
    {
        ILocator einrichten;
        var imKontomenue = await _seite.EvaluateAsync<bool>("() => innerWidth < 600");
        if (imKontomenue)
        {
            if (mitTastatur)
            {
                await _seite.Locator("#kontoknopf").PressAsync("Enter");
            }
            else
            {
                await OeffneKontomenueAsync();
            }
            einrichten = _seite.Locator("#kontomenue").GetByRole(AriaRole.Menuitem, new() { Name = "Einrichten", Exact = true });
        }
        else
        {
            einrichten = _seite.GetByRole(AriaRole.Link, new() { Name = "Einrichten", Exact = true });
            if (mitTastatur)
            {
                await einrichten.FocusAsync();
            }
        }

        await Assertions.Expect(einrichten).ToBeVisibleAsync(new() { Timeout = 3000 });
        return einrichten;
    }

    public Task<string> LiesBoardkopfAsync() => _seite.Locator("#boardsicht-titel").InnerTextAsync();

    public async Task SpeichereBoardtitelAsync(string titel)
    {
        await EntwirfBoardtitelAsync(titel);
        await Boardtitelfeld.PressAsync("Enter");
    }

    public Task EntwirfBoardtitelAsync(string titel) => Boardtitelfeld.FillAsync(titel);

    public async Task MeldeImZweitenTabAbAsync()
    {
        var zweiterTab = await OeffneZweitenTabAsync("/");
        try
        {
            await zweiterTab.Locator("#kontoknopf").ClickAsync();
            await zweiterTab.GetByRole(AriaRole.Menuitem, new() { Name = "Abmelden", Exact = true }).ClickAsync();
            await Assertions.Expect(zweiterTab.Locator("#abgemeldet")).ToBeVisibleAsync();
        }
        finally
        {
            await zweiterTab.CloseAsync();
        }
    }

    public async Task SpeichereBoardtitelOhneSitzungAsync()
    {
        var speichern = _seite.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true });
        var antwort = await _seite.RunAndWaitForResponseAsync(() => speichern.ClickAsync(),
            antwort => antwort.Request.Method == "PUT" && new Uri(antwort.Url).AbsolutePath == "/api/boards/entwicklung/titel");
        Assert.That(antwort.Status, Is.EqualTo(401));
        await Assertions.Expect(_seite.Locator("#anmeldung")).ToBeVisibleAsync();
    }

    public void PruefeNurDenAbgewiesenenSpeicherversuch()
    {
        var speicherversuche = ApiAnfragen.Where(anfrage => anfrage == "PUT /api/boards/entwicklung/titel");
        Assert.That(speicherversuche, Has.Exactly(1).Items);
    }

    public async Task PruefeAllgemeinOhneEntwurfGesperrtAsync()
    {
        await Assertions.Expect(_seite.Locator("#allgemein-fehler")).ToHaveTextAsync("Du darfst den Titel dieses Boards nicht ändern.");
        await Assertions.Expect(Boardtitelfeld).ToBeHiddenAsync();
        await Assertions.Expect(Boardtitelfeld).ToHaveValueAsync("");
        await Assertions.Expect(_seite.GetByLabel("Dein Entwurf (Kopie)")).ToHaveValueAsync("");
    }

    public async Task TippeUndSpeichereBoardtitelAsync(string titel)
    {
        await Boardtitelfeld.PressAsync("ControlOrMeta+a");
        await Boardtitelfeld.PressSequentiallyAsync(titel);
        await Boardtitelfeld.PressAsync("Enter");
    }

    public async Task MerkeBoardtitelentwurfAsync(string titel)
    {
        await EntwirfBoardtitelAsync(titel);
        await Boardtitelfeld.PressAsync("Home");
        await Boardtitelfeld.PressAsync("Shift+ArrowRight");
    }

    public async Task PruefeGespeichertenBoardtitelAsync(string titel)
    {
        await Assertions.Expect(_seite.Locator("#allgemein-status")).ToHaveTextAsync("Titel gespeichert.");
        await Assertions.Expect(Boardtitelfeld).ToHaveValueAsync(titel);
        await Assertions.Expect(Boardtitelfeld).ToBeFocusedAsync();
        await Assertions.Expect(_seite.Locator("#board-umschalter")).ToHaveAccessibleNameAsync($"Board-Umschalter: {titel}");
        await Assertions.Expect(_seite.Locator("#allgemein-adresshinweis"))
            .ToHaveTextAsync("Die Adresse entwicklung und Aufgabennummern wie entwicklung#12 bleiben unverändert.");
    }

    public async Task MerkeFokussierteKarteVorUmbenennungAsync(string nummer)
    {
        var kurzerAufgabenschluessel = nummer[nummer.IndexOf('#')..];
        var nummerAufDemBoard = _seite.GetByText(kurzerAufgabenschluessel, new() { Exact = true });
        var karte = _seite.Locator("a.karte-link").Filter(new() { Has = nummerAufDemBoard });
        await karte.FocusAsync(new() { Timeout = 5000 });
        await karte.EvaluateAsync("element => { window.fokussierteTitelprobe = element; }");
    }

    public async Task PruefeLiveUmbenennungAsync(string titel)
    {
        await Assertions.Expect(_seite.Locator("#boardsicht-titel")).ToHaveTextAsync(titel);
        await Assertions.Expect(_seite).ToHaveTitleAsync("kanbanE – " + titel);
        await Assertions.Expect(_seite.Locator("#board-umschalter")).ToHaveAccessibleNameAsync($"Board-Umschalter: {titel}");
        await Assertions.Expect(_seite.Locator("#board-ansage")).ToHaveTextAsync($"Das Board heißt jetzt „{titel}“.");
        await Assertions.Expect(_seite.Locator("#boardsicht-titel > *, #board-aktuell > *, #board-ansage > *")).ToHaveCountAsync(0);
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.activeElement === window.fokussierteTitelprobe"), Is.True);
    }

    public async Task PruefeBoardtitelentwurfAsync(string entwurf, string neuerTitel)
    {
        await Assertions.Expect(_seite.Locator("#allgemein-live"))
            .ToHaveTextAsync($"Der Titel wurde inzwischen in „{neuerTitel}“ geändert.");
        await Assertions.Expect(Boardtitelfeld).ToHaveValueAsync(entwurf);
        await Assertions.Expect(Boardtitelfeld).ToBeFocusedAsync();
        Assert.That(await Boardtitelfeld.EvaluateAsync<int[]>("feld => [feld.selectionStart, feld.selectionEnd]"), Is.EqualTo(new[] { 0, 1 }));
    }

    public Task PruefeKeinenFremdhinweisAsync() => Assertions.Expect(_seite.Locator("#allgemein-live")).ToBeEmptyAsync();

    public async Task PruefeTitelWirdNurAlsTextAngezeigtAsync(string titel)
    {
        await Assertions.Expect(_seite.Locator("#board-aktuell")).ToHaveTextAsync(titel);
        await Assertions.Expect(_seite.Locator("#board-aktuell > *")).ToHaveCountAsync(0);
        await Assertions.Expect(_seite).ToHaveTitleAsync("kanbanE – Allgemein – " + titel);
    }

    public async Task PruefeTitelNachLesefehlerAsync(Func<Task> umbenennen, string bisherigerTitel)
    {
        var ausfall = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _seite.RouteAsync(adresse => new Uri(adresse).PathAndQuery == "/api/boards/entwicklung?kartenProSpalte=0",
            async route =>
            {
                await route.AbortAsync();
                ausfall.SetResult();
            }, new() { Times = 1 });
        await umbenennen();
        await ausfall.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await _seite.EvaluateAsync("() => new Promise(fertig => requestAnimationFrame(() => requestAnimationFrame(fertig)))");
        await Boardsicht.ZeigtTitelAsync(bisherigerTitel);
        Assert.That(Konsolenfehler, Is.Empty);
    }

    public Task StelleSchmaleBoardansichtEinAsync() => _seite.SetViewportSizeAsync(320, 800);

    public async Task OeffneAllgemeinMitTastaturAsync()
    {
        var einrichten = await ZeigeEinrichtenAsync(true);
        await Assertions.Expect(einrichten).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Boardtitelfeld).ToBeVisibleAsync();
        await Assertions.Expect(_seite.GetByRole(AriaRole.Heading, new() { Name = "Allgemein", Exact = true })).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Boardtitelfeld).ToBeFocusedAsync();
    }

    public async Task PruefeKeinenWaagerechtenBildlaufAsync() =>
        Assert.That(await _seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"), Is.True);

    public async Task PruefeAllgemeinMitTitelfeldAsync(string titel)
    {
        Assert.That(_seite.Url, Does.EndWith("#/board/entwicklung/allgemein"));
        await Assertions.Expect(Boardtitelfeld).ToHaveValueAsync(titel);
        await Assertions.Expect(_seite.GetByText("Allgemein", new() { Exact = true }).And(_seite.Locator("[aria-current=page]"))).ToBeVisibleAsync();
    }

    public async Task PruefeUnveraendertenBoardtitelAsync(string titel)
    {
        await Assertions.Expect(_seite.Locator("#allgemein-status")).ToHaveTextAsync("Der Titel ist unverändert.");
        await Assertions.Expect(Boardtitelfeld).ToHaveValueAsync(titel);
        await Assertions.Expect(Boardtitelfeld).ToBeFocusedAsync();
    }

    public async Task WechsleVonAllgemeinNachRechteUndZurueckAsync(string titel)
    {
        var navigation = _seite.GetByRole(AriaRole.Navigation, new() { Name = "Einrichten", Exact = true });
        await navigation.GetByRole(AriaRole.Link, new() { Name = "Rechte", Exact = true }).ClickAsync();
        await Assertions.Expect(navigation.Locator("[aria-current=page]")).ToHaveTextAsync("Rechte");
        await navigation.GetByRole(AriaRole.Link, new() { Name = "Allgemein", Exact = true }).ClickAsync();
        await PruefeAllgemeinMitTitelfeldAsync(titel);
    }

    public async Task PruefeAllgemeinIstGesperrtAsync()
    {
        await Assertions.Expect(_seite.GetByRole(AriaRole.Link, new() { Name = "Einrichten", Exact = true })).ToHaveCountAsync(0);
        await OeffneHashAsync("#/board/entwicklung/allgemein");
        await Assertions.Expect(_seite.GetByRole(AriaRole.Alert).And(_seite.Locator("#allgemein-fehler")))
            .ToHaveTextAsync("Du darfst den Titel dieses Boards nicht ändern.");
        await Assertions.Expect(Boardtitelfeld).ToBeHiddenAsync();
        await Assertions.Expect(_seite.GetByRole(AriaRole.Link, new() { Name = "Zum Board" })).ToBeVisibleAsync();
    }

    public async Task PruefeTitelabweisungAmFeldAsync(string titel, string meldung)
    {
        await Assertions.Expect(_seite.Locator("#allgemein-feldfehler")).ToContainTextAsync(meldung);
        await Assertions.Expect(Boardtitelfeld).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Boardtitelfeld).ToHaveValueAsync(titel);
        await Assertions.Expect(Boardtitelfeld).ToBeFocusedAsync();
    }

    public async Task PruefeAbgewieseneSchreibungAsync(int status, string grund, string meldung, bool sperrtDasFormular)
    {
        const string entwurf = "Bau";
        var fehler = JsonSerializer.Serialize(new { fehler = grund });
        await _seite.RouteAsync("**/api/boards/entwicklung/titel", route =>
            route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = fehler }));

        await SpeichereBoardtitelAsync(entwurf);

        await Assertions.Expect(_seite.Locator("#allgemein-fehler")).ToHaveTextAsync(meldung);
        if (sperrtDasFormular)
        {
            await Assertions.Expect(Boardtitelfeld).ToBeHiddenAsync();
            var kopie = _seite.GetByLabel("Dein Entwurf (Kopie)");
            await Assertions.Expect(kopie).ToHaveValueAsync(entwurf);
            await Assertions.Expect(kopie).Not.ToBeEditableAsync();
            await Assertions.Expect(kopie).ToBeFocusedAsync();
            return;
        }

        await Assertions.Expect(Boardtitelfeld).ToHaveValueAsync(entwurf);
        await Assertions.Expect(Boardtitelfeld).ToBeEditableAsync();
        await Assertions.Expect(Boardtitelfeld).ToBeFocusedAsync();
    }

    public async Task PruefeManuellesWiederholenAsync(int status, string meldung)
    {
        var anfragen = 0;
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antwortFreigeben = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _seite.RouteAsync("**/api/boards/entwicklung/titel", async route =>
        {
            if (Interlocked.Increment(ref anfragen) > 1)
            {
                await route.ContinueAsync();
                return;
            }

            angekommen.SetResult();
            await antwortFreigeben.Task.WaitAsync(TimeSpan.FromSeconds(10));
            if (status == 0)
            {
                await route.AbortAsync();
                return;
            }

            await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = "{}" });
        });

        await SpeichereBoardtitelAsync("Bau");
        try
        {
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Assertions.Expect(_seite.Locator("#allgemein-status")).ToHaveTextAsync("Titel wird gespeichert …");
            var knopf = _seite.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true });
            await Assertions.Expect(knopf).ToHaveAttributeAsync("aria-disabled", "true");
            await knopf.EvaluateAsync("knopf => { knopf.click(); knopf.click(); }");
        }
        finally
        {
            antwortFreigeben.SetResult();
        }

        await Assertions.Expect(_seite.Locator("#allgemein-fehler")).ToHaveTextAsync(meldung);
        await Assertions.Expect(Boardtitelfeld).ToHaveValueAsync("Bau");
        Assert.That(anfragen, Is.EqualTo(1));
        var erneut = _seite.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });
        await Assertions.Expect(erneut).ToBeFocusedAsync();
        await erneut.PressAsync("Enter");
        await PruefeGespeichertenBoardtitelAsync("Bau");
        Assert.That(anfragen, Is.EqualTo(2));
    }
}

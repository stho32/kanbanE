using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private ILocator Zeichenschalter => _seite.GetByRole(AriaRole.Switch, new() { Name = "Einzelne Zeichen und Folgen", Exact = true });

    public async Task PruefeUmschalterMitTasteAsync()
    {
        await Konto.FocusAsync();
        await _seite.Keyboard.PressAsync("b");
        await Expect(_seite.Locator("#board-popover")).ToBeVisibleAsync();
        await _seite.Keyboard.PressAsync("Escape");
    }

    public async Task SchalteZeichenAusAsync()
    {
        await OeffneAnzeigeAsync();
        await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "true");
        await _seite.Keyboard.PressAsync("Tab");
        await Expect(Zeichenschalter).ToBeFocusedAsync();
        var geraet = await _seite.EvaluateAsync<string>("JSON.stringify([document.cookie, sessionStorage])");
        var anfragen = new List<string>();
        void Merke(object? sender, IRequest anfrage) => anfragen.Add(anfrage.Method);
        _seite.Request += Merke;
        var antwort = await _seite.RunAndWaitForResponseAsync(() => _seite.Keyboard.PressAsync("Space"), "**/api/wer/vorlieben");
        Assert.That(antwort.Status, Is.EqualTo(200));
        _seite.Request -= Merke;
        Assert.That(anfragen, Is.EqualTo(new[] { "PATCH" }));
        Assert.That(await _seite.EvaluateAsync<string>("JSON.stringify([document.cookie, sessionStorage])"), Is.EqualTo(geraet));
        Assert.That(antwort.Request.PostData, Is.EqualTo("""{"tastenkuerzel":false}"""));
        await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "false");
        await _seite.Keyboard.PressAsync("Escape");
        Assert.That(await SpeicherschluesselAsync(), Is.EqualTo(new[] { "kanbanE.anzeige" }));
        Assert.That(await SpiegelAsync(), Is.EqualTo("""{"thema":"system"}"""));
    }

    public async Task PruefeAusAsync()
    {
        var vorher = _seite.Url;
        await Konto.FocusAsync();
        foreach (var taste in new[] { "b", "n", "g", "p", "?" })
        {
            await _seite.Keyboard.PressAsync(taste);
            await Expect(_seite.Locator("#board-popover:visible, dialog[open], #folgemarke:visible")).ToHaveCountAsync(0);
            Assert.That(_seite.Url, Is.EqualTo(vorher));
        }
        Assert.That(await _seite.EvaluateAsync<int>("[...document.querySelectorAll('[aria-keyshortcuts]')].filter(e => e.ariaKeyShortcuts.length === 1).length"), Is.Zero);
        await OeffneAnzeigeAsync();
        await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "false");
        await _seite.Keyboard.PressAsync("Escape");
    }

    public async Task PruefeNeueAufgabeOhneZeichenAsync()
    {
        await _seite.Locator("#aufgabe-neu-knopf").ClickAsync();
        await _seite.Locator("#aufgabe-titel").FillAsync("Bericht prüfen");
        await _seite.Keyboard.PressAsync("Control+Enter");
        await Aufgabenfenster.KlickeKarteAsync("Bericht prüfen");
        await Expect(_seite.Locator("#aufgabe-fenster")).ToBeVisibleAsync();
        await Expect(_seite.Locator("#aufgabe-fenster-titeltext")).ToHaveTextAsync("Bericht prüfen");
        await _seite.Locator("#aufgabe-fenster-schliessen").FocusAsync();
        await Expect(_seite.Locator("#aufgabe-fenster-schliessen")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Tab");
        await Expect(_seite.Locator("#aufgabe-fenster-schliessen")).Not.ToBeFocusedAsync();
        await Expect(_seite.Locator("#aufgabe-fenster :focus")).ToHaveCountAsync(1);
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(_seite.Locator("#aufgabe-fenster")).ToBeHiddenAsync();
        await _seite.Locator("#aufgabe-neu-knopf").ClickAsync();
        await _seite.Locator("#aufgabe-titel").FillAsync("Bericht senden");
        await _seite.Keyboard.PressAsync("Enter");
        await Expect(_seite.GetByText("Bericht senden", new() { Exact = true }).First).ToBeVisibleAsync();
    }

    public async Task SchalteInHilfeEinAsync()
    {
        await Konto.PressAsync("Enter");
        for (var i = 0; i < 6 && !await _seite.Locator("#kuerzelhilfe-oeffnen:focus").IsVisibleAsync(); i++)
            await _seite.Keyboard.PressAsync("Tab");
        await Expect(_seite.Locator("#kuerzelhilfe-oeffnen")).ToBeFocusedAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await Expect(Zeichenschalter).ToBeFocusedAsync();
        await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "false");
        var zeilen = await Hilfe.Locator("li").CountAsync();
        await Expect(Hilfe.Locator("li[aria-label$=', aus']")).ToHaveCountAsync(zeilen);
        await _seite.Keyboard.PressAsync("Space");
        await Expect(Hilfe.Locator("li")).ToHaveCountAsync(zeilen);
        await Expect(Hilfe.Locator("li[aria-label$=', aus']")).ToHaveCountAsync(0);
        await _seite.Keyboard.PressAsync("Escape");
        await OeffneAnzeigeAsync();
        await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "true");
        await Expect(_seite.Locator("#board-umschalter")).ToHaveAttributeAsync("aria-keyshortcuts", "b");
        await _seite.Keyboard.PressAsync("Escape");
    }

    public async Task PruefeTastenfehlerAsync(int breite, string thema)
    {
        await _seite.SetViewportSizeAsync(breite, 720);
        await OeffneAnzeigeAsync();
        await WaehleThemaAsync(thema);
        const string weg = "**/api/wer/vorlieben";
        await _seite.RouteAsync(weg, route => route.FulfillAsync(new() { Status = 500 }));
        foreach (var flaeche in new[] { _seite.Locator("#anzeige-panel"), Hilfe })
        {
            await Zeichenschalter.ClickAsync();
            await Expect(flaeche.GetByRole(AriaRole.Alert)).ToContainTextAsync("Tastenkürzel bleiben an.");
            await Expect(flaeche.GetByRole(AriaRole.Alert)).ToContainTextAsync("Nicht gespeichert");
            await Expect(Zeichenschalter).ToBeFocusedAsync();
            await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "true");
            Assert.That(await flaeche.EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth && e.offsetWidth <= innerWidth"), Is.True);
            await _seite.Keyboard.PressAsync("Escape");
            await PruefeUmschalterMitTasteAsync();
            await _seite.Keyboard.PressAsync("?");
            await Expect(Hilfe.Locator("h2")).ToBeFocusedAsync();
        }
        await _seite.UnrouteAsync(weg);
        var antwort = await _seite.RunAndWaitForResponseAsync(() => Zeichenschalter.ClickAsync(), weg);
        Assert.That(antwort.Status, Is.EqualTo(200));
        await _seite.RouteAsync(weg, route => route.FulfillAsync(new() { Status = 500 }));
        await Zeichenschalter.ClickAsync();
        await Expect(Hilfe.GetByRole(AriaRole.Alert)).ToContainTextAsync("Tastenkürzel bleiben aus.");
        await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "false");
    }

    public async Task PruefeAlleZeichenAsync()
    {
        // Nur für die Positivkontrolle die Aktion zählen, ohne den Ort durch die Aktion zu wechseln.
        await _seite.AddInitScriptAsync("""
            window.treffer = [];
            window.kanbanE = {};
            Object.defineProperty(window.kanbanE, 'tasten', {
              configurable: true,
              set(register) {
                const anmelden = register.registriere;
                register.registriere = e => anmelden({...e, aktion: ev => {
                  if (window.zaehlen) window.treffer.push(e.kombination);
                  if (!window.nurZaehlen) e.aktion(ev);
                }});
                Object.defineProperty(window.kanbanE, 'tasten', {value:register});
              }
            });
            """);
        await _seite.ReloadAsync();
        await Expect(_seite.Locator("#aufgabe-neu-knopf")).ToBeVisibleAsync();
        await SchalteZeichenAusAsync();
        await Konto.ClickAsync();
        await _seite.Locator("#kuerzelhilfe-oeffnen").ClickAsync();
        await Expect(Zeichenschalter).ToBeFocusedAsync();
        await Expect(Hilfe.Locator("li[aria-label$=', aus'] .tasten")).ToHaveTextAsync(new[] {
            "n aus", "b aus", "g dann b aus", "g dann p aus", "g dann e aus", "? aus" });
        await _seite.Keyboard.PressAsync("Escape");
        await TasteOrtAbAsync();
        await Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await _seite.Locator("#aufgabe-fenster-schliessen").FocusAsync();
        await TasteOrtAbAsync();
        await _seite.Keyboard.PressAsync("Escape");
        await _seite.Locator("#aufgabe-neu-knopf").ClickAsync();
        await _seite.Locator("#aufgabe-anlegen").FocusAsync();
        await TasteOrtAbAsync();
        await _seite.Keyboard.PressAsync("Escape");
        foreach (var (ziel, sichtbar) in new[] { ("#/benutzer", "#personen"), ("#/boards", "#boards-seite"), ("#/board/entwicklung/allgemein", "#allgemein-titel") })
        {
            await _seite.EvaluateAsync("ziel => location.hash = ziel", ziel);
            await Expect(_seite.Locator(sichtbar)).ToBeVisibleAsync();
            await Konto.FocusAsync();
            await TasteOrtAbAsync();
        }
    }

    private async Task TasteOrtAbAsync()
    {
        var adresse = _seite.Url;
        var fenster = await _seite.Locator("dialog[open]").CountAsync();
        var schreiben = 0;
        void Zaehle(object? sender, IRequest anfrage)
        {
            if (anfrage.Method is "POST" or "PATCH" or "PUT" or "DELETE") schreiben++;
        }
        _seite.Request += Zaehle;
        await _seite.EvaluateAsync("""
            () => {
              const t = kanbanE.tasten;
              if (!t.registrierte().some(e => e.kombination === 'x'))
                t.registriere({ort:'*', auchImFenster:true, kombination:'x', text:'Probe', aktion:()=>{}});
              window.zaehlen = true;
            }
            """);
        var alle = await _seite.EvaluateAsync<string[]>("[...new Set(kanbanE.tasten.registrierte().filter(e=>e.zeichen).map(e=>e.kombination))]");
        var angeboten = await _seite.EvaluateAsync<string[]>("kanbanE.tasten.geltende().eintraege.filter(e=>e.ausgeschaltet).map(e=>e.kombination)");
        Assert.That(angeboten, Does.Contain("x"));
        foreach (var an in new[] { false, true })
        {
            if (an) await _seite.EvaluateAsync("kanbanE.tasten.setzeZeichenkuerzel(true)");
            await _seite.EvaluateAsync("an => { window.treffer = []; window.nurZaehlen = an; }", an);
            var proben = alle;
            if (an) proben = angeboten;
            foreach (var kombination in proben)
            {
                foreach (var taste in kombination.Split(' ')) await _seite.Keyboard.PressAsync(taste);
                if (!an) await Expect(_seite.Locator("#folgemarke")).ToBeHiddenAsync();
            }
            var treffer = await _seite.EvaluateAsync<string[]>("window.treffer");
            if (an) Assert.That(treffer, Is.EquivalentTo(angeboten), adresse);
            else Assert.That(treffer, Is.Empty, adresse);
            Assert.That(_seite.Url, Is.EqualTo(adresse));
            Assert.That(await _seite.Locator("dialog[open]").CountAsync(), Is.EqualTo(fenster));
            Assert.That(schreiben, Is.Zero);
        }
        _seite.Request -= Zaehle;
        await _seite.EvaluateAsync("() => { window.zaehlen = false; window.nurZaehlen = false; kanbanE.tasten.setzeZeichenkuerzel(false); }");
    }

    public async Task PruefeAbschaltenImAufgabenfensterAsync()
    {
        await Aufgabenfenster.KlickeKarteAsync("Login reparieren");
        await Aufgabenfenster.ZeigtKopfAsync("#1", "Login reparieren");
        await Expect(_seite.Locator(".zst-chip .person-kuerzel")).ToHaveCountAsync(0);
        await _seite.Locator("#aufgabe-fenster-schliessen").PressAsync("?");
        var antwort = await _seite.RunAndWaitForResponseAsync(() => Zeichenschalter.ClickAsync(), "**/api/wer/vorlieben");
        Assert.That(antwort.Status, Is.EqualTo(200));
        await Expect(Hilfe.Locator("li[aria-label$=', aus'] .tasten")).ToHaveTextAsync(new[] { "e aus", "b aus", "s aus", "k aus", "m aus", "? aus" });
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(_seite.Locator("#aufgabe-fenster-schliessen")).ToBeFocusedAsync();
        var schreiben = 0;
        _seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method != "GET" && anfrage.Url.Contains("/api/aufgaben/")) Interlocked.Increment(ref schreiben);
        };
        foreach (var taste in new[] { "e", "b", "s", "k", "m" })
        {
            await _seite.Keyboard.PressAsync(taste);
            await Expect(_seite.Locator("#aufgabe-fenster-schliessen")).ToBeFocusedAsync();
        }
        await Expect(_seite.Locator(".zst-chip .person-kuerzel")).ToHaveCountAsync(0);
        await _seite.Keyboard.PressAsync("Escape");
        await Expect(_seite.Locator("#aufgabe-fenster")).ToBeHiddenAsync();
        Assert.That(schreiben, Is.Zero);
        await MeldeAbAsync();
        Assert.That(await SpeicherschluesselAsync(), Is.EqualTo(new[] { "kanbanE.anzeige" }));
        Assert.That(await SpiegelAsync(), Is.EqualTo("""{"thema":"system"}"""));
        Assert.That(await _seite.EvaluateAsync<int>("sessionStorage.length"), Is.Zero);
    }

    public async Task PruefeSchnelleTastenwahlAsync()
    {
        await OeffneAnzeigeAsync();
        await HalteAntwortDerErstenSicherungAnAsync(503);
        var zweiteAntwort = _seite.WaitForResponseAsync(antwort => antwort.Url.EndsWith("/api/wer/vorlieben", StringComparison.Ordinal) && antwort.Status == 200);
        try
        {
            await Zeichenschalter.ClickAsync();
            await WarteAufErsteSicherungAmTorAsync();
            await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "false");
            await Zeichenschalter.ClickAsync();
            await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "true");
        }
        finally
        {
            GibErsteSicherungFrei();
        }
        Assert.That((await zweiteAntwort).Request.PostData, Is.EqualTo("""{"tastenkuerzel":true}"""));
        await Expect(Zeichenschalter).ToHaveAttributeAsync("aria-checked", "true");
        await Expect(_seite.Locator("#anzeige-panel").GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        await _seite.Keyboard.PressAsync("Escape");
        await PruefeUmschalterMitTasteAsync();
    }
}

using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Leseausfall
{
    Serverfehler,
    Netzabbruch,
    Abgemeldet
}

// Browser-Treiber des Aufgabenfensters (R00042, Artboard D0011): kennt als einziger Selektoren, Rollen und den Pfad des Lesewegs.
internal sealed partial class Aufgabenfenster(IPage seite, IBrowserContext kontext)
{
    private const string Leseweg = "**/api/aufgaben/*";

    private ILocator Fenster => seite.Locator("#aufgabe-fenster");
    private ILocator Schliessen => seite.GetByRole(AriaRole.Button, new() { Name = "Aufgabenfenster schließen", Exact = true });
    private ILocator Aktionen => Fenster.GetByRole(AriaRole.Button, new() { Name = "Aktionen" });
    private ILocator LinkKopieren => Fenster.GetByRole(AriaRole.Menuitem, new() { Name = "Link kopieren", Exact = true });
    private ILocator Erneut => Fenster.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });

    public ILocator Kartenlink(string titel) => seite.Locator("#bahnen a.karte-link").Filter(new() { HasText = titel });

    public Task KlickeKarteAsync(string titel) => Kartenlink(titel).ClickAsync();

    public async Task DrueckeEnterAufDerKarteAsync(string titel)
    {
        await Kartenlink(titel).FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
    }

    public async Task ZieheKarteAsync(string titel, int pixel)
    {
        var rahmen = await Kartenlink(titel).BoundingBoxAsync() ?? throw new InvalidOperationException("Die Karte ist nicht sichtbar.");
        var x = rahmen.X + rahmen.Width / 2;
        var y = rahmen.Y + rahmen.Height / 2;
        await seite.Mouse.MoveAsync(x, y);
        await seite.Mouse.DownAsync();
        await seite.Mouse.MoveAsync(x + pixel / 2, y, new() { Steps = 3 });
        await seite.Mouse.MoveAsync(x + pixel, y, new() { Steps = 3 });
        await seite.Mouse.UpAsync();
    }

    // Eine Mausgeste auf dem Kartenlink: drücken, um `pixel` waagerecht bewegen, `haltenInMillisekunden` gedrückt halten, loslassen.
    public async Task DrueckeAufDieKarteAsync(string titel, int pixel, int haltenInMillisekunden)
    {
        var rahmen = await Kartenlink(titel).BoundingBoxAsync() ?? throw new InvalidOperationException("Die Karte ist nicht sichtbar.");
        var x = rahmen.X + rahmen.Width / 2;
        var y = rahmen.Y + rahmen.Height / 2;
        await seite.Mouse.MoveAsync(x, y);
        await seite.Mouse.DownAsync();
        if (pixel > 0)
        {
            await seite.Mouse.MoveAsync(x + pixel, y, new() { Steps = 4 });
        }

        if (haltenInMillisekunden > 0)
        {
            await Task.Delay(haltenInMillisekunden);
        }

        await seite.Mouse.UpAsync();
    }

    public async Task GenauEinSichtbarerDialogHeisstAsync(string name)
    {
        await Assertions.Expect(seite.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(1);
        await Assertions.Expect(seite.GetByRole(AriaRole.Dialog, new() { Name = name, Exact = true })).ToBeVisibleAsync();
    }

    public async Task<string> AdresseNachZurueckAsync()
    {
        await seite.GoBackAsync();
        return seite.Url;
    }

    public async Task IstOffenAsync() => await Assertions.Expect(Fenster).ToHaveAttributeAsync("open", "");

    public async Task IstZuAsync() => await Assertions.Expect(Fenster).Not.ToHaveAttributeAsync("open", new Regex(".*"));

    public async Task<bool> IstModalAsync() => await seite.EvaluateAsync<bool>("() => document.getElementById('aufgabe-fenster').matches(':modal')");

    public async Task ZeigtKopfAsync(string nummer, string titel)
    {
        await Assertions.Expect(Fenster.Locator("#aufgabe-fenster-nr"))
            .ToHaveTextAsync(nummer, new() { Timeout = BrowserLesefrist.AufgabeUndBoardInMillisekunden });
        await Assertions.Expect(Fenster.Locator("#aufgabe-fenster-titeltext")).ToHaveTextAsync(titel);
    }

    // Seit R00045 stehen die Platzierungen im Abschnitt „Felder“: das Board der Adresse als „Spalte · <Board>“, die übrigen als Text.
    public async Task ZeigtPlatzierungenAsync(params string[] boardUndSpalte)
    {
        await Assertions.Expect(Fenster.Locator(".felder-gruppe[data-feld='spalte']")).ToBeVisibleAsync();
        var felder = new Felderabschnitt(seite);
        var bis = DateTime.UtcNow.AddSeconds(5);
        var zeilen = await felder.PlatzierungenAsync();
        while (!zeilen.SequenceEqual(boardUndSpalte) && DateTime.UtcNow < bis)
        {
            await seite.WaitForTimeoutAsync(50);
            zeilen = await felder.PlatzierungenAsync();
        }

        Assert.That(zeilen, Is.EqualTo(boardUndSpalte));
    }

    public async Task ZeigtZustaendigeAsync(params string[] personen)
    {
        await Assertions.Expect(Fenster.Locator(".aufgabe-daten ul.aufgabe-zustaendige li .zst-person")).ToHaveTextAsync(personen);
    }

    public async Task ZeigtNiemandZustaendigAsync()
    {
        await Assertions.Expect(Fenster.GetByText("Niemand zuständig.", new() { Exact = true })).ToBeVisibleAsync();
    }

    public async Task ZeigtZustandAsync(string text)
    {
        await Assertions.Expect(Fenster.Locator("#aufgabe-fenster-zustand")).ToHaveTextAsync(text);
        await Assertions.Expect(Fenster.Locator("#aufgabe-fenster-zustand")).ToBeVisibleAsync();
    }

    public async Task ZeigtLesefehlerAsync()
    {
        await Assertions.Expect(Fenster.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Die Aufgabe konnte nicht geladen werden.");
        await Assertions.Expect(Erneut).ToBeFocusedAsync();
    }

    public Task KlickeErneutVersuchenAsync() => Erneut.ClickAsync();

    public async Task<string> FenstertextAsync() => await Fenster.EvaluateAsync<string>("fenster => fenster.textContent");

    public async Task FokusLiegtImFensterAsync()
    {
        await Assertions.Expect(Schliessen).ToBeFocusedAsync();
    }

    public async Task FokusLiegtAufDerKarteAsync(string titel)
    {
        await Assertions.Expect(Kartenlink(titel)).ToBeFocusedAsync();
    }

    public async Task<bool> FokusBleibtBeimTabbenImFensterAsync(int tabs)
    {
        for (var schritt = 0; schritt < tabs; schritt++)
        {
            await seite.Keyboard.PressAsync("Tab");
            var istDrin = await seite.EvaluateAsync<bool>("() => document.getElementById('aufgabe-fenster').contains(document.activeElement)");
            if (!istDrin)
            {
                return false;
            }
        }

        return true;
    }

    public Task DrueckeEscapeAsync() => seite.Keyboard.PressAsync("Escape");

    public Task KlickeSchliessenAsync() => Schliessen.ClickAsync();

    public Task ZurueckAsync() => seite.GoBackAsync();

    public async Task OeffneDasMenueMitDerTastaturAsync()
    {
        await Aktionen.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(LinkKopieren).ToBeFocusedAsync();
    }

    public async Task MenueIstZuAsync()
    {
        await Assertions.Expect(LinkKopieren).ToBeHiddenAsync();
        await Assertions.Expect(Aktionen).ToBeFocusedAsync();
    }

    public async Task KopiereDenLinkAsync()
    {
        await Aktionen.ClickAsync();
        await LinkKopieren.ClickAsync();
    }

    public async Task<string> ZwischenablageAsync(string ursprung)
    {
        await kontext.GrantPermissionsAsync(["clipboard-read", "clipboard-write"], new() { Origin = ursprung });
        return await seite.EvaluateAsync<string>("() => navigator.clipboard.readText()");
    }

    public async Task ErlaubeDieZwischenablageAsync(string ursprung)
    {
        await kontext.GrantPermissionsAsync(["clipboard-read", "clipboard-write"], new() { Origin = ursprung });
    }

    public async Task VerweigereDieZwischenablageAsync()
    {
        await seite.EvaluateAsync("() => { navigator.clipboard.writeText = () => Promise.reject(new DOMException('verweigert', 'NotAllowedError')); }");
    }

    public async Task ZeigtKopierausgangAsync(string text)
    {
        await Assertions.Expect(Fenster.GetByText(text)).ToBeVisibleAsync();
    }

    public async Task VerzoegereDasLesenAsync(string kennung, int millisekunden)
    {
        await seite.RouteAsync($"**/api/aufgaben/{kennung}", async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });
    }

    public Task<IResponse> WarteAufDieAntwortAsync(string kennung) =>
        seite.WaitForResponseAsync(antwort => antwort.Url.EndsWith($"/api/aufgaben/{kennung}", StringComparison.Ordinal));

    public async Task LasseDasLesenScheiternAsync(Leseausfall ausfall)
    {
        await seite.RouteAsync(Leseweg, async route =>
        {
            switch (ausfall)
            {
                case Leseausfall.Serverfehler:
                    await route.FulfillAsync(new() { Status = 500, ContentType = "application/json", Body = "{}" });
                    return;
                case Leseausfall.Netzabbruch:
                    await route.AbortAsync("connectionfailed");
                    return;
                case Leseausfall.Abgemeldet:
                    await route.FulfillAsync(new() { Status = 401, ContentType = "application/json", Body = "{\"fehler\":\"anmeldung.erforderlich\"}" });
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(ausfall), ausfall, "Unbekannter Ausfall des Lesens.");
            }
        });
    }

    public Task HebeDieUmleitungAufAsync() => seite.UnrouteAsync(Leseweg);

    public async Task<int> ElementeImFensterAsync(string typ) =>
        await Fenster.EvaluateAsync<int>("(fenster, typ) => fenster.querySelectorAll(typ).length", typ);

    public async Task<bool> SkriptLiefAsync() => await seite.EvaluateAsync<bool>("() => window.__x === 1");

    public async Task SetzeBreiteAsync(int breite, int hoehe = 720) => await seite.SetViewportSizeAsync(breite, hoehe);

    public async Task<bool> ScrolltWaagerechtAsync() => await seite.EvaluateAsync<bool>("""
        () => {
          const fenster = document.getElementById('aufgabe-fenster');
          return fenster.scrollWidth > fenster.clientWidth || document.documentElement.scrollWidth > window.innerWidth;
        }
        """);

    public async Task MeldeEinenAbschnittAnAsync(string name, string text) => await seite.EvaluateAsync("""
        ([name, text]) => kanbanE.aufgabenfenster.abschnitt({ name: name, reihenfolge: 1, zeige: platz => { platz.textContent = text; } })
        """, new[] { name, text });

    public async Task<string> AbschnittstextAsync(string name) =>
        await Fenster.Locator($"[data-abschnitt=\"{name}\"]").TextContentAsync() ?? "";

    public async Task<string> ZielDerAdresseAsync(string hash) =>
        await seite.EvaluateAsync<string>("hash => JSON.stringify(kanbanE.boardsicht.bestimmeZiel(hash))", hash);
}

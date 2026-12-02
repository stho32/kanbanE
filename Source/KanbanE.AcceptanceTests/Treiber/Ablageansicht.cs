using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Ablageansicht(IPage seite)
{
    private ILocator Knopf(string name) => seite.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
    private ILocator Pfadfeld => seite.GetByLabel("Pfad auf dem Server", new() { Exact = true });

    public async Task OeffneUeberKontoAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" }).ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
        var auswahl = seite.Locator("#signale-bereich");
        if (await auswahl.IsVisibleAsync())
        {
            await auswahl.SelectOptionAsync("#/instanz/ablage", new() { Timeout = 4000 });
        }
        else
        {
            await seite.GetByRole(AriaRole.Link, new() { Name = "Ablageordner", Exact = true }).ClickAsync(new() { Timeout = 4000 });
        }

        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Ablageordner", Exact = true })).ToBeVisibleAsync();
    }

    public async Task PruefeAnzeigeAsync(string pfad, string zustand, IReadOnlyList<string> fruehere)
    {
        await Expect(seite.Locator("#ablageordner-pfad")).ToHaveTextAsync(pfad, new() { Timeout = 15000 });
        Assert.That(await seite.Locator("#ablageordner-pfad *").CountAsync(), Is.Zero, "Der Pfad ist reiner Text.");
        await Expect(seite.Locator("#ablageordner-zustand")).ToHaveTextAsync("Zustand: " + zustand);
        await Expect(seite.Locator("#ablageordner-festgelegt-von")).ToHaveTextAsync("sa");
        if (fruehere.Count == 0)
        {
            await Expect(seite.Locator("#ablageordner-frueher-keine")).ToBeVisibleAsync();
            return;
        }

        await Expect(seite.Locator("#ablageordner-frueher li .ablageordner-pfad")).ToHaveTextAsync(fruehere.ToArray());
    }

    public async Task OeffneAenderungAsync()
    {
        await Knopf("Ordner ändern …").ClickAsync();
        await Expect(Pfadfeld).ToBeFocusedAsync();
        await Expect(Pfadfeld).ToHaveValueAsync("");
        await Expect(seite.GetByText("Neue Dateien kommen in den neuen Ordner, vorhandene bleiben im alten und bleiben abrufbar.", new() { Exact = true })).ToBeVisibleAsync();
    }

    public async Task BrichAbUndOeffneWiederAsync()
    {
        await Knopf("Abbrechen").ClickAsync();
        await Expect(seite.Locator("#ablageordner-formular")).ToBeHiddenAsync();
        await Knopf("Ordner ändern …").ClickAsync();
        await Expect(Pfadfeld).ToBeFocusedAsync();
    }

    public async Task PruefeNeuLadenSichtbarAsync() => await Expect(Knopf("Neu laden")).ToBeVisibleAsync();

    public async Task VerlasseUndKehreZurueckAsync()
    {
        await VerlasseAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
        await OeffneDirektAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Ablageordner", Exact = true })).ToBeVisibleAsync();
    }

    public async Task SendeAsync(string pfad)
    {
        await Pfadfeld.FillAsync(pfad);
        await Pfadfeld.PressAsync("Enter");
    }

    public async Task DruckeEnterImPfadfeldAsync() => await Pfadfeld.PressAsync("Enter");

    public async Task FuegeEinAsync(string text)
    {
        await Pfadfeld.ClickAsync();
        await seite.Keyboard.PressAsync("ControlOrMeta+a");
        await seite.Keyboard.PressAsync("Delete");
        await seite.Keyboard.InsertTextAsync(text);
    }

    public async Task PruefeEntwurfAsync(string entwurf) => await Expect(Pfadfeld).ToHaveValueAsync(entwurf);

    public async Task PruefeSendenGesperrtAsync() => await Expect(Knopf("Abbrechen")).ToBeDisabledAsync();

    public async Task PruefeMeldungSichtbarAsync(string text) =>
        await Expect(seite.Locator("#ablageordner-formular-meldung")).ToHaveTextAsync(text, new() { Timeout = 15000 });

    public async Task<double> LiesDenKontrastDerZustandszeileAsync() => await seite.EvaluateAsync<double>("""
        () => {
          const lies = farbe => {
            const flaeche = document.createElement('canvas');
            flaeche.width = flaeche.height = 1;
            const stift = flaeche.getContext('2d');
            stift.fillStyle = '#000';
            stift.fillStyle = farbe;
            stift.fillRect(0, 0, 1, 1);
            return Array.from(stift.getImageData(0, 0, 1, 1).data);
          };
          const leuchtdichte = ([rot, gruen, blau]) => {
            const linear = wert => { const v = wert / 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); };
            return 0.2126 * linear(rot) + 0.7152 * linear(gruen) + 0.0722 * linear(blau);
          };
          const zeile = document.getElementById('ablageordner-zustand');
          let flaeche = zeile;
          while (flaeche && lies(getComputedStyle(flaeche).backgroundColor)[3] === 0) {
            flaeche = flaeche.parentElement;
          }
          const grund = leuchtdichte(lies(getComputedStyle(flaeche ?? document.body).backgroundColor));
          const vorn = leuchtdichte(lies(getComputedStyle(zeile).color));
          return (Math.max(vorn, grund) + 0.05) / (Math.min(vorn, grund) + 0.05);
        }
        """);

    public async Task DoppelklickeSendenAsync(string pfad)
    {
        await Pfadfeld.FillAsync(pfad);
        await Knopf("Ordner ändern").DblClickAsync();
    }

    public async Task PruefeFeldfehlerAsync(string text, string eingabe)
    {
        await Expect(seite.Locator("#ablageordner-neuer-pfad-fehler")).ToHaveTextAsync(text);
        await Expect(seite.Locator("#ablageordner-neuer-pfad-fehler")).ToHaveAttributeAsync("role", "alert");
        await Expect(Pfadfeld).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(Pfadfeld).ToHaveValueAsync(eingabe);
        await Expect(Pfadfeld).ToBeFocusedAsync();
    }

    public async Task PruefeFormularmeldungAsync(string text, string eingabe)
    {
        await Expect(seite.Locator("#ablageordner-formular-meldung")).ToHaveTextAsync(text, new() { Timeout = 15000 });
        await Expect(seite.Locator("#ablageordner-formular-meldung")).ToBeFocusedAsync();
        await Expect(Pfadfeld).ToHaveValueAsync(eingabe);
    }

    public async Task PruefeErfolgAsync()
    {
        await Expect(seite.Locator("#ablageordner-erfolg")).ToHaveTextAsync("Ablageordner geändert.", new() { Timeout = 15000 });
        await Expect(Knopf("Ordner ändern …")).ToBeFocusedAsync();
        await Expect(seite.Locator("#ablageordner-formular")).ToBeHiddenAsync();
    }

    public async Task LadeNeuUndBehalteEntwurfAsync(string entwurf)
    {
        await Knopf("Neu laden").ClickAsync();
        await Expect(Knopf("Ordner ändern")).ToBeVisibleAsync();
        await Expect(Pfadfeld).ToHaveValueAsync(entwurf);
    }

    public async Task PruefeOhneRechtAsync()
    {
        await Expect(seite.GetByText("Nur der Superadmin darf den Ablageordner verwalten.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(seite.Locator("#ablageordner-anzeige")).ToBeHiddenAsync();
        await Expect(seite.Locator("#instanz-signale")).ToBeHiddenAsync();
        Assert.That(await seite.Locator("#ablageordner-pfad").TextContentAsync(), Is.Empty);
    }

    public async Task PruefeEinstellungenBedienbarAsync()
    {
        await seite.EvaluateAsync("() => { location.hash = '#/instanz/signale'; }");
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
    }

    public async Task<Func<int>> ZaehleAenderungenAsync(bool brichAb = false)
    {
        var anzahl = 0;
        await seite.RouteAsync("**/api/ablage", async route =>
        {
            if (route.Request.Method != "PUT")
            {
                await route.ContinueAsync();
                return;
            }
            Interlocked.Increment(ref anzahl);
            if (brichAb)
            {
                await route.AbortAsync();
                return;
            }
            await Task.Delay(300);
            await route.ContinueAsync();
        });
        return () => Volatile.Read(ref anzahl);
    }

    public async Task<Task> VerzoegereErstesLesenAsync(TimeSpan verzoegerung)
    {
        var erstes = 1;
        var erfuellt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync("**/api/ablage", async route =>
        {
            var istErstesLesen = route.Request.Method == "GET" && Interlocked.Exchange(ref erstes, 0) == 1;
            if (istErstesLesen)
            {
                _ = ErfuelleSpaeterAsync(route, verzoegerung, erfuellt);
                return;
            }
            await route.ContinueAsync();
        });
        return erfuellt.Task;
    }

    // Der Routen-Haken darf nicht selbst warten, sonst stellt Playwright die nächste Anfrage hinter die verzögerte.
    private static async Task ErfuelleSpaeterAsync(IRoute route, TimeSpan verzoegerung, TaskCompletionSource erfuellt)
    {
        await Task.Delay(verzoegerung);
        try
        {
            await route.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = "{\"id\":99,\"pfad\":\"/veraltet\",\"erreichbar\":true,\"schreibbar\":true,\"geprueftAm\":null,\"festgelegtAm\":\"2026-01-01T00:00:00Z\",\"festgelegtVon\":{\"id\":1,\"kuerzel\":\"sa\"},\"frueher\":[]}" });
            erfuellt.TrySetResult();
        }
        catch (Exception fehler)
        {
            erfuellt.TrySetException(fehler);
        }
    }

    public async Task<string> AngezeigterPfadAsync() => await seite.Locator("#ablageordner-pfad").TextContentAsync() ?? "";

    public Task OeffneDirektAsync() => seite.EvaluateAsync("() => { location.hash = '#/instanz/ablage'; }");

    public Task VerlasseAsync() => seite.EvaluateAsync("() => { location.hash = '#/instanz/signale'; }");
}

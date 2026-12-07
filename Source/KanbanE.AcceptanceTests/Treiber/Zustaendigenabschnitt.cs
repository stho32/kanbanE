using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber des Abschnitts „Zuständige“ im Aufgabenfenster (R00096, Artboard D0011 #zustaendige-*): kennt als einziger Selektoren, Rollen,
// Wortlaute und den Pfad der Zuständigenwege; zählt jede Anfrage der Seite mit Methode und rohem Pfad.
internal sealed class Zustaendigenabschnitt
{
    private const string Zustaendigenwege = "**/api/aufgaben/*/zustaendige/*";
    private readonly IPage _seite;
    private readonly List<string> _anfragen = [];

    public Zustaendigenabschnitt(IPage seite)
    {
        _seite = seite;
        seite.Request += (_, anfrage) =>
        {
            lock (_anfragen)
            {
                _anfragen.Add(anfrage.Method + " " + new Uri(anfrage.Url).AbsolutePath);
            }
        };
    }

    private ILocator Abschnitt => _seite.Locator("#aufgabe-fenster section[data-abschnitt='zustaendige']");
    private ILocator Feld => Abschnitt.GetByRole(AriaRole.Combobox, new() { Name = "Person hinzufügen" });
    private ILocator Liste => Abschnitt.GetByRole(AriaRole.Listbox, new() { Name = "Personentreffer" });
    private ILocator Optionen => Liste.GetByRole(AriaRole.Option);
    private ILocator Chips => Abschnitt.Locator("ul.aufgabe-zustaendige li .zst-person");
    private ILocator Status => Abschnitt.Locator("#zst-status");
    private ILocator Meldung => Abschnitt.Locator("#zst-meldung");
    private ILocator Suchstatus => Abschnitt.Locator("#zst-suchstatus");
    private ILocator Entfernen(string name) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = $"Entfernen: {name}", Exact = true });

    public string[] SchreibendeAnfragen()
    {
        lock (_anfragen)
        {
            return _anfragen.Where(anfrage => !anfrage.StartsWith("GET ", StringComparison.Ordinal) && !anfrage.StartsWith("HEAD ", StringComparison.Ordinal)
                && anfrage.Contains(" /api/aufgaben/", StringComparison.Ordinal)).ToArray();
        }
    }

    // Die Lesungen der Aufgabe selbst (Nachlesen des Fensters): GET /api/aufgaben/<kennung>, ohne Unterwege.
    public string[] LesungenDerAufgabe(Guid aufgabe)
    {
        lock (_anfragen)
        {
            return _anfragen.Where(anfrage => anfrage == $"GET /api/aufgaben/{aufgabe}").ToArray();
        }
    }

    // Wartet, bis mindestens n Lesungen der Aufgabe gesendet sind (Bedingung statt Pause), und nennt ihre Zahl.
    public async Task<int> WarteAufLesungenDerAufgabeAsync(Guid aufgabe, int mindestens)
    {
        var bis = DateTime.UtcNow.AddSeconds(10);
        while (LesungenDerAufgabe(aufgabe).Length < mindestens && DateTime.UtcNow < bis)
        {
            await _seite.WaitForTimeoutAsync(50);
        }

        return LesungenDerAufgabe(aufgabe).Length;
    }

    public string[] Suchanfragen()
    {
        lock (_anfragen)
        {
            return _anfragen.Where(anfrage => anfrage.StartsWith("GET /api/personen", StringComparison.Ordinal)).ToArray();
        }
    }

    public void VergissAnfragen()
    {
        lock (_anfragen)
        {
            _anfragen.Clear();
        }
    }

    // Die Zuständigen des Abschnitts als „kuerzel name“ (mit Zusatz „stillgelegt“), in der Reihenfolge der Leseantwort.
    public async Task ZeigtAsync(params string[] personen) => await Assertions.Expect(Chips).ToHaveTextAsync(personen);

    public async Task ZeigtNiemandZustaendigAsync()
    {
        await Assertions.Expect(Abschnitt.GetByText("Niemand zuständig.", new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(Chips).ToHaveCountAsync(0);
    }

    public async Task TippeAsync(string text)
    {
        await Feld.FocusAsync();
        await Feld.FillAsync(text);
    }

    public async Task ZeigtTrefferAsync(params string[] treffer)
    {
        await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(Optionen).ToHaveTextAsync(treffer);
    }

    public async Task<int> OptionenImDomAsync() => await Optionen.CountAsync();

    public async Task ZeigtKeineListeAsync() => await Assertions.Expect(Liste).ToBeHiddenAsync();

    public async Task SuchstatusIstAsync(string text) => await Assertions.Expect(Suchstatus).ToHaveTextAsync(text);

    public async Task WaehleErstenMitEnterAsync()
    {
        await Feld.PressAsync("ArrowDown");
        await Assertions.Expect(Optionen.First).ToHaveAttributeAsync("aria-selected", "true");
        await Feld.PressAsync("Enter");
    }

    public Task KlickeTrefferAsync(string zugaenglicherName) => _seite.GetByRole(AriaRole.Option, new() { Name = zugaenglicherName, Exact = true }).ClickAsync();

    public async Task KlickeTrefferDoppeltAsync(string zugaenglicherName) =>
        await _seite.GetByRole(AriaRole.Option, new() { Name = zugaenglicherName, Exact = true }).DblClickAsync();

    public async Task ZeigtStatusAsync(string text) => await Assertions.Expect(Status).ToHaveTextAsync(text);

    public async Task ZeigtKeinenStatusAsync() => await Assertions.Expect(Status).ToBeEmptyAsync();

    public async Task ZeigtMeldungAsync(string text)
    {
        await Assertions.Expect(Meldung).ToHaveTextAsync(text);
        await Assertions.Expect(Meldung).ToHaveAttributeAsync("role", "alert");
    }

    // Die Regionen für Ansage (Status, Suchstatus, Meldung) stehen vor jedem Text im Zugänglichkeitsbaum (Muster fokusfuehrung-im-dom B1).
    public async Task RegionenStehenImBaumAsync()
    {
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Status)).ToHaveCountAsync(2);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Alert)).ToHaveCountAsync(1);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Status)).ToHaveTextAsync(["", ""]);
    }

    public async Task ZeigtKeineMeldungAsync() => await Assertions.Expect(Meldung).ToBeEmptyAsync();

    public async Task FeldIstUngueltigAsync() => await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-invalid", "true");

    public async Task FeldWertIstAsync(string wert) => await Assertions.Expect(Feld).ToHaveValueAsync(wert);

    public async Task FokusLiegtImFeldAsync() => await Assertions.Expect(Feld).ToBeFocusedAsync();

    public async Task FokusLiegtAufEntfernenAsync(string name) => await Assertions.Expect(Entfernen(name)).ToBeFocusedAsync();

    public async Task FokusLiegtAufDerMeldungAsync() => await Assertions.Expect(Meldung).ToBeFocusedAsync();

    public async Task FokusIstSichtbarAsync()
    {
        var sichtbar = await _seite.EvaluateAsync<bool>("""
            () => {
              const ziel = document.activeElement;
              const fenster = document.querySelector('#aufgabe-fenster .aufgabe-rolle');
              if (ziel === null || ziel === document.body || fenster === null) { return false; }
              const rechteck = ziel.getBoundingClientRect();
              const flaeche = fenster.getBoundingClientRect();
              return rechteck.width > 0 && rechteck.top >= flaeche.top - 1 && rechteck.bottom <= flaeche.bottom + 1;
            }
            """);
        Assert.That(sichtbar, Is.True, "der Fokus steht sichtbar im Fenster");
    }

    public async Task<string> FokusLiegtAufAsync() => await _seite.EvaluateAsync<string>("""
        () => {
          const ziel = document.activeElement;
          if (ziel === null || ziel === document.body) { return 'BODY'; }
          return ziel.id || ziel.getAttribute('aria-label') || ziel.tagName;
        }
        """);

    public Task DrueckeAsync(string taste) => _seite.Keyboard.PressAsync(taste);

    public Task EntferneMitTastaturAsync(string name) => FokussiereUndEnterAsync(Entfernen(name));

    private async Task FokussiereUndEnterAsync(ILocator knopf)
    {
        await knopf.FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
    }

    public Task KlickeEntfernenAsync(string name) => Entfernen(name).ClickAsync();

    public Task KlickeEntfernenTrotzSperreAsync(string name) => Entfernen(name).ClickAsync(new() { Force = true });

    public async Task EntfernenIstGesperrtAsync(string name, bool gesperrt) =>
        await Assertions.Expect(Entfernen(name)).ToHaveAttributeAsync("aria-disabled", gesperrt.ToString().ToLowerInvariant());

    public async Task FeldIstGesperrtAsync(bool gesperrt)
    {
        await Assertions.Expect(Feld).ToHaveAttributeAsync("aria-disabled", gesperrt.ToString().ToLowerInvariant());
        if (gesperrt)
        {
            await Assertions.Expect(Feld).ToHaveAttributeAsync("readonly", "");
        }
    }

    public async Task ZeigtKeineAktionenAsync()
    {
        await Assertions.Expect(Feld).ToHaveCountAsync(0);
        await Assertions.Expect(Abschnitt.GetByRole(AriaRole.Button)).ToHaveCountAsync(0);
    }

    public async Task<int> ElementeAsync(string selektor) => await Abschnitt.Locator(selektor).CountAsync();

    public async Task<bool> SkriptLiefAsync() => await _seite.EvaluateAsync<bool>("() => window.__x === 1");

    public async Task IstNichtMehrImFensterAsync() => await Assertions.Expect(Abschnitt).ToHaveCountAsync(0);

    // Hält jede Anfrage an einen Zuständigenweg um die angegebene Zeit auf; die Antwort ist die des echten Programms.
    public Task VerzoegereDieWegeAsync(int millisekunden) =>
        _seite.RouteAsync(Zustaendigenwege, async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    // Antwortet an den Zuständigenwegen mit einem Serverfehler, ohne den echten Weg zu erreichen.
    public Task LasseDieWegeScheiternAsync(int status) =>
        _seite.RouteAsync(Zustaendigenwege, route => route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = "{\"fehler\":\"fehler.intern\"}" }));

    // Der Server hat gespeichert (die Probe tut es über die API), die Antwort an den Browser aber ist ein Serverfehler: der Browser weiß es nicht und liest nach.
    public Task LasseDieWegeNachDemSpeichernScheiternAsync(Func<Task> speichere, int status) =>
        _seite.RouteAsync(Zustaendigenwege, async route =>
        {
            await speichere();
            await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = "{\"fehler\":\"fehler.intern\"}" });
        });

    public Task HebeDieUmleitungAsync() => _seite.UnrouteAsync(Zustaendigenwege);

    public Task LasseDieSucheAusfallenAsync() =>
        _seite.RouteAsync("**/api/personen-suche?*", route => route.FulfillAsync(new() { Status = 503, ContentType = "application/json", Body = "{}" }));

    // Hält die Antwort auf die Suche nach „q“ an, bis die zurückgegebene Freigabe gerufen wird; andere Suchen laufen sofort.
    public async Task<Action> HalteDieSucheNachAsync(string q)
    {
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _seite.RouteAsync("**/api/personen-suche?*", async route =>
        {
            var gesuchterText = Uri.UnescapeDataString(new Uri(route.Request.Url).Query);
            if (gesuchterText == "?q=" + q)
            {
                await freigabe.Task;
            }

            await route.ContinueAsync();
        });
        return () => freigabe.TrySetResult();
    }

    // Tippt und wartet, bis die Anfrage der Suche gesendet ist (Bedingung statt Pause).
    public async Task TippeUndWarteAufDieSucheAsync(string text)
    {
        await Feld.FocusAsync();
        await _seite.RunAndWaitForRequestAsync(() => Feld.FillAsync(text), anfrage => anfrage.Url.Contains("/api/personen-suche?", StringComparison.Ordinal));
    }

    public Task HebeDieSucheUmleitungAsync() => _seite.UnrouteAsync("**/api/personen-suche?*");

    public async Task ZeigtOptionMitZusatzAsync(string zugaenglicherName, string zusatz)
    {
        var option = _seite.GetByRole(AriaRole.Option, new() { Name = zugaenglicherName, Exact = true });
        await Assertions.Expect(option).ToHaveCountAsync(1);
        await Assertions.Expect(option).ToContainTextAsync(zusatz);
    }

    public async Task<string[]> OptionstexteAsync() => (await Optionen.AllTextContentsAsync()).Select(text => Regex.Replace(text, "\\s+", " ").Trim()).ToArray();
}

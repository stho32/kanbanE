using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber des Abschnitts „Herkunft“ im Aufgabenfenster (R00047, Artboard D0011 #herkunft-*): kennt als einziger Selektoren,
// Rollen, Wortlaute der Knöpfe und den Pfad der Herkunftswege; zählt jede Anfrage der Seite mit Methode und rohem Pfad.
internal sealed class Herkunftsabschnitt
{
    private const string Herkunftswege = "**/api/aufgaben/*/herkunft/*";
    private readonly IPage _seite;
    private readonly List<string> _anfragen = [];

    public Herkunftsabschnitt(IPage seite)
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

    private ILocator Abschnitt => _seite.Locator("#aufgabe-fenster section[data-abschnitt='herkunft']");
    private ILocator Ausloeser => Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Herkunft hinzufügen", Exact = true });
    private ILocator Auswahl => Abschnitt.GetByLabel("Anwendung", new() { Exact = true });
    private ILocator Verweis => Abschnitt.GetByRole(AriaRole.Textbox, new() { Name = "Verweis", Exact = true });
    private ILocator Hinweis => Abschnitt.Locator(".herkunft-hinweis");
    private ILocator Rueckgaengig => Hinweis.GetByRole(AriaRole.Button, new() { Name = "Rückgängig", Exact = true });
    private ILocator HinweisSchliessen => Hinweis.GetByRole(AriaRole.Button, new() { Name = "Hinweis schließen", Exact = true });
    private ILocator Verwerfen => Abschnitt.GetByRole(AriaRole.Button, new() { Name = "Verwerfen", Exact = true });
    private ILocator Meldung => Abschnitt.Locator("#aufgabe-herkunft-meldung");
    private ILocator Rueckfrage => Abschnitt.GetByRole(AriaRole.Group, new() { Name = "Entwurf verwerfen?" });
    private ILocator Entfernen(string element) => Abschnitt.GetByRole(AriaRole.Button, new() { Name = $"Herkunft {element} entfernen", Exact = true });

    // Schreibende Anfragen der Seite („PUT /api/…“), ohne Lesen; je Methode und rohem Pfad.
    public string[] SchreibendeAnfragen()
    {
        lock (_anfragen)
        {
            return _anfragen.Where(anfrage => !anfrage.StartsWith("GET ", StringComparison.Ordinal) && !anfrage.StartsWith("HEAD ", StringComparison.Ordinal))
                .ToArray();
        }
    }

    public void VergissAnfragen()
    {
        lock (_anfragen)
        {
            _anfragen.Clear();
        }
    }

    public async Task ZeigtAsync(params string[] eintraege) =>
        await Assertions.Expect(Abschnitt.Locator(".herkunft-wert")).ToHaveTextAsync(eintraege);

    public async Task ZeigtLeerzustandAsync() => await Assertions.Expect(Abschnitt.GetByText("Keine Herkunft", new() { Exact = true })).ToBeVisibleAsync();

    public async Task<int> ElementeAsync(string selektor) => await Abschnitt.Locator(selektor).CountAsync();

    public async Task<int> BedienelementeAsync() => await Abschnitt.Locator("button, input, select, a").CountAsync();

    public async Task ZeigtKeineBedienelementeAsync() => await Assertions.Expect(Abschnitt.Locator("button, input, select, a")).ToHaveCountAsync(0);

    public async Task IstNichtMehrImFensterAsync() => await Assertions.Expect(Abschnitt).ToHaveCountAsync(0);

    public async Task FormularIstZuAsync() => await Assertions.Expect(Abschnitt.Locator("form")).ToHaveCountAsync(0);

    public async Task ZeigtOhneAnwendungAsync() => await Assertions.Expect(Abschnitt.GetByText(
        "Keine Anwendung registriert. Erst wenn eine Anwendung registriert ist, kannst du eine Herkunft hinzufügen.", new() { Exact = true })).ToBeVisibleAsync();

    public async Task AuswahlFehlerAsync(string text)
    {
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-herkunft-auswahlfehler")).ToHaveTextAsync(text);
        await Assertions.Expect(Auswahl).ToHaveAttributeAsync("aria-invalid", "true");
    }

    public async Task ZeigtRueckfrageAsync() => await Assertions.Expect(Rueckfrage).ToBeVisibleAsync();

    public async Task KeineRueckfrageAsync() => await Assertions.Expect(Rueckfrage).ToHaveCountAsync(0);

    // Sichtbar heißt: im Bild und an seinem Mittelpunkt nicht verdeckt — ein Knopf unter dem Rand zählt nicht.
    public async Task VerwerfenIstSichtbarAsync()
    {
        await Assertions.Expect(Verwerfen).ToBeVisibleAsync();
        await Verwerfen.ScrollIntoViewIfNeededAsync();
        Assert.That(await IstUnverdecktAsync(Verwerfen), Is.True, "„Verwerfen“ unverdeckt");
    }

    public Task TippeVerwerfenAsync() => Verwerfen.TapAsync();

    public async Task WaehleHinzufuegenAsync()
    {
        await Ausloeser.FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
    }

    public async Task WaehleAnwendungAsync(string kuerzel) => await Auswahl.SelectOptionAsync(kuerzel);

    public async Task<string[]> AuswahlAsync() => (await Auswahl.Locator("option").AllTextContentsAsync()).ToArray();

    public async Task TippeUndDrueckeEnterAsync(string verweis)
    {
        await Verweis.FocusAsync();
        await _seite.Keyboard.PressAsync("Control+A");
        await _seite.Keyboard.InsertTextAsync(verweis);
        await _seite.Keyboard.PressAsync("Enter");
    }

    public async Task TippeAsync(string verweis)
    {
        await Verweis.FocusAsync();
        await _seite.Keyboard.InsertTextAsync(verweis);
    }

    public Task DrueckeAsync(string taste) => _seite.Keyboard.PressAsync(taste);

    public async Task<string> VerweisAsync() => await Verweis.InputValueAsync();

    public async Task VerweisIstLeerUndFokussiertAsync()
    {
        await Assertions.Expect(Verweis).ToHaveValueAsync("");
        await Assertions.Expect(Verweis).ToBeFocusedAsync();
    }

    public async Task VerweisFehlerAsync(string text)
    {
        var fehler = Abschnitt.Locator("#aufgabe-herkunft-verweisfehler");
        await Assertions.Expect(fehler).ToHaveTextAsync(text);
        await Assertions.Expect(fehler).ToHaveAttributeAsync("role", "alert");
        await Assertions.Expect(Verweis).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(Verweis).ToHaveAttributeAsync("aria-describedby", new Regex("aufgabe-herkunft-verweisfehler"));
    }

    public async Task MeldungAsync(string text) =>
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-herkunft-meldung")).ToHaveTextAsync(text);

    public async Task StatusAsync(string text) =>
        await Assertions.Expect(Abschnitt.Locator("#aufgabe-herkunft-status")).ToHaveTextAsync(text);

    public async Task EntferneMitTastaturAsync(string element)
    {
        await Entfernen(element).FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
    }

    public Task FokussiereEntfernenAsync(string element) => Entfernen(element).FocusAsync();

    public Task KlickeEntfernenAsync(string element) => Entfernen(element).ClickAsync(new() { Force = true });

    public Task KlickeRueckgaengigAsync() => Rueckgaengig.ClickAsync(new() { Force = true });

    public async Task HinweisAsync(string text)
    {
        await Assertions.Expect(Hinweis).ToHaveCountAsync(1);
        await Assertions.Expect(Hinweis.GetByRole(AriaRole.Status)).ToHaveTextAsync(text);
    }

    public async Task KeinHinweisAsync() => await Assertions.Expect(Hinweis).ToHaveCountAsync(0);

    public async Task FokusAufEntfernenAsync(string element) => await IstSichtbarFokussiertAsync(Entfernen(element));

    public async Task FokusAufHinzufuegenAsync() => await IstSichtbarFokussiertAsync(Ausloeser);

    public async Task FokusAufRueckgaengigAsync() => await Assertions.Expect(Rueckgaengig).ToBeFocusedAsync();

    public async Task FokusAufHinweisSchliessenAsync() => await IstSichtbarFokussiertAsync(HinweisSchliessen);

    public async Task FokusAufVerweisAsync() => await Assertions.Expect(Verweis).ToBeFocusedAsync();

    // Ohne Bedienelement im Abschnitt trägt die Meldung den Fokus: sie sagt, warum die Aktionen fehlen.
    public async Task FokusAufMeldungAsync(string text)
    {
        await Assertions.Expect(Meldung).ToHaveTextAsync(text);
        await IstSichtbarFokussiertAsync(Meldung);
    }

    public async Task FokusAufAuswahlAsync() => await Assertions.Expect(Auswahl).ToBeFocusedAsync();

    private async Task IstSichtbarFokussiertAsync(ILocator ziel)
    {
        await Assertions.Expect(ziel).ToBeFocusedAsync();
        var sichtbar = await ziel.EvaluateAsync<bool>("""
            element => {
                const rahmen = element.getBoundingClientRect();
                const mitte = document.elementFromPoint(rahmen.left + rahmen.width / 2, rahmen.top + rahmen.height / 2);
                return element.matches(":focus-visible") && getComputedStyle(element).outlineStyle !== "none" && (mitte === element || element.contains(mitte));
            }
            """);
        Assert.That(sichtbar, Is.True, "Fokus sichtbar und das Ziel unverdeckt");
    }

    private static async Task<bool> IstUnverdecktAsync(ILocator ziel) => await ziel.EvaluateAsync<bool>("""
        element => {
            const rahmen = element.getBoundingClientRect();
            const mitte = document.elementFromPoint(rahmen.left + rahmen.width / 2, rahmen.top + rahmen.height / 2);
            return mitte === element || element.contains(mitte);
        }
        """);

    public Task<bool> ErreicheRueckgaengigMitTabAsync() => ErreicheMitTabAsync(Rueckgaengig);

    public Task<bool> ErreicheHinweisSchliessenMitTabAsync() => ErreicheMitTabAsync(HinweisSchliessen);

    // Tab innerhalb des Fensters, bis das Ziel den Fokus hat; höchstens so oft, wie das Fenster Ziele hat.
    private async Task<bool> ErreicheMitTabAsync(ILocator ziel)
    {
        for (var schritt = 0; schritt < 40; schritt++)
        {
            await _seite.Keyboard.PressAsync("Tab");
            var istDort = await ziel.EvaluateAsync<bool>("element => document.activeElement === element");
            if (istDort)
            {
                return true;
            }

            var istImFenster = await _seite.EvaluateAsync<bool>("() => document.getElementById('aufgabe-fenster').contains(document.activeElement)");
            if (!istImFenster)
            {
                return false;
            }
        }

        return false;
    }

    public async Task<bool> IstGesperrtAsync(string element) => await Entfernen(element).GetAttributeAsync("aria-disabled") == "true";

    public async Task<bool> RueckgaengigIstGesperrtAsync() => await Rueckgaengig.GetAttributeAsync("aria-disabled") == "true";

    public async Task<bool> SkriptLiefAsync() => await _seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public async Task StelleDieUhrAsync() => await _seite.Clock.InstallAsync();

    public async Task LasseDieZeitVergehenAsync(int millisekunden) => await _seite.Clock.FastForwardAsync(millisekunden);

    // Antworten der Herkunftswege verzögern (Lesen bleibt echt) bzw. ersetzen: Status 0 bricht ab.
    public async Task VerzoegereAsync(int millisekunden) => await _seite.RouteAsync(Herkunftswege, async route =>
    {
        await Task.Delay(millisekunden);
        await route.FallbackAsync();
    });

    public async Task BeantworteAsync(string methode, int status, string koerper) => await _seite.RouteAsync(Herkunftswege, async route =>
    {
        if (route.Request.Method != methode)
        {
            await route.FallbackAsync();
            return;
        }

        if (status == 0)
        {
            await route.AbortAsync();
            return;
        }

        await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = koerper });
    });

    public Task HebeUmleitungenAufAsync() => _seite.UnrouteAllAsync();

    // Ohne Ereignisstrom kommt keine Meldung „aufgabe.geaendert“: der Stand der übrigen Abschnitte stammt dann nur aus der eigenen Antwort.
    public Task SperreDenStromAsync() => _seite.RouteAsync("**/api/ereignisse*", route => route.AbortAsync());

    public async Task<int> WennEntferntWirdDannAntwortstatusAsync(string element)
    {
        var antwort = await _seite.RunAndWaitForResponseAsync(() => EntferneMitTastaturAsync(element),
            antwort => antwort.Request.Method == "DELETE" && antwort.Url.Contains("/herkunft/", StringComparison.Ordinal));
        return antwort.Status;
    }

    public void ErwarteNurDiesenEntfernversuch(Guid aufgabe, string element)
    {
        var weg = $"/api/aufgaben/{aufgabe}/herkunft/{Uri.EscapeDataString(element)}";
        Assert.That(SchreibendeAnfragen(), Is.EqualTo(new[] { $"DELETE {weg}" }));
    }

    public async Task WarteAufAntwortAsync(string methode)
    {
        var antwort = await _seite.WaitForResponseAsync(antwort => antwort.Request.Method == methode && antwort.Url.Contains("/herkunft/", StringComparison.Ordinal),
            new() { Timeout = 10_000 });
        await antwort.FinishedAsync();
    }

    // Dieselbe Regel wie der Server (Regel in zwei Sprachen): Ergebnis des Browser-Moduls je Verweis. Die Verweise reisen als UTF-16-Einheiten,
    // sonst würde die Übergabe als JSON ein einzelnes Ersatzzeichen zu U+FFFD machen.
    public async Task<bool[]> PruefeImBrowserAsync(IReadOnlyList<string> verweise) =>
        await _seite.EvaluateAsync<bool[]>(
            "einheiten => einheiten.map(verweis => window.kanbanE.aufgabeHerkunft.pruefeVerweis(String.fromCharCode(...verweis)))",
            verweise.Select(verweis => verweis.Select(zeichen => (int)zeichen).ToArray()).ToArray());

    public async Task<bool> ScrolltWaagerechtAsync() => await _seite.EvaluateAsync<bool>("""
        () => {
            const rolle = document.querySelector("#aufgabe-fenster .aufgabe-rolle");
            const fenster = document.getElementById("aufgabe-fenster");
            return rolle.scrollWidth > rolle.clientWidth + 1 || fenster.scrollWidth > fenster.clientWidth + 1;
        }
        """);
}

using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Fläche „Anzeige“ im Kontomenü und das Thema der Seite (R00099, Artboard D0018 #anzeige): Selektoren und Wortlaute stehen nur hier.
internal sealed partial class Anmeldeseite
{
    private const string Panel = "#anzeige-panel";
    private const string SpiegelSchluessel = "kanbanE.anzeige";

    public async Task OeffneAnzeigeAsync()
    {
        await OeffneKontomenueAsync();
        await _seite.Locator("#anzeige-oeffnen").ClickAsync();
        await Assertions.Expect(_seite.Locator(Panel)).ToBeVisibleAsync();
    }

    public async Task OeffneAnzeigeMitTastaturAsync()
    {
        await _seite.Locator("#kontoknopf").FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(_seite.Locator("#kontomenue")).ToBeVisibleAsync();
        while (await _seite.EvaluateAsync<string>("() => document.activeElement.id") != "anzeige-oeffnen")
        {
            await _seite.Keyboard.PressAsync("ArrowDown");
        }

        await _seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(_seite.Locator(Panel)).ToBeVisibleAsync();
    }

    public Task SchliesseAnzeigeMitEscAsync() => _seite.Keyboard.PressAsync("Escape");

    public Task KlickeAnzeigeSchliessenAsync() => _seite.Locator("#anzeige-schliessen").ClickAsync();

    public async Task WaehleThemaAsync(string wert) => await _seite.Locator($"{Panel} input[value={wert}]").CheckAsync();

    public async Task WaehleThemaMitPfeiltasteAsync(string taste) => await _seite.Keyboard.PressAsync(taste);

    public Task<string> GewaehltesThemaAsync() =>
        _seite.EvaluateAsync<string>("() => document.querySelector('#anzeige-panel input[name=anzeige-thema]:checked')?.value ?? ''");

    public Task<string> NameDerGewaehltenWahlAsync() =>
        _seite.EvaluateAsync<string>("() => document.querySelector('#anzeige-panel input[name=anzeige-thema]:checked').closest('label').innerText.replace(/\\s+/g, ' ').trim()");

    public Task<string> NameDerNichtGewaehltenWahlAsync(string wert) =>
        _seite.EvaluateAsync<string>("wert => document.querySelector(`#anzeige-panel input[value=${wert}]`).closest('label').innerText.replace(/\\s+/g, ' ').trim()", wert);

    public Task<string?> DataThemeAsync() => _seite.EvaluateAsync<string?>("() => document.documentElement.getAttribute('data-theme')");

    public Task<string?> SpiegelAsync() => _seite.EvaluateAsync<string?>("schluessel => window.localStorage.getItem(schluessel)", SpiegelSchluessel);

    public Task SetzeSpiegelRohAsync(string text) =>
        _seite.EvaluateAsync("([schluessel, wert]) => window.localStorage.setItem(schluessel, wert)", new[] { SpiegelSchluessel, text });

    public Task EntferneSpiegelAsync() => _seite.EvaluateAsync("schluessel => window.localStorage.removeItem(schluessel)", SpiegelSchluessel);

    public Task<string[]> SpeicherschluesselAsync() =>
        _seite.EvaluateAsync<string[]>("() => [...Object.keys(window.localStorage), ...Object.keys(window.sessionStorage).map(k => 'session:' + k)].sort()");

    // Die Attribute des Wurzelelements, geordnet: Name=Wert. Das Thema darf nur data-theme verändern.
    public Task<string[]> WurzelattributeAsync() => _seite.EvaluateAsync<string[]>(
        "() => [...document.documentElement.attributes].map(a => a.name + '=' + a.value).sort()");

    public Task<int> ZaehleThemaAttributeAsync() => _seite.EvaluateAsync<int>("() => document.querySelectorAll('[data-theme]').length");

    public Task<string?> FremdeMarkeAsync() => _seite.EvaluateAsync<string?>("() => window.__x === undefined ? null : String(window.__x)");

    public Task EmuliereFarbschemaAsync(ColorScheme schema) => _seite.EmulateMediaAsync(new() { ColorScheme = schema });

    public Task<string> Farbschemaderseite() => _seite.EvaluateAsync<string>("() => getComputedStyle(document.documentElement).colorScheme");

    public Task SpieleInitScriptAsync(string skript) => _kontext.AddInitScriptAsync(skript);

    public Task SchalteDrosselungAsync(int rate) => DrosselungAsync(rate);

    private async Task DrosselungAsync(int rate)
    {
        var sitzung = await _kontext.NewCDPSessionAsync(_seite);
        await sitzung.SendAsync("Emulation.setCPUThrottlingRate", new Dictionary<string, object> { ["rate"] = rate });
    }

    public Task<bool> PanelIstSichtbarAsync() => _seite.Locator(Panel).IsVisibleAsync();

    public Task<string> FokusAsync() => _seite.EvaluateAsync<string>(
        "() => { const e = document.activeElement; return e === document.body ? 'BODY' : (e.id || e.name || e.tagName) + (e.value ? ':' + e.value : ''); }");

    public Task<string> StatusDerFlaecheAsync() => _seite.Locator("#anzeige-speicher").InnerTextAsync();

    public async Task<bool> MeldungImPanelIstSichtbarAsync() => await _seite.Locator("#anzeige-meldung").IsVisibleAsync();

    public async Task<bool> StreifenIstSichtbarAsync() => await _seite.Locator("#anzeige-streifen").IsVisibleAsync();

    public Task<string> MeldungstextAsync() => _seite.Locator("#anzeige-meldung").InnerTextAsync();

    // Lässt jede Sicherung des Themas mit `status` scheitern (Netzfehler bei 0), nach `verzoegerungInMillisekunden`; zählt die gesendeten PATCH.
    public async Task LasseSicherungScheiternAsync(int status, int verzoegerungInMillisekunden = 0)
    {
        await _seite.RouteAsync("**/api/wer/vorlieben", async route =>
        {
            Interlocked.Increment(ref _vorliebenanfragen);
            await Task.Delay(verzoegerungInMillisekunden);
            if (status == 0)
            {
                await route.AbortAsync("failed");
                return;
            }

            await route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = "{\"fehler\":\"<img src=x onerror=window.__x=1>\"}" });
        });
    }

    // Die erste Sicherung scheitert verzögert, jede weitere geht an den Server.
    public async Task LasseNurDieErsteSicherungVerzoegertScheiternAsync(int verzoegerungInMillisekunden)
    {
        var erste = true;
        await _seite.RouteAsync("**/api/wer/vorlieben", async route =>
        {
            Interlocked.Increment(ref _vorliebenanfragen);
            var istErste = erste;
            erste = false;
            if (!istErste)
            {
                await route.ContinueAsync();
                Interlocked.Increment(ref _vorliebenAbgeschlossen);
                return;
            }

            await Task.Delay(verzoegerungInMillisekunden);
            await route.FulfillAsync(new RouteFulfillOptions { Status = 503, ContentType = "application/json", Body = "{\"fehler\":\"vorlieben.ueberlastet\"}" });
            Interlocked.Increment(ref _vorliebenAbgeschlossen);
        });
    }

    public int Vorliebenanfragen => Volatile.Read(ref _vorliebenanfragen);

    private int _vorliebenanfragen;
    private int _vorliebenAbgeschlossen;

    public ILocator AnmeldeformularLocator => _seite.Locator("form#anmeldung");

    public Task<bool> ProtypIstVerschmutztAsync() => _seite.EvaluateAsync<bool>("() => ({}).thema !== undefined || Object.prototype.hasOwnProperty.call(Object.prototype, 'thema')");

    public Task<int> LangeJsonParsesAsync() => _seite.EvaluateAsync<int>("() => window.__langeParses");

    public Task WendeSatzAnAsync(string satzAlsAusdruck) => _seite.EvaluateAsync($"() => window.kanbanE.vorlieben.anwenden({satzAlsAusdruck})");

    public Task SendeStorageEreignisAsync(string? schluessel, string? neuerWert) => _seite.EvaluateAsync(
        "([schluessel, wert]) => window.dispatchEvent(new StorageEvent('storage', { key: schluessel, newValue: wert, storageArea: window.localStorage }))",
        new string?[] { schluessel, neuerWert });

    public Task FuegeVorschauenEinAsync() => _seite.EvaluateAsync(
        "() => { for (const art of ['light', 'dark']) { const v = document.createElement('div'); v.className = 'klasse-vorschau'; v.setAttribute('data-theme', art); document.body.append(v); } }");

    public Task<string[]> VorschauAttributeAsync() => _seite.EvaluateAsync<string[]>("() => [...document.querySelectorAll('.klasse-vorschau')].map(v => v.getAttribute('data-theme'))");

    public async Task OeffneKontomenueFuerMessungAsync() => await OeffneKontomenueAsync();

    public Task FuegeTextEinAsync(string text, string farbe, string grund) => _seite.EvaluateAsync(
        "([text, farbe, grund]) => { const e = document.createElement('p'); e.textContent = text; e.style.cssText = `color:${farbe};background:${grund}`; document.body.append(e); }",
        new[] { text, farbe, grund });

    // Die Live-Regionen der Fläche über ihre Rolle (nicht über die Kennung): so sieht sie auch ein Screenreader.
    public ILocator AnsageRegion => _seite.Locator(Panel).GetByRole(AriaRole.Status);

    public ILocator AlarmRegion => _seite.Locator(Panel).GetByRole(AriaRole.Alert);

    public ILocator MeldungLocator => _seite.Locator("#anzeige-meldung");

    // Bedingt warten: bis die gesteuerten Anfragen beantwortet sind und die Seite danach einen Zug lang ruhte.
    public async Task WarteAufAbgeschlosseneVorliebenanfragenAsync(int anzahl)
    {
        var ende = DateTime.UtcNow.AddSeconds(15);
        while (Volatile.Read(ref _vorliebenAbgeschlossen) < anzahl)
        {
            Assert.That(DateTime.UtcNow, Is.LessThan(ende), "die gesteuerten Anfragen wurden nicht beantwortet");
            await Task.Delay(50);
        }

        await _seite.EvaluateAsync("() => new Promise(fertig => requestAnimationFrame(() => requestAnimationFrame(fertig)))");
    }

    public async Task<Erstzug> LiesZugAsync()
    {
        var werte = await _seite.EvaluateAsync<JsonElement>("() => window.__zug");
        double? Lies(string name) => werte.GetProperty(name).ValueKind == JsonValueKind.Number ? werte.GetProperty(name).GetDouble() : null;
        return new Erstzug(Lies("themaUm"), Lies("ersterZug"));
    }

    public async Task<JsonElement> LiesWerAsync() =>
        JsonDocument.Parse(await _seite.EvaluateAsync<string>("async () => (await fetch('/api/wer', { headers: { Accept: 'application/json' } })).text()")).RootElement;
}

internal sealed record Erstzug(double? ThemaUm, double? ErsterZug);

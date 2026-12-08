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

    // Die erste Sicherung wird vor dem Server angehalten (vor dem Schreiben), bis GibErsteSicherungFrei; jede weitere geht sofort an den Server.
    // Mit statusDerZweiten antwortet die zweite Sicherung ohne den Server mit diesem Status (Schreibfehler der jüngsten Wahl).
    public async Task HalteErsteSicherungAnAsync(int? statusDerZweiten = null)
    {
        _ersteAngekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ersteFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var nummer = 0;
        await _seite.RouteAsync("**/api/wer/vorlieben", async route =>
        {
            var meine = Interlocked.Increment(ref nummer);
            Interlocked.Increment(ref _vorliebenanfragen);
            if (meine == 1)
            {
                _ersteAngekommen.TrySetResult();
                await _ersteFrei.Task;
            }

            if (meine == 2 && statusDerZweiten is not null)
            {
                await route.FulfillAsync(new RouteFulfillOptions { Status = statusDerZweiten.Value, ContentType = "application/json", Body = "{\"fehler\":\"vorlieben.ueberlastet\"}" });
                return;
            }

            await route.ContinueAsync();
        });
    }

    // Die erste Sicherung erreicht den Server sofort (mit dem Cookie der Sitzung beim Senden), ihre Antwort wird bis GibErsteSicherungFrei zurückgehalten
    // und dann unverändert oder mit `statusDerAntwort` (z. B. 401 der abgelaufenen Sitzung) an die Seite gegeben; weitere Sicherungen gehen sofort an den Server.
    public async Task HalteAntwortDerErstenSicherungAnAsync(int? statusDerAntwort = null)
    {
        _ersteAngekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ersteFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var nummer = 0;
        await _seite.RouteAsync("**/api/wer/vorlieben", async route =>
        {
            var meine = Interlocked.Increment(ref nummer);
            Interlocked.Increment(ref _vorliebenanfragen);
            if (meine != 1)
            {
                await route.ContinueAsync();
                return;
            }

            // Die Anfrage geht über einen eigenen Kontext mit den Cookies von jetzt zum Server (selbstsigniertes Zertifikat der Testinstanz).
            await using var anfragen = await _playwright.APIRequest.NewContextAsync(new() { IgnoreHTTPSErrors = true, StorageState = await _kontext.StorageStateAsync() });
            var antwort = await anfragen.FetchAsync(route.Request.Url, new() { Method = "PATCH", Headers = route.Request.Headers.Where(zeile => !new[] { "host", "content-length", "cookie", "accept-encoding" }.Contains(zeile.Key, StringComparer.OrdinalIgnoreCase)), DataByte = route.Request.PostDataBuffer });
            var koerper = await antwort.BodyAsync();
            _ersteAngekommen.TrySetResult();
            await _ersteFrei.Task;
            if (statusDerAntwort is null)
            {
                await route.FulfillAsync(new RouteFulfillOptions { Status = antwort.Status, ContentType = "application/json", BodyBytes = koerper });
            }
            else
            {
                await route.FulfillAsync(new RouteFulfillOptions { Status = statusDerAntwort.Value, ContentType = "application/json", Body = "{\"fehler\":\"sitzung\"}" });
            }

            Interlocked.Increment(ref _vorliebenAbgeschlossen);
        });
    }

    // Zählt die Sicherungen im Browser selbst, am Aufruf von fetch: ein Auftrag, der nach der Antwort der ersten noch hinausgeht, ist so sofort sichtbar,
    // ohne auf den Server oder die Zeit zu warten.
    public Task ZaehleSicherungenImBrowserAsync() => _seite.EvaluateAsync("""
        () => {
          window.__sicherungen = { gestartet: 0, beendet: 0 };
          const echt = window.fetch;
          window.fetch = function (adresse, optionen) {
            if (String(adresse).includes('/api/wer/vorlieben') && optionen && optionen.method === 'PATCH') {
              window.__sicherungen.gestartet++;
              return echt.apply(this, arguments).finally(() => { window.__sicherungen.beendet++; });
            }
            return echt.apply(this, arguments);
          };
        }
        """);

    public async Task WarteAufBeendeteSicherungenImBrowserAsync(int anzahl) =>
        await _seite.WaitForFunctionAsync("anzahl => window.__sicherungen.beendet >= anzahl", anzahl);

    public Task<int> GestarteteSicherungenImBrowserAsync() => _seite.EvaluateAsync<int>("() => window.__sicherungen.gestartet");

    public async Task WarteAufErsteSicherungAmTorAsync() => await _ersteAngekommen.Task.WaitAsync(TimeSpan.FromSeconds(15));

    public void GibErsteSicherungFrei() => _ersteFrei.TrySetResult();

    private TaskCompletionSource _ersteAngekommen = new();
    private TaskCompletionSource _ersteFrei = new();

    // Die Bedienziele der geöffneten Fläche (drei Wahlen, Schließen) und die Seitenbreite, gemessen am Viewport (R00099, UX M1).
    public async Task<Flaechenmessung> MissAnzeigeFlaecheAsync()
    {
        var werte = await _seite.EvaluateAsync<JsonElement>("""
            () => {
              const messe = element => {
                const r = element.getBoundingClientRect();
                const treffer = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
                return { name: element.innerText.replace(/\s+/g, ' ').replace(' gewählt', '').trim(), links: r.left, rechts: r.right, oben: r.top, unten: r.bottom, trifft: treffer !== null && element.contains(treffer) };
              };
              const ziele = [...document.querySelectorAll('#anzeige-panel label'), document.getElementById('anzeige-schliessen')].map(messe);
              return {
                dokumentbreite: document.documentElement.scrollWidth, viewportbreite: document.documentElement.clientWidth, viewporthoehe: window.innerHeight,
                zielgroesse: parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--kd-ziel')), ziele
              };
            }
            """);
        var ziele = werte.GetProperty("ziele").EnumerateArray()
            .Select(z => new Bedienziel(z.GetProperty("name").GetString()!, z.GetProperty("links").GetDouble(), z.GetProperty("rechts").GetDouble(),
                z.GetProperty("oben").GetDouble(), z.GetProperty("unten").GetDouble(), z.GetProperty("trifft").GetBoolean()))
            .ToArray();
        return new Flaechenmessung(werte.GetProperty("dokumentbreite").GetDouble(), werte.GetProperty("viewportbreite").GetDouble(),
            werte.GetProperty("viewporthoehe").GetDouble(), werte.GetProperty("zielgroesse").GetDouble(), ziele);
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

internal sealed record Bedienziel(string Name, double Links, double Rechts, double Oben, double Unten, bool Trifft)
{
    public double Breite => Rechts - Links;

    public double Hoehe => Unten - Oben;
}

internal sealed record Flaechenmessung(double Dokumentbreite, double Viewportbreite, double Viewporthoehe, double Zielgroesse, Bedienziel[] Ziele);

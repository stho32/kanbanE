using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite : IAsyncDisposable
{
    private const string Sitzungspfad = "/api/sitzung";
    private const string Formular = "form#anmeldung";
    private const string Netzmeldung = "Failed to load resource";
    private static string[] EndzustaendeDerAnmeldung => ["angemeldet", "passwort-eingabe", "anmelden-fehlgeschlagen", "anmelden-wartezeit", "anmelden-nicht-geklappt",
        "passwortpflicht-eingabe"];
    private static string[] EndzustaendeDesAbmeldens => ["abgemeldet", "abmelden-fehlgeschlagen"];

    private readonly IPlaywright _playwright;
    private readonly IBrowser _browser;
    private readonly IBrowserContext _kontext;
    private readonly IPage _seite;
    private readonly string _adresse;
    private readonly BrowserEreignisse<string> _konsolenfehler = new();
    private int _anmeldeanfragen;
    private int _abmeldeanfragen;
    private int _merkanfragen;
    private int _leseanfragen;
    private int _alteDateiAusgeliefert;
    private readonly Aufgabendialog _aufgabendialog;

    private Anmeldeseite(IPlaywright playwright, IBrowser browser, IBrowserContext kontext, IPage seite, string adresse)
    {
        _playwright = playwright;
        _browser = browser;
        _kontext = kontext;
        _seite = seite;
        _adresse = adresse;
        _aufgabendialog = new Aufgabendialog(seite);
    }

    public int Anmeldeanfragen => Volatile.Read(ref _anmeldeanfragen);

    public int Abmeldeanfragen => Volatile.Read(ref _abmeldeanfragen);

    public int Merkanfragen => Volatile.Read(ref _merkanfragen);

    public int Leseanfragen => Volatile.Read(ref _leseanfragen);

    public IReadOnlyList<string> Konsolenfehler => _konsolenfehler.Momentaufnahme().Where(text => !text.StartsWith(Netzmeldung, StringComparison.Ordinal)).ToArray();

    public string Adresse => _seite.Url;

    public Boardumschalter Boardumschalter => new(_seite);
    internal Boardkopiedialog Boardkopie => new(_seite);

    public BoardwechselImBrowser Boardwechsel => new(_seite);

    public Boardsicht Boardsicht => new(_seite);

    internal Reservierungsansicht Reservierungen => new(_seite);

    internal SpaltenmenueImBrowser Spaltenmenue => new(_seite);

    internal SpaltenlageImBrowser Spaltenlage => new(_seite);
    internal HandySicht HandySicht => new(_seite);

    public Fortschrittsansicht Fortschritt => new(_seite);

    public Boardinfo Boardinfo => new(_seite);

    public Aufgabendialog Aufgabendialog => _aufgabendialog;

    internal Zustaendigenauswahl Zustaendigenauswahl => new(_seite);

    internal Signalansicht Signale => new(_seite);

    internal Klassenansicht Klassen => new(_seite);

    // Wie der Browser die Schreibrichtung eines Namens im Verbund behandelt: der berechnete Wert von unicode-bidi je Treffer.
    internal async Task<string[]> SchreibrichtungsgrenzenAsync(string selektor)
    {
        var treffer = _seite.Locator(selektor);
        await Microsoft.Playwright.Assertions.Expect(treffer.First).ToBeVisibleAsync();
        var werte = await treffer.EvaluateAllAsync<string[]>("elemente => elemente.map(e => getComputedStyle(e).unicodeBidi)");
        return werte;
    }

    internal Benutzermaske Benutzer => new(_seite);

    public async Task WarteAufMerkanfragenAsync(int anzahl)
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende && Merkanfragen < anzahl)
        {
            await Task.Delay(20);
        }

        Assert.That(Merkanfragen, Is.EqualTo(anzahl));
    }

    public int AlteEinrichtungsdateiAusDemCacheAusgeliefert => Volatile.Read(ref _alteDateiAusgeliefert);

    public static async Task<Anmeldeseite> StarteAsync(string adresse, string schluesselPin, Seitenbreite breite, Darstellung darstellung)
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Channel = darstellung.MitRueckwaertsCache ? "chromium" : null,
            Args = [$"--ignore-certificate-errors-spki-list={schluesselPin}"],
            IgnoreDefaultArgs = darstellung.MitRueckwaertsCache ? ["--disable-back-forward-cache"] : null
        });
        var kontext = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = breite.Breite, Height = breite.Hoehe },
            HasTouch = darstellung.IstTouch,
            IsMobile = darstellung.IstTouch,
            ColorScheme = darstellung.Farbschema,
            TimezoneId = darstellung.Zeitzone
        });
        var seite = await kontext.NewPageAsync();
        var anmeldeseite = new Anmeldeseite(playwright, browser, kontext, seite, adresse);
        anmeldeseite.BeobachteSeite();
        return anmeldeseite;
    }

    public async Task SpieleEinrichtungsdateiAusDemCacheAsync(string inhalt)
    {
        // Ein Cache-Treffer des Browsers ist an die genaue Adresse gebunden: nur `/einrichtung.js` ohne Versionsangabe trifft die alte Datei.
        await _seite.RouteAsync(new Regex("/einrichtung\\.js$"), async route =>
        {
            Interlocked.Increment(ref _alteDateiAusgeliefert);
            await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "text/javascript", Body = inhalt });
        });
    }

    public async Task OeffneAsync(string pfad)
    {
        await _seite.GotoAsync($"{_adresse}{pfad}", new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await WarteAufEndzustandDesLadensAsync();
    }

    public async Task ZurueckAsync()
    {
        await _seite.GoBackAsync(new PageGoBackOptions { WaitUntil = WaitUntilState.Load });
        await WarteAufEndzustandDesLadensAsync();
    }

    public async Task NeuLadenAsync()
    {
        await _seite.ReloadAsync(new PageReloadOptions { WaitUntil = WaitUntilState.Load });
        await WarteAufEndzustandDesLadensAsync();
    }

    public async Task<string> ZustandAsync()
    {
        return await _seite.EvaluateAsync<string>("() => document.body.dataset.zustand || ''");
    }

    public async Task MeldeAnAsync(string anmeldename, string passwort)
    {
        await _seite.Locator($"{Formular} #anmeldename-anmeldung").FillAsync(anmeldename);
        await Passwortfeld().FillAsync(passwort);
        await _seite.Locator($"{Formular} button[type=submit]").ClickAsync();
        await WarteAufEinenDerZustaendeAsync(EndzustaendeDerAnmeldung);
    }

    public async Task KlickePasswortAnzeigenAsync()
    {
        await _seite.Locator($"{Formular} .btn-sicht").ClickAsync();
    }

    public async Task TippePruefwortAsync(string pruefwort)
    {
        await Passwortfeld().FillAsync(pruefwort);
    }

    public async Task<Passwortfeldzustand> PasswortfeldzustandAsync()
    {
        var werte = await _seite.EvaluateAsync<string[]>("""
            () => {
              const feld = document.getElementById('passwort-anmeldung');
              const knopf = document.querySelector('#anmeldung .btn-sicht');
              return [feld.type, knopf.getAttribute('aria-pressed'), feld.value, feld.getAttribute('aria-describedby') || '', knopf.textContent.trim()];
            }
            """);
        return new Passwortfeldzustand(werte[0], werte[1], werte[2], werte[3], werte[4]);
    }

    public async Task<bool> BeschreibtDasPasswortfeldAsync(string erwarteterText)
    {
        return await IstBeschreibungAsync(erwarteterText);
    }

    public async Task<bool> HatDasPasswortfeldKeineBeschreibungAsync()
    {
        return await IstBeschreibungAsync("");
    }

    public async Task<Ringkontrast> RingkontrastDesMenueeintragsAsync()
    {
        await _seite.Locator("#kontoknopf").FocusAsync();
        await _seite.Keyboard.PressAsync("Enter");
        await _seite.Keyboard.PressAsync("ArrowUp");
        await _seite.WaitForFunctionAsync("() => document.activeElement && document.activeElement.id === 'abmelden'");
        var werte = await _seite.EvaluateAsync<double[]>("""
            () => {
              const wandle = (farbe) => {
                const leinwand = document.createElement('canvas');
                leinwand.width = 1;
                leinwand.height = 1;
                const stift = leinwand.getContext('2d', { willReadFrequently: true });
                stift.fillStyle = '#000000';
                stift.fillStyle = farbe;
                stift.fillRect(0, 0, 1, 1);
                return Array.from(stift.getImageData(0, 0, 1, 1).data.slice(0, 3));
              };
              const leuchtdichte = ([r, g, b]) => {
                const linear = (kanal) => { const wert = kanal / 255; return wert <= 0.03928 ? wert / 12.92 : Math.pow((wert + 0.055) / 1.055, 2.4); };
                return 0.2126 * linear(r) + 0.7152 * linear(g) + 0.0722 * linear(b);
              };
              const eintrag = document.getElementById('abmelden');
              const menue = document.getElementById('kontomenue');
              const stil = getComputedStyle(eintrag);
              const ring = leuchtdichte(wandle(stil.outlineColor));
              const flaeche = leuchtdichte(wandle(getComputedStyle(menue).backgroundColor));
              const heller = Math.max(ring, flaeche);
              const dunkler = Math.min(ring, flaeche);
              return [(heller + 0.05) / (dunkler + 0.05), parseFloat(stil.outlineWidth), stil.outlineStyle === 'none' ? 0 : 1];
            }
            """);
        await _seite.Keyboard.PressAsync("Escape");
        return new Ringkontrast(werte[0], werte[1], werte[2] > 0);
    }

    public async Task<Ansageregion> AnsageregionAsync()
    {
        var werte = await _seite.EvaluateAsync<string[]>("""
            () => {
              const region = document.getElementById('ansage');
              if (!region) return ['fehlt', '', '', ''];
              const stil = getComputedStyle(region);
              const verborgen = region.closest('[hidden]') !== null || stil.display === 'none' || stil.visibility === 'hidden';
              const beschaeftigt = region.closest('[aria-busy="true"]') !== null;
              return ['da', region.getAttribute('role') || '', [verborgen ? 'verborgen' : 'im-baum', beschaeftigt ? 'beschaeftigt' : ''].filter(Boolean).join('+'), region.textContent.trim()];
            }
            """);
        return new Ansageregion(werte[0] == "da", werte[1], werte[2], werte[3]);
    }

    public async Task<Anmeldeformular> FormularAsync()
    {
        return new Anmeldeformular(
            await _seite.Locator($"{Formular} #anmeldename-anmeldung").InputValueAsync(),
            await Passwortfeld().InputValueAsync(),
            await _seite.Locator(Formular).IsVisibleAsync());
    }

    public async Task MeldeAbAsync()
    {
        await KlickeAbmeldenAsync();
        await WarteAufAbgemeldetAsync();
    }

    public async Task KlickeAbmeldenAsync()
    {
        await OeffneKontomenueAsync();
        await _seite.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Abmelden" }).ClickAsync();
    }

    public Task WarteAufAbgemeldetAsync() => WarteAufEinenDerZustaendeAsync(EndzustaendeDesAbmeldens);

    public async Task KlickeErneutVersuchenAsync()
    {
        await _seite.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Erneut versuchen" }).ClickAsync();
        await WarteAufEinenDerZustaendeAsync(EndzustaendeDesAbmeldens);
    }

    public async Task<bool> IstAbmeldenBedienbarAsync()
    {
        await OeffneKontomenueAsync();
        var eintrag = _seite.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Abmelden" });
        var istBedienbar = await eintrag.IsVisibleAsync() && await eintrag.IsEnabledAsync() && await eintrag.GetAttributeAsync("aria-disabled") != "true";
        await _seite.Keyboard.PressAsync("Escape");
        return istBedienbar;
    }

    public async Task LasseAbmeldenScheiternAsync(Ausfall ausfall)
    {
        await _seite.RouteAsync($"**{Sitzungspfad}", async route =>
        {
            var istAbmelden = route.Request.Method == "DELETE";
            if (!istAbmelden)
            {
                await route.ContinueAsync();
                return;
            }

            await Falle(route, ausfall);
        });
    }

    public async Task LasseAnmeldenMitAntwortAsync(int status, string inhalt, string retryAfter)
    {
        await _seite.RouteAsync($"**{Sitzungspfad}", async route =>
        {
            var istAnmelden = route.Request.Method == "POST";
            if (!istAnmelden)
            {
                await route.ContinueAsync();
                return;
            }

            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = status,
                ContentType = "application/json",
                Body = inhalt,
                Headers = new Dictionary<string, string> { ["Retry-After"] = retryAfter, ["Cache-Control"] = "no-store" }
            });
        });
    }

    public async Task HebeAbfangenAufAsync()
    {
        await _seite.UnrouteAllAsync(new PageUnrouteAllOptions { Behavior = UnrouteBehavior.Wait });
    }

    public async Task<string> AnmeldenameInDerKopfzeileAsync()
    {
        var kontoknopf = _seite.Locator("#kontoknopf");
        var istSichtbar = await kontoknopf.IsVisibleAsync();
        if (!istSichtbar)
        {
            return "";
        }

        return (await kontoknopf.InnerTextAsync()).Trim();
    }

    public async Task<string> WarnmeldungAsync()
    {
        return await ErsterSichtbarerTextAsync("[role=alert]:visible:not(:empty)");
    }

    public async Task<string> StatusmeldungAsync()
    {
        return await ErsterSichtbarerTextAsync("[role=status]:visible:not(.nur-screen), #abgemeldet:visible");
    }

    public async Task<string> SichtbarerTextAsync()
    {
        return await _seite.Locator("body").InnerTextAsync();
    }

    public async Task<string> TitelAsync()
    {
        return await _seite.TitleAsync();
    }

    public async Task<string> FokussiertesElementAsync()
    {
        return await _seite.EvaluateAsync<string>("""
            () => {
              const element = document.activeElement;
              if (!element) return '';
              const label = element.labels && element.labels.length ? element.labels[0].innerText.trim() : '';
              return label || element.innerText.trim();
            }
            """);
    }

    public async Task<IReadOnlyList<Breitenmessung>> MissBreitenAsync(params int[] breiten)
    {
        var messungen = new List<Breitenmessung>();
        foreach (var breite in breiten)
        {
            await _seite.SetViewportSizeAsync(breite, 800);
            var werte = await _seite.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
            messungen.Add(new Breitenmessung(breite, werte[0], werte[1]));
        }

        await _seite.SetViewportSizeAsync(Seitenbreite.Breit.Breite, Seitenbreite.Breit.Hoehe);
        return messungen;
    }

    public async Task<int> WerBinIchStatusAsync()
    {
        return await _seite.EvaluateAsync<int>("() => fetch('/api/wer').then(antwort => antwort.status)");
    }

    public async Task<string?> SitzungscookieAsync()
    {
        var cookies = await _kontext.CookiesAsync();
        return cookies.FirstOrDefault(cookie => cookie.Name == "__Host-kanbanE-sitzung")?.Value;
    }

    public async ValueTask DisposeAsync()
    {
        await _kontext.CloseAsync();
        await _browser.DisposeAsync();
        _playwright.Dispose();
    }

    private async Task WarteAufEndzustandDesLadensAsync()
    {
        await _seite.WaitForFunctionAsync("() => document.body.dataset.zustand && document.body.dataset.zustand !== 'laedt'");
    }

    private async Task WarteAufEinenDerZustaendeAsync(string[] zustaende)
    {
        var liste = JsonSerializer.Serialize(zustaende);
        await _seite.WaitForFunctionAsync($"() => {liste}.includes(document.body.dataset.zustand)");
    }

    private async Task OeffneKontomenueAsync()
    {
        var kontoknopf = _seite.Locator("#kontoknopf");
        var istOffen = await kontoknopf.GetAttributeAsync("aria-expanded") == "true";
        if (!istOffen)
        {
            await kontoknopf.ClickAsync();
        }
    }

    private async Task<string> ErsterSichtbarerTextAsync(string auswahl)
    {
        var treffer = _seite.Locator(auswahl);
        var anzahl = await treffer.CountAsync();
        if (anzahl == 0)
        {
            return "";
        }

        return (await treffer.First.InnerTextAsync()).Trim();
    }

    private async Task<bool> IstBeschreibungAsync(string erwartet)
    {
        try
        {
            await Assertions.Expect(Passwortfeld()).ToHaveAccessibleDescriptionAsync(erwartet, new LocatorAssertionsToHaveAccessibleDescriptionOptions { Timeout = 1000 });
            return true;
        }
        catch (PlaywrightException)
        {
            return false;
        }
    }

    private ILocator Passwortfeld()
    {
        return _seite.Locator($"{Formular} #passwort-anmeldung");
    }

    private void BeobachteSeite()
    {
        _seite.Console += (_, nachricht) =>
        {
            if (nachricht.Type == "error")
            {
                _konsolenfehler.Erfasse(nachricht.Text);
            }
        };
        _seite.PageError += (_, ausnahme) => _konsolenfehler.Erfasse(ausnahme);
        _seite.Request += (_, anfrage) => ZaehleSitzungsanfrage(anfrage);
        _seite.Request += (_, anfrage) => MerkeApiAnfrage(anfrage);
    }

    private void ZaehleSitzungsanfrage(IRequest anfrage)
    {
        var istSitzung = anfrage.Url.EndsWith(Sitzungspfad, StringComparison.Ordinal);
        if (istSitzung && anfrage.Method == "POST")
        {
            Interlocked.Increment(ref _anmeldeanfragen);
        }

        if (istSitzung && anfrage.Method == "DELETE")
        {
            Interlocked.Increment(ref _abmeldeanfragen);
        }

        if (anfrage.Method == "GET" && Lesepfad().IsMatch(anfrage.Url))
        {
            Interlocked.Increment(ref _leseanfragen);
        }

        var istMerken = anfrage.Method == "POST" && Merkpfad().IsMatch(anfrage.Url);
        if (istMerken)
        {
            Interlocked.Increment(ref _merkanfragen);
        }
    }

    [GeneratedRegex("/api/boards/[^/?]+\\?kartenProSpalte=")]
    private static partial Regex Lesepfad();

    [GeneratedRegex("/api/boards/[^/?]+/benutzt$")]
    private static partial Regex Merkpfad();

    private static async Task Falle(IRoute route, Ausfall ausfall)
    {
        switch (ausfall)
        {
            case Ausfall.Netzfehler:
                await route.AbortAsync("connectionfailed");
                return;
            case Ausfall.Serverfehler:
                await route.FulfillAsync(new RouteFulfillOptions { Status = 503, Body = "" });
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(ausfall), ausfall, "Dieser Ausfall ist beim Abmelden nicht vorgesehen.");
        }
    }
}

internal sealed record Anmeldeformular(string Anmeldename, string Passwort, bool IstSichtbar);

internal sealed record Passwortfeldzustand(string Typ, string Gedrueckt, string Wert, string BeschriebenDurch, string Knopftext);

internal sealed record Ringkontrast(double Verhaeltnis, double Breite, bool IstSichtbar);

internal sealed record Ansageregion(bool Existiert, string Rolle, string Lage, string Text);

// MitRueckwaertsCache: Playwright schaltet den Rückwärts-Cache des Browsers sonst ab; nur Proben, die ihn brauchen, schalten ihn ein.
public sealed record Darstellung(bool IstTouch, bool IstDunkel, bool MitRueckwaertsCache = false, string? Zeitzone = null)
{
    public static readonly Darstellung Desktop = new(false, false);

    public ColorScheme Farbschema
    {
        get
        {
            if (IstDunkel)
            {
                return ColorScheme.Dark;
            }

            return ColorScheme.Light;
        }
    }

    public override string ToString()
    {
        var geraet = "desktop";
        if (IstTouch)
        {
            geraet = "touch";
        }

        var schema = "hell";
        if (IstDunkel)
        {
            schema = "dunkel";
        }

        return geraet + "-" + schema;
    }
}

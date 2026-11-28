using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Anmeldeseite : IAsyncDisposable
{
    private const string Sitzungspfad = "/api/sitzung";
    private const string Formular = "form#anmeldung";
    private const string Netzmeldung = "Failed to load resource";
    private static readonly string[] EndzustaendeDerAnmeldung = ["angemeldet", "anmelden-fehlgeschlagen", "anmelden-nicht-geklappt"];
    private static readonly string[] EndzustaendeDesAbmeldens = ["abgemeldet", "abmelden-fehlgeschlagen"];

    private readonly IPlaywright _playwright;
    private readonly IBrowser _browser;
    private readonly IBrowserContext _kontext;
    private readonly IPage _seite;
    private readonly string _adresse;
    private readonly List<string> _konsolenfehler = [];
    private int _anmeldeanfragen;
    private int _abmeldeanfragen;

    private Anmeldeseite(IPlaywright playwright, IBrowser browser, IBrowserContext kontext, IPage seite, string adresse)
    {
        _playwright = playwright;
        _browser = browser;
        _kontext = kontext;
        _seite = seite;
        _adresse = adresse;
    }

    public int Anmeldeanfragen => Volatile.Read(ref _anmeldeanfragen);

    public int Abmeldeanfragen => Volatile.Read(ref _abmeldeanfragen);

    public IReadOnlyList<string> Konsolenfehler => _konsolenfehler.Where(text => !text.StartsWith(Netzmeldung, StringComparison.Ordinal)).ToArray();

    public string Adresse => _seite.Url;

    public static async Task<Anmeldeseite> StarteAsync(string adresse, string schluesselPin, Seitenbreite breite)
    {
        Browserpfad.StelleSicher();
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = [$"--ignore-certificate-errors-spki-list={schluesselPin}"]
        });
        var kontext = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = breite.Breite, Height = breite.Hoehe }
        });
        var seite = await kontext.NewPageAsync();
        var anmeldeseite = new Anmeldeseite(playwright, browser, kontext, seite, adresse);
        anmeldeseite.BeobachteSeite();
        return anmeldeseite;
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

    public async Task<Anmeldeformular> FormularAsync()
    {
        return new Anmeldeformular(
            await _seite.Locator($"{Formular} #anmeldename-anmeldung").InputValueAsync(),
            await Passwortfeld().InputValueAsync(),
            await Passwortfeld().GetAttributeAsync("type") ?? "",
            await _seite.Locator(Formular).IsVisibleAsync());
    }

    public async Task MeldeAbAsync()
    {
        await OeffneKontomenueAsync();
        await _seite.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Abmelden" }).ClickAsync();
        await WarteAufEinenDerZustaendeAsync(EndzustaendeDesAbmeldens);
    }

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
        return await ErsterSichtbarerTextAsync("[role=alert]:visible");
    }

    public async Task<string> StatusmeldungAsync()
    {
        return await ErsterSichtbarerTextAsync("[role=status]:visible:not(.nur-screen)");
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
                _konsolenfehler.Add(nachricht.Text);
            }
        };
        _seite.PageError += (_, ausnahme) => _konsolenfehler.Add(ausnahme);
        _seite.Request += (_, anfrage) =>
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
        };
    }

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

internal sealed record Anmeldeformular(string Anmeldename, string Passwort, string TypPasswort, bool IstSichtbar);

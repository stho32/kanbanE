using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Einrichtungsseite : IAsyncDisposable
{
    private const string Einrichtungspfad = "/api/einrichtung/superadmin";
    private const string Instanzpfad = "/api/instanz";
    private const string Sitzungscookie = "__Host-kanbanE-sitzung";

    private readonly IPlaywright _playwright;
    private readonly IBrowser _browser;
    private readonly IBrowserContext _kontext;
    private readonly IPage _seite;
    private readonly string _adresse;
    private readonly BrowserEreignisse<string> _konsolenfehler = new();
    private int _einrichtungsanfragen;
    private TaskCompletionSource? _festlegenFreigabe;

    private Einrichtungsseite(IPlaywright playwright, IBrowser browser, IBrowserContext kontext, IPage seite, string adresse)
    {
        _playwright = playwright;
        _browser = browser;
        _kontext = kontext;
        _seite = seite;
        _adresse = adresse;
    }

    public int Einrichtungsanfragen => Volatile.Read(ref _einrichtungsanfragen);

    public FeldkontrastImBrowser Feldkontrast => new(_seite);

    public IReadOnlyList<string> Konsolenfehler => _konsolenfehler.Momentaufnahme();

    public static async Task<Einrichtungsseite> StarteAsync(string adresse, string schluesselPin, Seitenbreite breite)
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = [$"--ignore-certificate-errors-spki-list={schluesselPin}"]
        });
        var kontext = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = breite.Breite, Height = breite.Hoehe },
            HasTouch = breite.IstTouch,
            IsMobile = breite.IstTouch
        });
        var seite = await kontext.NewPageAsync();
        var einrichtungsseite = new Einrichtungsseite(playwright, browser, kontext, seite, adresse);
        einrichtungsseite.BeobachteSeite();
        return einrichtungsseite;
    }

    public async Task OeffneAsync()
    {
        await _seite.GotoAsync($"{_adresse}/", new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await WarteAufEndzustandDesLadensAsync();
    }

    public async Task<TaskCompletionSource> OeffneMitZurueckgehaltenerInstanzAsync()
    {
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await _seite.RouteAsync($"**{Instanzpfad}", async route =>
        {
            await freigabe.Task;
            await route.ContinueAsync();
        });
        await _seite.GotoAsync($"{_adresse}/", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await WarteAufZustandAsync("laedt");
        return freigabe;
    }

    public async Task OeffneMitAusfallDerInstanzAsync(Ausfall ausfall)
    {
        await _seite.RouteAsync($"**{Instanzpfad}", route => Falle(route, ausfall));
        await _seite.GotoAsync($"{_adresse}/", new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await WarteAufZustandAsync("ladefehler");
    }

    public async Task WarteAufEndzustandDesLadensAsync()
    {
        await _seite.WaitForFunctionAsync("() => document.body.dataset.zustand && document.body.dataset.zustand !== 'laedt'");
    }

    public async Task WarteAufZustandAsync(string zustand)
    {
        await _seite.WaitForFunctionAsync($"() => document.body.dataset.zustand === '{zustand}'");
    }

    public async Task<string> ZustandAsync()
    {
        return await _seite.EvaluateAsync<string>("() => document.body.dataset.zustand || ''");
    }

    public async Task HalteFestlegenAnAsync()
    {
        _festlegenFreigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = _festlegenFreigabe;
        await _seite.RouteAsync($"**{Einrichtungspfad}", async route =>
        {
            await freigabe.Task;
            await route.ContinueAsync();
        });
    }

    public void GibFestlegenFrei()
    {
        _festlegenFreigabe?.TrySetResult();
    }

    public async Task LasseFestlegenScheiternAsync(Ausfall ausfall)
    {
        await _seite.RouteAsync($"**{Einrichtungspfad}", route => Falle(route, ausfall));
    }

    public async Task HebeAbfangenAufAsync()
    {
        await _seite.UnrouteAllAsync(new PageUnrouteAllOptions { Behavior = UnrouteBehavior.Wait });
    }

    public async Task GibPasswoerterEinAsync(string passwort, string wiederholung)
    {
        await Passwortfeld().FillAsync(passwort);
        await Wiederholungsfeld().FillAsync(wiederholung);
    }

    public async Task MeldeSuperadminAnAsync(string passwort)
    {
        await MeldeAnAsync("superadmin", passwort);
    }

    public async Task MeldeAnAsync(string anmeldename, string passwort)
    {
        await _seite.Locator("#anmeldename-anmeldung").FillAsync(anmeldename);
        await _seite.Locator("#passwort-anmeldung").FillAsync(passwort);
        await _seite.Locator("#anmelden-knopf").ClickAsync();
    }

    public async Task OeffneKontoAsync()
    {
        await _seite.Locator("#kontoknopf").ClickAsync();
    }

    public async Task MeldeAbAsync()
    {
        await _seite.Locator("#abmelden").PressAsync("Enter");
    }

    public async Task SendeAblageordnerAsync(string ordner)
    {
        await _seite.Locator("#ablagepfad").FillAsync(ordner);
        await _seite.GetByRole(AriaRole.Button, new() { Name = "Speichern und loslegen" }).ClickAsync();
    }

    public async Task WarteAufAblagemeldungAsync(string meldung)
    {
        await _seite.GetByText(meldung, new() { Exact = true }).WaitForAsync();
    }

    public Task<string> AblageeingabeAsync() => _seite.Locator("#ablagepfad").InputValueAsync();

    public async Task KlickeSuperadminAnlegenAsync()
    {
        await Anlegeknopf().ClickAsync();
    }

    public async Task KlickePasswortAnzeigenAsync(string feldname)
    {
        var feldId = feldname == "Passwort" ? "passwort" : "wiederholung";
        await _seite.Locator($".btn-sicht[aria-controls={feldId}]").ClickAsync();
    }

    public async Task KlickeDoppeltUndDrueckeEnterAsync()
    {
        await Anlegeknopf().DblClickAsync(new LocatorDblClickOptions { Force = true });
        await Wiederholungsfeld().PressAsync("Enter");
        await _seite.EvaluateAsync("() => document.getElementById('einrichtung').requestSubmit()");
    }

    public async Task<Knopfzustand> AnlegeknopfAsync()
    {
        var knopf = _seite.Locator("form#einrichtung button[type=submit]");
        var text = (await knopf.InnerTextAsync()).Trim();
        var istAktiv = await knopf.IsEnabledAsync();
        var formularIstBeschaeftigt = await _seite.Locator("form#einrichtung").GetAttributeAsync("aria-busy");
        return new Knopfzustand(text, istAktiv, formularIstBeschaeftigt == "true");
    }

    public async Task<string> SichtbarerTextAsync()
    {
        return await _seite.Locator("body").InnerTextAsync();
    }

    public async Task<int> AnzahlSichtbarerEingabefelderAsync()
    {
        return await _seite.Locator("input:visible").CountAsync();
    }

    public async Task<Formularansicht> FormularAsync()
    {
        var anmeldename = _seite.Locator("form#einrichtung").GetByLabel("Anmeldename", new LocatorGetByLabelOptions { Exact = true });
        return new Formularansicht(
            await anmeldename.InputValueAsync(),
            await anmeldename.GetAttributeAsync("readonly") is not null,
            await Passwortfeld().GetAttributeAsync("type") ?? "",
            await Wiederholungsfeld().GetAttributeAsync("type") ?? "",
            await Passwortfeld().InputValueAsync(),
            await Wiederholungsfeld().InputValueAsync(),
            await Passwortfeld().IsEnabledAsync(),
            await Wiederholungsfeld().IsEnabledAsync());
    }

    public async Task<string> FeldmeldungAsync(string feldname)
    {
        var feld = _seite.Locator("form#einrichtung").GetByLabel(feldname, new LocatorGetByLabelOptions { Exact = true });
        var beschreibungen = await feld.GetAttributeAsync("aria-describedby") ?? "";
        var istUngueltig = await feld.GetAttributeAsync("aria-invalid") == "true";
        if (!istUngueltig)
        {
            return "";
        }

        var texte = new List<string>();
        foreach (var id in beschreibungen.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var element = _seite.Locator($"#{id}[role=alert]");
            var istMeldung = await element.CountAsync() == 1 && await element.IsVisibleAsync();
            if (istMeldung)
            {
                texte.Add((await element.InnerTextAsync()).Trim());
            }
        }

        return string.Join(" ", texte);
    }

    public async Task<string> MeldungAsync()
    {
        var meldungen = _seite.Locator(".meldung[role=alert]:visible:not(:empty)");
        var anzahl = await meldungen.CountAsync();
        if (anzahl == 0)
        {
            return "";
        }

        return (await meldungen.First.InnerTextAsync()).Trim();
    }

    public async Task<string> StatuszeileAsync()
    {
        var zeilen = _seite.Locator("[role=status]:visible:not(.nur-screen)");
        var anzahl = await zeilen.CountAsync();
        if (anzahl == 0)
        {
            return "";
        }

        return (await zeilen.First.InnerTextAsync()).Trim();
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

    public async Task<string> ChipDesSchritts2Async()
    {
        return (await _seite.Locator("#schritt2 .lbl").InnerTextAsync()).Trim();
    }

    public async Task NeuLadenAsync()
    {
        await _seite.ReloadAsync(new PageReloadOptions { WaitUntil = WaitUntilState.Load });
        await WarteAufEndzustandDesLadensAsync();
    }

    public async Task KlickeSeiteNeuLadenAsync()
    {
        var neuGeladen = _seite.WaitForLoadStateAsync(LoadState.Load);
        await _seite.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Seite neu laden" }).ClickAsync();
        await _seite.WaitForURLAsync($"{_adresse}/**");
        await neuGeladen;
        await WarteAufEndzustandDesLadensAsync();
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

        return messungen;
    }

    public async Task<bool> IstAnlegeknopfBeiOffenerTastaturErreichbarAsync()
    {
        await _seite.SetViewportSizeAsync(375, 500);
        await Anlegeknopf().ScrollIntoViewIfNeededAsync();
        return await Anlegeknopf().EvaluateAsync<bool>("""
            knopf => {
              const rahmen = knopf.getBoundingClientRect();
              const mitteX = rahmen.left + rahmen.width / 2;
              const mitteY = rahmen.top + rahmen.height / 2;
              const imBild = rahmen.top >= 0 && rahmen.bottom <= window.innerHeight && rahmen.left >= 0 && rahmen.right <= window.innerWidth;
              const getroffen = document.elementFromPoint(mitteX, mitteY);
              return imBild && (getroffen === knopf || knopf.contains(getroffen));
            }
            """);
    }

    public async Task<Cookieansicht?> SitzungscookieAsync()
    {
        var cookies = await _kontext.CookiesAsync();
        var sitzung = cookies.FirstOrDefault(cookie => cookie.Name == Sitzungscookie);
        if (sitzung is null)
        {
            return null;
        }

        return new Cookieansicht(sitzung.Value, sitzung.HttpOnly, sitzung.Secure, sitzung.SameSite.ToString(), sitzung.Path);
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

    public async Task<string> WerBinIchAnmeldenameAsync()
    {
        var inhalt = await _seite.EvaluateAsync<string>("() => fetch('/api/wer').then(antwort => antwort.text())");
        using var dokument = JsonDocument.Parse(inhalt);
        return dokument.RootElement.GetProperty("anmeldename").GetString() ?? "";
    }

    public async ValueTask DisposeAsync()
    {
        GibFestlegenFrei();
        await _kontext.CloseAsync();
        await _browser.DisposeAsync();
        _playwright.Dispose();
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
        _seite.Request += (_, anfrage) =>
        {
            var istEinrichtung = anfrage.Method == "POST" && anfrage.Url.EndsWith(Einrichtungspfad, StringComparison.Ordinal);
            if (istEinrichtung)
            {
                Interlocked.Increment(ref _einrichtungsanfragen);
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
            case Ausfall.FalscherInhaltstyp:
                var kopfzeilen = new Dictionary<string, string>(route.Request.Headers) { ["content-type"] = "text/plain" };
                await route.ContinueAsync(new RouteContinueOptions { Headers = kopfzeilen });
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(ausfall), ausfall, "Unbekannter Ausfall.");
        }
    }

    private ILocator Passwortfeld()
    {
        return _seite.Locator("form#einrichtung").GetByLabel("Passwort", new LocatorGetByLabelOptions { Exact = true });
    }

    private ILocator Wiederholungsfeld()
    {
        return _seite.Locator("form#einrichtung").GetByLabel("Passwort wiederholen", new LocatorGetByLabelOptions { Exact = true });
    }

    private ILocator Anlegeknopf()
    {
        return _seite.Locator("form#einrichtung button[type=submit]");
    }
}

public enum Ausfall
{
    Netzfehler,
    Serverfehler,
    FalscherInhaltstyp
}

internal sealed record Seitenbreite(int Breite, int Hoehe, bool IstTouch = false)
{
    public static readonly Seitenbreite Breit = new(1280, 900);
}

internal sealed record Knopfzustand(string Text, bool IstAktiv, bool FormularIstBeschaeftigt);

internal sealed record Formularansicht(
    string Anmeldename,
    bool AnmeldenameIstNurLesbar,
    string TypPasswort,
    string TypWiederholung,
    string WertPasswort,
    string WertWiederholung,
    bool PasswortIstAktiv,
    bool WiederholungIstAktiv);

internal sealed record Breitenmessung(int Breite, int ScrollBreite, int ClientBreite)
{
    public bool OhneWaagrechtesScrollen => ScrollBreite <= ClientBreite && ClientBreite == Breite;
}

internal sealed record Cookieansicht(string Wert, bool HttpOnly, bool Secure, string SameSite, string Pfad);

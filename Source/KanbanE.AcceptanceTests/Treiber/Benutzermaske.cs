using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Benutzermaske(IPage seite)
{
    public const string Listenroute = "#/instanz/benutzer";

    public ILocator Zeilen => seite.Locator("#benutzer-zeilen [role=row]");
    public ILocator Namen => seite.Locator("#benutzer-zeilen .benutzer-name");
    public ILocator Dialog => seite.GetByRole(AriaRole.Dialog, new() { Name = "Benutzer anlegen" });
    public ILocator Passwortfeld => seite.Locator("#benutzer-passwort");
    public ILocator AnlegenKnopf => seite.GetByRole(AriaRole.Button, new() { Name = "+ Benutzer anlegen", Exact = true });
    public ILocator Suchfeld => seite.Locator("#benutzer-inhalt").GetByLabel("Benutzer suchen", new() { Exact = true });
    public ILocator Liste => seite.Locator("#benutzer-liste");
    public ILocator Anmeldeseite => seite.Locator("#anmelden");
    public ILocator Laedt => seite.Locator("#benutzer-laedt");
    public ILocator Leer => seite.Locator("#benutzer-leer");
    public ILocator Ladefehler => seite.Locator("#benutzer-ladefehler");
    public ILocator OhneRecht => seite.Locator("#benutzer-ohne-recht");
    public ILocator Erfolg => seite.Locator("#benutzer-erfolg");
    public ILocator Dialogmeldung => seite.Locator("#benutzer-dialogmeldung");
    public ILocator Abbrechenknopf => seite.Locator("#benutzer-abbrechen");
    public ILocator Anlegeknopf => seite.Locator("#benutzer-anlegen");
    public ILocator VorschlagErzeugenKnopf => seite.Locator("#benutzer-vorschlag-erzeugen");
    public ILocator VorschlagKopierenKnopf => seite.Locator("#benutzer-vorschlag-kopieren");
    public ILocator Sendestatus => seite.Locator("#benutzer-sendestatus");
    public ILocator SeiteJenseitsDesEndes => seite.Locator("#benutzer-ausserhalb");
    public ILocator Seitenangabe => seite.Locator("#benutzer-seiten .hin");

    public async Task OeffneUeberKontoUndNavigationAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" }).ClickAsync(new() { Timeout = 4000 });
        var navigation = seite.GetByRole(AriaRole.Navigation, new() { Name = "Instanz" });
        var eintrag = navigation.GetByRole(AriaRole.Link, new() { Name = "Benutzer", Exact = true });
        await Expect(eintrag).ToHaveAttributeAsync("href", Listenroute);
        await eintrag.ClickAsync();
        await Expect(seite.Locator("#benutzer-liste")).ToBeVisibleAsync();
    }

    public async Task<string?> AuswahlwertFuerSchmaleFensterAsync()
    {
        return await seite.Locator("#signale-bereich option", new() { HasText = "Benutzer" }).GetAttributeAsync("value");
    }

    public Task OeffneAdresseAsync(string hash) => seite.EvaluateAsync("hash => location.hash = hash", hash);

    public string Adresse => seite.Url;

    public async Task BlaettereWeiterAsync()
    {
        await seite.Locator("#benutzer-seiten").GetByRole(AriaRole.Button, new() { Name = "Weiter", Exact = true }).ClickAsync();
    }

    public async Task SucheAsync(string text)
    {
        await Suchfeld.FillAsync(text);
    }

    public async Task OeffneAnlegenAsync()
    {
        await AnlegenKnopf.ClickAsync();
        await Expect(Dialog).ToBeVisibleAsync();
    }

    public async Task FuelleAusAsync(string anmeldename, string kuerzel, string name, string passwort)
    {
        await Dialog.GetByLabel("Anmeldename", new() { Exact = true }).FillAsync(anmeldename);
        await Dialog.GetByLabel("Kürzel", new() { Exact = true }).FillAsync(kuerzel);
        await Dialog.GetByLabel("Name", new() { Exact = true }).FillAsync(name);
        await Passwortfeld.FillAsync(passwort);
    }

    public Task KlickeAnlegenAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Anlegen", Exact = true }).ClickAsync();

    public ILocator Feldfehler(string feld) => seite.Locator($"#benutzer-{feld}-fehler");

    public ILocator Feld(string feld) => seite.Locator($"#benutzer-{feld}");

    // Wie ein Mensch, der trotz gesperrtem Knopf weiterdrückt (Tastatur, Touch, Skript): der Klick wird ohne Bedienbarkeitsprüfung ausgelöst.
    public Task DruckeTrotzSperreAsync(ILocator knopf) => knopf.ClickAsync(new LocatorClickOptions { Force = true, Timeout = 3000 });

    public Task ErzeugeVorschlagAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Vorschlag erzeugen", Exact = true }).ClickAsync();

    public Task KopiereVorschlagAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Kopieren", Exact = true }).ClickAsync();

    public ILocator Vorschlagsstatus => seite.Locator("#benutzer-vorschlag-status");

    public ILocator Passworthilfe => seite.Locator("#benutzer-passwort-hilfe");

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task<string> FokusIdAsync() => seite.EvaluateAsync<string>("() => document.activeElement ? document.activeElement.id : ''");

    public Task<bool> FokusLiegtImDialogAsync() =>
        seite.EvaluateAsync<bool>("() => { const offen = document.querySelector('dialog[open]'); return !!offen && offen.contains(document.activeElement); }");

    public Task<int> ElementeAusServertextAsync() =>
        seite.EvaluateAsync<int>("() => document.querySelectorAll('#benutzer-zeilen img, #benutzer-zeilen svg, #benutzer-zeilen script, #benutzer-inhalt img').length");

    public Task<bool> MarkeGesetztAsync() => seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public Task<bool> ScrolltWaagerechtAsync() =>
        seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");

    public Task<string> SpeicherUndVerlaufAsync() => seite.EvaluateAsync<string>("""
        () => JSON.stringify({ local: Object.entries(localStorage), session: Object.entries(sessionStorage), zustand: history.state,
          cookie: document.cookie, adresse: location.href, dom: document.documentElement.outerHTML })
        """);

    public Task<string> AttributwertDesPasswortfeldsAsync() => seite.EvaluateAsync<string>(
        "() => { const feld = document.getElementById('benutzer-passwort'); return feld.getAttribute('value') || '' }");

    public async Task<IReadOnlyList<string>> ErzeugeVorschlaegeAsync(int anzahl)
    {
        var vorschlaege = new List<string>();
        for (var nummer = 0; nummer < anzahl; nummer++)
        {
            await ErzeugeVorschlagAsync();
            vorschlaege.Add(await Passwortfeld.InputValueAsync());
        }

        return vorschlaege;
    }

    public async Task<int> ZaehleAnfragenAsync(string pfadteil, Func<Task> handlung)
    {
        var anzahl = 0;
        void Zaehle(object? _, IRequest anfrage)
        {
            if (anfrage.Url.Contains(pfadteil, StringComparison.Ordinal))
            {
                Interlocked.Increment(ref anzahl);
            }
        }

        seite.Request += Zaehle;
        try
        {
            await handlung();
            await seite.WaitForTimeoutAsync(300);
        }
        finally
        {
            seite.Request -= Zaehle;
        }

        return anzahl;
    }

    public async Task<List<string>> SammleGesendeteKoerperAsync(Func<Task> handlung)
    {
        var koerper = new List<string>();
        void Merke(object? _, IRequest anfrage)
        {
            if (anfrage.Method == "POST" && anfrage.Url.EndsWith("/api/benutzer", StringComparison.Ordinal))
            {
                lock (koerper)
                {
                    koerper.Add(anfrage.PostData ?? "");
                }
            }
        }

        seite.Request += Merke;
        try
        {
            await handlung();
        }
        finally
        {
            seite.Request -= Merke;
        }

        return koerper;
    }

    public Task VerzoegereListeAsync(int millisekunden) =>
        seite.RouteAsync(new Regex("/api/benutzer\\?"), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    public Task BeantworteListeAsync(int status, string inhalt) =>
        seite.RouteAsync(new Regex("/api/benutzer\\?"), route =>
            route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt }));

    public Task BeantworteAnlegenAsync(int status, string inhalt) =>
        seite.RouteAsync(new Regex("/api/benutzer$"), route =>
            route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt }));

    public Task VerzoegereAnlegenAsync(int millisekunden) =>
        seite.RouteAsync(new Regex("/api/benutzer$"), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    public Task BrichAnlegenAbAsync() =>
        seite.RouteAsync(new Regex("/api/benutzer$"), route => route.AbortAsync("connectionreset"));

    public ILocator Loeschdialog => seite.Locator("#benutzer-loeschen-dialog");
    public ILocator Loeschtitel => seite.Locator("#benutzer-loeschen-titel");
    public ILocator Loeschfolgen => seite.Locator("#benutzer-loeschen-folgen li");
    public ILocator Loeschmeldung => seite.Locator("#benutzer-loeschen-meldung");
    public ILocator LoeschenBestaetigen => seite.Locator("#benutzer-loeschen-senden");
    public ILocator LoeschenAbbrechen => seite.Locator("#benutzer-loeschen-abbrechen");
    public ILocator LoeschenSendestatus => seite.Locator("#benutzer-loeschen-sendestatus");

    public ILocator Zeile(string kuerzel) => seite.Locator($"#benutzer-zeilen [role=row][data-kuerzel='{kuerzel}']");

    public ILocator LoeschenKnopf(string kuerzel) => Zeile(kuerzel).Locator("button[data-aktion=loeschen]");

    public Task SetzeBreiteAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    // Ganz lesbar: das Element ragt nicht über den Sichtbereich hinaus und schneidet nichts ab (WCAG 1.4.10).
    public Task<bool> IstOhneWaagerechtenUeberlaufAsync(ILocator element) => element.EvaluateAsync<bool>("""
        e => { const r = e.getBoundingClientRect(); return r.left >= 0 && r.right <= document.documentElement.clientWidth + 0.5 && e.scrollWidth <= e.clientWidth + 1; }
        """);

    // Fokus sichtbar: das fokussierte Element liegt im offenen Dialog, ist nicht der Seitenkörper und zeigt :focus-visible.
    public Task<string> SichtbarerFokusImDialogAsync() => seite.EvaluateAsync<string>("""
        () => { const f = document.activeElement; const d = document.querySelector('dialog[open]');
                if (!f || f === document.body || !d || !d.contains(f) || !f.matches(':focus-visible')) { return f ? f.tagName : ''; }
                return f.id; }
        """);

    public Task<bool> ZeileHatSichtbarenFokusAsync(string kuerzel) => Zeile(kuerzel).EvaluateAsync<bool>("e => document.activeElement === e && e.matches(':focus-visible')");

    public Task<string> KuerzelDerFokussiertenZeileAsync() =>
        seite.EvaluateAsync<string>("() => document.activeElement.dataset.kuerzel || ''");

    public Task<string> AktionDesFokussiertenKnopfsAsync() =>
        seite.EvaluateAsync<string>("() => document.activeElement.dataset.aktion || ''");

    public Task<int> ElementeAusServertextImLoeschdialogAsync() =>
        seite.EvaluateAsync<int>("() => document.querySelectorAll('#benutzer-loeschen-dialog img, #benutzer-loeschen-dialog script').length");

    public Task VerzoegereLoeschenAsync(int millisekunden) =>
        seite.RouteAsync(new Regex("/api/benutzer/[^/?]+$"), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    public Task BeantworteLoeschenAsync(int status, string inhalt) =>
        seite.RouteAsync(new Regex("/api/benutzer/[^/?]+$"), route =>
            route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = inhalt }));

    // Zwei Absendungen in derselben Aufgabe, wie ein doppeltes Enter vor dem ersten Zeichnen: die Sperre des Knopfs greift hier nicht.
    public Task SendeDieBestaetigungZweimalSofortAsync() =>
        seite.EvaluateAsync("() => { const formular = document.querySelector('#benutzer-loeschen-dialog form'); formular.requestSubmit(); formular.requestSubmit(); }");

    public Task<IResponse> ErwarteLoeschantwortAsync() =>
        seite.WaitForResponseAsync(new Regex("/api/benutzer/[^/?]+$"), new() { Timeout = 10000 });

    // Nach der Antwort laufen Auswertung und Zeichnen als Folgeaufgaben; zwei Runden der Ereignisschleife später sind sie fertig.
    public async Task WarteBisDieAntwortVerarbeitetIstAsync(Task<IResponse> antwort)
    {
        await antwort;
        await seite.EvaluateAsync("() => new Promise(fertig => setTimeout(() => setTimeout(fertig, 0), 0))");
    }

    public Task BrichLoeschenAbAsync() =>
        seite.RouteAsync(new Regex("/api/benutzer/[^/?]+$"), route => route.AbortAsync("connectionreset"));

    public Task HebeAbfangenAufAsync() => seite.UnrouteAllAsync();

    public Task SetzeZufallAsync(string skript) => seite.EvaluateAsync(skript);

    public Task ErlaubeZwischenablageAsync() => seite.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);

    public Task SchreibeInZwischenablageAsync(string text) => seite.EvaluateAsync("text => navigator.clipboard.writeText(text)", text);

    public Task<string> ZwischenablageAsync() => seite.EvaluateAsync<string>("() => navigator.clipboard.readText()");
}

using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Benutzermaske(IPage seite)
{
    public const string Listenroute = "#/benutzer";

    public ILocator Zeilen => seite.Locator("#personen-zeilen [role=row]");
    public ILocator Namen => seite.Locator("#personen-zeilen .personen-name");
    public ILocator Dialog => seite.GetByRole(AriaRole.Dialog, new() { Name = "Benutzer anlegen" });
    public ILocator Passwortfeld => seite.Locator("#personen-passwort");
    public ILocator AnlegenKnopf => seite.GetByRole(AriaRole.Button, new() { Name = "+ Benutzer", Exact = true });
    public ILocator Suchfeld => seite.Locator("#personen-suchfeld");
    public ILocator Liste => seite.Locator("#personen-liste");
    public ILocator Anmeldeseite => seite.Locator("#anmelden");
    public ILocator Laedt => seite.Locator("#personen-laedt");
    public ILocator Leer => seite.Locator("#personen-leer");
    public ILocator Ladefehler => seite.Locator("#personen-ladefehler");
    public Task ZeigtBoardfolgenImStatusAsync(string[] titel, string[] adressen) =>
        Personenmaske.ZeigtBoardfolgenAsync(Erfolg.Locator(".personen-folge"), titel, adressen);

    public ILocator Erfolg => seite.Locator("#personen-status");
    public ILocator Dialogmeldung => seite.Locator("#personen-dialogmeldung");
    public ILocator Abbrechenknopf => seite.Locator("#personen-abbrechen");
    public ILocator Anlegeknopf => seite.Locator("#personen-anlegen");
    public ILocator VorschlagErzeugenKnopf => seite.Locator("#personen-vorschlag-erzeugen");
    public ILocator VorschlagKopierenKnopf => seite.Locator("#personen-vorschlag-kopieren");
    public ILocator Sendestatus => seite.Locator("#personen-sendestatus");
    public ILocator SeiteJenseitsDesEndes => seite.Locator("#personen-ausserhalb");
    public ILocator Seitenangabe => seite.Locator("#personen-seiten .hin");
    public ILocator ArtMitAnmeldung => Dialog.GetByRole(AriaRole.Radio, new() { Name = "Mensch mit Anmeldung", Exact = true });

    public async Task OeffneUeberKontoUndNavigationAsync()
    {
        await OeffneEinstellungenAsync();
        var auswahlDomElement = seite.Locator("#signale-bereich");
        await WaehleBenutzerInDenEinstellungenAsync(await auswahlDomElement.IsVisibleAsync());
        await Expect(Liste).ToBeVisibleAsync();
    }

    public async Task<string?> AuswahlwertFuerSchmaleFensterAsync()
    {
        return await seite.Locator("#signale-bereich option", new() { HasText = "Benutzer" }).GetAttributeAsync("value");
    }

    public Task OeffneAdresseAsync(string hash) => seite.EvaluateAsync("hash => location.hash = hash", hash);

    public string Adresse => seite.Url;

    public ILocator EinstellungenImKontomenue => seite.Locator("#signale-kontoeintrag");
    public ILocator RueckwegInDieEinstellungen => seite.Locator("#rueckweg-instanz");
    public ILocator Instanzeinstellungen => seite.Locator("#instanz-signale");

    public async Task OeffneEinstellungenAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await EinstellungenImKontomenue.ClickAsync();
        await Expect(Instanzeinstellungen).ToBeVisibleAsync();
    }

    public async Task WaehleBenutzerInDenEinstellungenAsync(bool schmal)
    {
        if (schmal)
        {
            await seite.Locator("#signale-bereich").SelectOptionAsync(new SelectOptionValue { Label = "Benutzer" });
            return;
        }

        await seite.Locator("#instanz-benutzer-link").ClickAsync();
    }

    public async Task KehreInDieEinstellungenZurueckAsync()
    {
        await RueckwegInDieEinstellungen.ClickAsync();
        await Expect(Instanzeinstellungen).ToBeVisibleAsync();
    }

    public async Task<(int Laenge, string Zustand)> VerlaufAsync()
    {
        var laenge = await seite.EvaluateAsync<int>("() => history.length");
        var zustand = await seite.EvaluateAsync<string>("() => JSON.stringify(history.state)");
        return (laenge, zustand);
    }

    public async Task BlaettereWeiterAsync()
    {
        await seite.Locator("#personen-seiten").GetByRole(AriaRole.Button, new() { Name = "Weiter", Exact = true }).ClickAsync();
    }

    public async Task SucheAsync(string text)
    {
        await Suchfeld.FillAsync(text);
    }

    public async Task OeffneAnlegenAsync()
    {
        await AnlegenKnopf.ClickAsync();
        await Expect(Dialog).ToBeVisibleAsync();
        await ArtMitAnmeldung.CheckAsync();
    }

    public async Task FuelleAusAsync(string anmeldename, string kuerzel, string name, string passwort)
    {
        await Dialog.GetByLabel("Anmeldename", new() { Exact = true }).FillAsync(anmeldename);
        await Dialog.GetByLabel("Kürzel", new() { Exact = true }).FillAsync(kuerzel);
        await Dialog.GetByLabel("Name", new() { Exact = true }).FillAsync(name);
        await Passwortfeld.FillAsync(passwort);
    }

    public Task KlickeAnlegenAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Anlegen", Exact = true }).ClickAsync();

    public ILocator Feldfehler(string feld) => seite.Locator($"#personen-{feld}-fehler");

    public ILocator Feld(string feld) => seite.Locator($"#personen-{feld}");

    // Wie ein Mensch, der trotz gesperrtem Knopf weiterdrückt (Tastatur, Touch, Skript): der Klick wird ohne Bedienbarkeitsprüfung ausgelöst.
    public Task DruckeTrotzSperreAsync(ILocator knopf) => knopf.ClickAsync(new LocatorClickOptions { Force = true, Timeout = 3000 });

    public Task ErzeugeVorschlagAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Vorschlag erzeugen", Exact = true }).ClickAsync();

    public Task KopiereVorschlagAsync() => Dialog.GetByRole(AriaRole.Button, new() { Name = "Kopieren", Exact = true }).ClickAsync();

    public ILocator Vorschlagsstatus => seite.Locator("#personen-vorschlag-status");

    public ILocator Passworthilfe => seite.Locator("#personen-passwort-hilfe");

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task<string> FokusIdAsync() => seite.EvaluateAsync<string>("() => document.activeElement ? document.activeElement.id : ''");

    public Task<bool> FokusLiegtImDialogAsync() =>
        seite.EvaluateAsync<bool>("() => { const offen = document.querySelector('dialog[open]'); return !!offen && offen.contains(document.activeElement); }");

    public Task<int> ElementeAusServertextAsync() =>
        seite.EvaluateAsync<int>("() => document.querySelectorAll('#personen img, #personen svg, #personen script').length");

    public Task<bool> MarkeGesetztAsync() => seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public Task<bool> ScrolltWaagerechtAsync() =>
        seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");

    public Task<string> SpeicherUndVerlaufAsync() => seite.EvaluateAsync<string>("""
        () => JSON.stringify({ local: Object.entries(localStorage), session: Object.entries(sessionStorage), zustand: history.state,
          cookie: document.cookie, adresse: location.href, dom: document.documentElement.outerHTML })
        """);

    public Task<string> AttributwertDesPasswortfeldsAsync() => seite.EvaluateAsync<string>(
        "() => { const feld = document.getElementById('personen-passwort'); return feld.getAttribute('value') || '' }");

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
        seite.RouteAsync(new Regex("/api/personen\\?"), async route =>
        {
            await Task.Delay(millisekunden);
            await route.ContinueAsync();
        });

    public Task BeantworteListeAsync(int status, string inhalt) =>
        seite.RouteAsync(new Regex("/api/personen\\?"), route =>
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

    public ILocator Zeile(string kuerzel) =>
        Zeilen.Filter(new() { Has = seite.Locator(".personen-kuerzel bdi").Filter(new() { HasTextRegex = new Regex($"^{Regex.Escape(kuerzel)}$") }) });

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

    public Task<bool> ZeileHatSichtbarenFokusAsync(string kuerzel) =>
        Zeile(kuerzel).EvaluateAsync<bool>("zeile => zeile.contains(document.activeElement) && document.activeElement.matches(':focus-visible')");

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

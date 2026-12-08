using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

// Der Abschnitt „Nummernkreise“ in den Einstellungen der Instanz (R00100 K5–K6, Artboard D0004 #nummernkreise): Rollen, Beschriftungen und Selektoren stehen nur hier.
internal sealed class Nummernkreisansicht(IPage seite)
{
    public const string Leer = "Noch kein Nummernkreis.";
    public const string Laedt = "Nummernkreise werden geladen …";
    public const string Ladefehler = "Die Nummernkreise konnten nicht geladen werden.";
    public const string PraefixHilfe = "2 bis 8 Zeichen: A–Z und 0–9. Das erste Zeichen muss ein Buchstabe sein.";
    public const string Bindung = "Das Präfix lässt sich später nicht ändern und wird nie wieder vergeben.";
    public const string Formfehler = "Beginne mit A–Z und verwende insgesamt 2 bis 8 Zeichen: nur A–Z und 0–9.";
    public const string Vergeben = "Dieses Präfix ist bereits vergeben.";
    public const string AnlegenUnbestaetigt = "Das Anlegen konnte nicht bestätigt werden. Der Nummernkreis kann trotzdem angelegt worden sein.";
    public const string ZuordnenUnbestaetigt = "Das Zuordnen konnte nicht bestätigt werden. Die Liste zeigt den aktuellen Stand.";
    private const string Kreisweg = "**/api/nummernkreise";

    public ILocator Abschnitt => seite.Locator("#nummernkreise-inhalt");
    public ILocator Liste => seite.Locator("#nummernkreise-liste");
    public ILocator LeerAbsatz => seite.Locator("#nummernkreise-leer");
    public ILocator LaedtAbsatz => seite.Locator("#nummernkreise-laedt");
    public ILocator LadefehlerBereich => seite.Locator("#nummernkreise-ladefehler");
    public ILocator Meldung => seite.Locator("#nummernkreise-meldung");
    public ILocator Ansage => seite.Locator("#nummernkreise-ansage");
    public ILocator AnlegenKnopf => seite.GetByRole(AriaRole.Button, new() { Name = "Nummernkreis anlegen", Exact = true });
    public ILocator ErneutVersuchen => seite.GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen", Exact = true });
    public ILocator AnlegenDialog => seite.Locator("#nummernkreis-anlegen-dialog");
    public ILocator PraefixFeld => seite.Locator("#nummernkreis-praefix");
    public ILocator PraefixFehler => seite.Locator("#nummernkreis-praefix-fehler");
    public ILocator PraefixHinweis => seite.Locator("#nummernkreis-praefix-hilfe");
    public ILocator PraefixBindung => seite.Locator("#nummernkreis-praefix-bindung");
    public ILocator AnlegenSenden => seite.Locator("#nummernkreis-anlegen-senden");
    public ILocator AnlegenStatus => seite.Locator("#nummernkreis-anlegen-status");
    public ILocator AnlegenMeldung => seite.Locator("#nummernkreis-anlegen-meldung");
    public ILocator BoardDialog => seite.Locator("#nummernkreis-board-dialog");
    public ILocator Suchfeld => seite.Locator("#nummernkreis-board-suchfeld");
    public ILocator Treffer => seite.Locator("#nummernkreis-board-treffer [role=option]");
    public ILocator Suchstatus => seite.Locator("#nummernkreis-board-suchstatus");
    public ILocator Folge => seite.Locator("#nummernkreis-board-folge");
    public ILocator BoardSenden => seite.Locator("#nummernkreis-board-senden");
    public ILocator BoardStatus => seite.Locator("#nummernkreis-board-status");

    public ILocator WeitereBoards(string praefix) => seite.GetByRole(AriaRole.Button, new() { Name = $"Weitere Boards von {praefix} laden", Exact = true });

    public ILocator WeitereStatus(string praefix) => Kreis(praefix).Locator(".nk-weitere-status");

    public ILocator WeitereFehler(string praefix) => Kreis(praefix).Locator(".nk-weitere-fehler");

    public ILocator ErneutLaden(string praefix) => Kreis(praefix).GetByRole(AriaRole.Button, new() { Name = "Erneut laden", Exact = true });

    public ILocator ZurueckKnoepfe(string praefix) => Kreis(praefix).Locator(".nk-zurueck");

    public ILocator Karten => seite.Locator("#board-bereich .ka .nr");

    public ILocator Kreis(string praefix) => seite.Locator($"li.nk-kreis[data-kreis='{praefix}']");

    public ILocator ZuordnenKnopf(string praefix) => seite.GetByRole(AriaRole.Button, new() { Name = $"Boards zu {praefix} zuordnen", Exact = true });

    public ILocator ZurueckKnopf(string titel) => seite.GetByRole(AriaRole.Button, new() { Name = $"{titel} auf eigenen Kreis zurückstellen", Exact = true });

    public async Task OeffneUeberKontoAsync()
    {
        await seite.Locator("#kontoknopf").ClickAsync();
        await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Einstellungen der Instanz" }).ClickAsync();
        await Expect(seite.GetByRole(AriaRole.Heading, new() { Name = "Signale", Exact = true })).ToBeVisibleAsync();
        var auswahl = seite.Locator("#signale-bereich");
        if (await auswahl.IsVisibleAsync())
        {
            await auswahl.SelectOptionAsync("#/instanz/nummernkreise", new() { Timeout = 4000 });
        }
        else
        {
            await seite.GetByRole(AriaRole.Link, new() { Name = "Nummernkreise", Exact = true }).ClickAsync(new() { Timeout = 4000 });
        }

        await Expect(Abschnitt).ToBeVisibleAsync();
    }

    // Kein waagerechtes Scrollen und der Abschnitt liegt ganz im Sichtbereich (320 px bis Desktop).
    public async Task<bool> PasstInDieBreiteAsync() => await seite.EvaluateAsync<bool>("""
        () => {
          const wurzel = document.documentElement;
          const abschnitt = document.querySelector("#nummernkreise-inhalt").getBoundingClientRect();
          return wurzel.scrollWidth <= wurzel.clientWidth && abschnitt.left >= 0 && abschnitt.right <= window.innerWidth;
        }
        """);

    public async Task<bool> FokusStehtSichtbarImAbschnittAsync() => await seite.EvaluateAsync<bool>("""
        () => {
          const aktiv = document.activeElement;
          const abschnitt = document.querySelector("#nummernkreise-inhalt");
          const dialoge = [...document.querySelectorAll("dialog[open]")];
          const imAbschnitt = aktiv !== null && abschnitt.contains(aktiv);
          const imDialog = dialoge.some(dialog => dialog.contains(aktiv));
          const kasten = aktiv === null ? null : aktiv.getBoundingClientRect();
          return (imAbschnitt || imDialog) && kasten !== null && kasten.width > 0 && kasten.height > 0;
        }
        """);

    // Zählt jede Schreibanfrage der Nummernkreise: Doppelklick und Enter während des Sendens senden nichts.
    public Func<(int Posts, int Puts)> ZaehleSchreibanfragen()
    {
        var posts = 0;
        var puts = 0;
        seite.Request += (_, anfrage) =>
        {
            var istKreisweg = anfrage.Url.EndsWith("/api/nummernkreise", StringComparison.Ordinal);
            var istZuordnung = anfrage.Url.EndsWith("/nummernkreis", StringComparison.Ordinal);
            if (istKreisweg && anfrage.Method == "POST")
            {
                Interlocked.Increment(ref posts);
            }

            if (istZuordnung && anfrage.Method == "PUT")
            {
                Interlocked.Increment(ref puts);
            }
        };
        return () => (Volatile.Read(ref posts), Volatile.Read(ref puts));
    }

    public Task VerzoegereSchreibanfragenAsync(int millisekunden)
    {
        return seite.RouteAsync(new Regex("/api/(nummernkreise$|boards/[^/]+/nummernkreis$)"), async route =>
        {
            if (route.Request.Method is "POST" or "PUT")
            {
                await Task.Delay(millisekunden);
            }

            await route.ContinueAsync();
        });
    }

    public Task BrichSchreibanfragenAbAsync() =>
        seite.RouteAsync(new Regex("/api/(nummernkreise$|boards/[^/]+/nummernkreis$)"), async route =>
        {
            if (route.Request.Method is "POST" or "PUT")
            {
                await route.AbortAsync();
                return;
            }

            await route.ContinueAsync();
        });

    // Die erste Leseanfrage der Liste scheitert, jede weitere gelingt.
    public Task ScheitereErstesLesenAsync()
    {
        var gescheitert = false;
        return seite.RouteAsync(Kreisweg, async route =>
        {
            if (route.Request.Method == "GET" && !gescheitert)
            {
                gescheitert = true;
                await route.AbortAsync();
                return;
            }

            await route.ContinueAsync();
        });
    }

    // Zählt die Leseanfragen der zweiten Boardseite und verzögert sie; `scheitern` lässt die ersten n scheitern.
    public async Task<Func<int>> BeobachteBoardseiteZweiAsync(int verzoegerungMillisekunden, int scheitern)
    {
        var anzahl = 0;
        var gescheitert = 0;
        await seite.RouteAsync(new Regex(@"/api/nummernkreise\?seite=2$"), async route =>
        {
            Interlocked.Increment(ref anzahl);
            await Task.Delay(verzoegerungMillisekunden);
            if (Interlocked.Increment(ref gescheitert) <= scheitern)
            {
                await route.AbortAsync();
                return;
            }

            await route.ContinueAsync();
        });
        return () => Volatile.Read(ref anzahl);
    }

    public Task DrueckeTasteAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task TippeAsync(string text) => seite.Keyboard.TypeAsync(text);

    public Task<T> AuswertenAsync<T>(string ausdruck) => seite.EvaluateAsync<T>(ausdruck);

    public Task EntferneAlleUmleitungenAsync() => seite.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.IgnoreErrors });
}

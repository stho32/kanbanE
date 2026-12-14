using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

/// <summary>
/// Rechte-Seite und Rechte-Einträge der Boardsicht im Browser. Als einziger Ort kennt dieser Treiber Selektoren und Pfade der Seite.
/// </summary>
internal sealed class Rechtemaske(IPage seite)
{
    private static readonly Regex Rechteweg = new("/api/boards/[^/?]+/rechte(/[^/?]+)?$");
    private int _schreibanfragen;
    private bool _zaehltSchon;

    public ILocator Seite => seite.Locator("#rechte");
    public ILocator Titel => seite.Locator("#rechte-titel");
    public ILocator Laedt => seite.Locator("#rechte-laedt");
    public ILocator Ladefehler => seite.Locator("#rechte-ladefehler");
    public ILocator Sperre => seite.Locator("#rechte-sperre");
    public ILocator Sperretext => seite.Locator("#rechte-sperre-text");
    public ILocator Bereich => seite.Locator("#rechte-bereich");
    public ILocator Liste => seite.Locator("#rechte-liste");

    public Task OeffneRechteVonEntwicklungAsync() => OeffneAdresseAsync("#/board/entwicklung/rechte");
    public ILocator Zeilen => seite.Locator("#rechte-liste .rechte-zeile:not(.rechte-spalten)");
    public ILocator Namen => seite.Locator("#rechte-liste .rechte-name bdi");
    public ILocator Suchfeld => seite.Locator("#rechte-suche");
    public ILocator Treffer => seite.Locator("#rechte-treffer [role=option]");
    public ILocator Suchstatus => seite.Locator("#rechte-suchstatus");
    public ILocator Auswahl => seite.Locator("#rechte-auswahl");
    public ILocator Stufe => seite.Locator("#rechte-stufe");
    public ILocator RechtGeben => seite.Locator("#rechte-geben");
    public ILocator Vergabefehler => seite.Locator("#rechte-vergabefehler");
    public ILocator Aktualisiert => seite.Locator("#rechte-aktualisiert");
    public ILocator Dialog => seite.Locator("#rechte-selbst-dialog");
    public ILocator DialogAbbrechen => seite.Locator("#rechte-selbst-abbrechen");
    public ILocator DialogEntziehen => seite.Locator("#rechte-selbst-entziehen");
    public ILocator Kopfeintrag => seite.Locator("#rechte-link:visible, #aktionsmenue [href$='/rechte']");

    public async Task ZeigeKopfzieleAsync()
    {
        var menue = seite.Locator("#mobilmenue");
        if (!await menue.IsVisibleAsync()) return;
        await Assertions.Expect(seite.Locator("#info-knopf:not([hidden])")).ToHaveCountAsync(1);
        await menue.ClickAsync();
    }
    public ILocator Hinweistitel => seite.Locator("#hinweis-titel");
    public ILocator Hinweistext => seite.Locator("#hinweis-text");
    public ILocator ZurBoardauswahl => seite.Locator("#hinweis-boardauswahl-knopf");
    public ILocator Bahnen => seite.Locator("#bahnen .bahn");
    public ILocator Boardtitel => seite.Locator("#boardsicht-titel");
    public ILocator LadefehlerErneut => seite.Locator("#rechte-erneut");
    public ILocator VergabeErneut => seite.Locator("#rechte-vergabe-erneut");
    public ILocator SperreZurBoardauswahl => seite.Locator("#rechte-sperre-auswahl");
    public ILocator Sperretitel => seite.Locator("#rechte-sperre-titel");
    public ILocator Boardauswahl => seite.Locator("#board-popover");
    public ILocator Boardsuche => seite.Locator("#board-suche");
    public ILocator Kontoknopf => seite.Locator("#kontoknopf");
    public ILocator Kontoname => seite.Locator("#kontoname");
    public ILocator Sitzungsmeldung => seite.Locator("#anmeldemeldung-titel");

    public int Schreibanfragen => Volatile.Read(ref _schreibanfragen);

    public string Adresse => seite.Url;

    public ILocator Zeile(string kuerzel) => seite.Locator($"#rechte-liste .rechte-zeile[data-kuerzel='{kuerzel}']");

    public ILocator Stufenoption(string kuerzel, string stufe) => Zeile(kuerzel).Locator($"input[value='{stufe}']");

    public ILocator Entziehen(string kuerzel) => Zeile(kuerzel).Locator(".rechte-entziehen");

    public ILocator Zeilenfehler(string kuerzel) => Zeile(kuerzel).Locator(".rechte-zeilenfehler");

    public Task StellBreiteEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 900);

    public Task OeffneAdresseAsync(string hash) => seite.EvaluateAsync("hash => location.hash = hash", hash);

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    // Zählt jeden PUT und DELETE an die Rechte-Wege, bevor er das Netz erreicht.
    public async Task ZaehleSchreibanfragenAsync()
    {
        if (_zaehltSchon)
        {
            return;
        }

        _zaehltSchon = true;
        await seite.RouteAsync(Rechteweg, async route =>
        {
            var schreibt = route.Request.Method is "PUT" or "DELETE";
            if (schreibt)
            {
                Interlocked.Increment(ref _schreibanfragen);
            }

            await route.FallbackAsync();
        });
    }

    // Antwortet für die genannte Methode an den Rechte-Wegen selbst: nach der Verzögerung mit Status und Körper oder mit Netzabbruch.
    public Task FaelscheAsync(string methode, int status, string koerper, int verzoegerungInMillisekunden = 0, bool netzabbruch = false) =>
        seite.RouteAsync(Rechteweg, async route =>
        {
            if (route.Request.Method != methode)
            {
                await route.FallbackAsync();
                return;
            }

            await Task.Delay(verzoegerungInMillisekunden);
            if (netzabbruch)
            {
                await route.AbortAsync("failed");
                return;
            }

            await route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = koerper });
        });

    // Verzögert die echte Antwort, ohne sie zu verändern.
    public Task VerzoegereAsync(string pfadmuster, int millisekunden) =>
        seite.RouteAsync(new Regex(pfadmuster), async route =>
        {
            await Task.Delay(millisekunden);
            await route.FallbackAsync();
        });

    // Wie FaelscheAsync, aber nur solange der Schalter an ist; danach geht die Anfrage an den echten Server.
    public Task FaelscheSolangeAsync(string methode, Func<bool> istAn, int status, string koerper) =>
        seite.RouteAsync(Rechteweg, async route =>
        {
            if (route.Request.Method != methode || !istAn())
            {
                await route.FallbackAsync();
                return;
            }

            await route.FulfillAsync(new RouteFulfillOptions { Status = status, ContentType = "application/json", Body = koerper });
        });

    // Gibt die erste Antwort der Liste weiter und liefert danach nur noch sie: die Seite bleibt auf dem Stand von vorhin,
    // während der Server schon weiter ist (die Lücke, in der ein zweiter Administrator gleichzeitig handelt).
    public async Task FriereDieListeEinAsync(Func<bool> istAn)
    {
        string? erste = null;
        seite.Response += async (_, antwort) =>
        {
            var istDieErsteListe = erste is null && antwort.Request.Method == "GET" && Rechteweg.IsMatch(antwort.Url) && antwort.Status == 200;
            if (istDieErsteListe)
            {
                erste = await antwort.TextAsync();
            }
        };
        await seite.RouteAsync(Rechteweg, async route =>
        {
            var liefereStandVonVorhin = route.Request.Method == "GET" && erste is not null && istAn();
            if (!liefereStandVonVorhin)
            {
                await route.FallbackAsync();
                return;
            }

            await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "application/json", Body = erste });
        });
    }

    // Der erste Strom endet sofort wie bei einem Verbindungsabbruch; der Wiederaufbau geht an den echten Server.
    public Task BeendeDenErstenStromAsync()
    {
        var beendet = false;
        return seite.RouteAsync(new Regex("/api/ereignisse\\?"), async route =>
        {
            if (beendet)
            {
                await route.FallbackAsync();
                return;
            }

            beendet = true;
            await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "text/event-stream", Body = "retry: 300\n\n" });
        });
    }

    // Merkt jeden geöffneten EventSource der Seite, damit der Test die offenen Ströme der Seite selbst zählen kann.
    public Task MerkeDieStroemeAsync() => seite.EvaluateAsync("""
        () => {
          const Original = window.EventSource;
          window.__stroeme = [];
          window.EventSource = class extends Original {
            constructor(...argumente) {
              super(...argumente);
              window.__stroeme.push(this);
            }
          };
        }
        """);

    // Wartet, bis die Seite die Liste nach der Aktion gelesen hat (die Antwort kann gefälscht sein).
    public async Task WarteAufListenlesungNachAsync(Func<Task> aktion)
    {
        await seite.RunAndWaitForResponseAsync(aktion, antwort => antwort.Request.Method == "GET" && Rechteweg.IsMatch(antwort.Url));
    }

    public Task<int> OffeneStroemeAsync() =>
        seite.EvaluateAsync<int>("() => window.__stroeme.filter(strom => strom.readyState !== 2).length");

    public Task<int> GeoeffneteStroemeAsync() => seite.EvaluateAsync<int>("() => window.__stroeme.length");

    public Task BeendeDieSitzungAsync() => seite.EvaluateAsync("() => fetch('/api/sitzung', { method: 'DELETE' })");

    public Task<bool> FokusAufBodyAsync() => seite.EvaluateAsync<bool>("() => document.activeElement === document.body || document.activeElement === null");

    public Task HebeFaelschungenAufAsync() => seite.UnrouteAllAsync(new PageUnrouteAllOptions { Behavior = UnrouteBehavior.IgnoreErrors });

    public Task<string> FokusAsync() => seite.EvaluateAsync<string>("""
        () => {
          const fokus = document.activeElement;
          const zeile = fokus && fokus.closest('.rechte-zeile');
          return (zeile ? zeile.dataset.kuerzel : '') + '|' + (fokus ? (fokus.value || fokus.id) : '');
        }
        """);

    // Liefert den Fokus, sobald er dem erwarteten entspricht, sonst nach fünf Sekunden den zuletzt gesehenen.
    public async Task<string> WarteAufFokusAsync(string erwartet)
    {
        var ende = DateTime.UtcNow.AddSeconds(5);
        var gesehen = await FokusAsync();
        while (gesehen != erwartet && DateTime.UtcNow < ende)
        {
            await Task.Delay(50);
            gesehen = await FokusAsync();
        }

        return gesehen;
    }

    // Jede gezeichnete Lesung der Liste trägt ihre Nummer; so sieht der Test, dass nach einer Aktion nachgelesen wurde.
    public Task<string?> LesungAsync() => seite.Locator("#rechte-liste").GetAttributeAsync("data-lesung");

    public Task<bool> ScrolltWaagerechtAsync() =>
        seite.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");

    public Task<bool> MarkeGesetztAsync() => seite.EvaluateAsync<bool>("() => window.__x !== undefined");

    public Task<int> ElementeAusServertextAsync() => seite.EvaluateAsync<int>(
        "() => document.querySelectorAll('#rechte img, #rechte script, #rechte-treffer img, #bahnen img').length");

    // Kopfzeile und Rechte-Seite samt zugänglichen Namen; die verborgene Anmeldemaske behält ihr getipptes Feld und zählt nicht mit.
    public Task<int> VorkommenInKopfUndSeiteAsync(string text) => seite.EvaluateAsync<int>("""
        text => ['header.kz', '#rechte'].reduce((summe, auswahl) => summe + document.querySelector(auswahl).outerHTML.split(text).length - 1, 0)
        """, text);

    public Task<int> VorkommenImDokumentAsync(string text) => seite.EvaluateAsync<int>("""
        text => {
          const alle = [document.documentElement.outerHTML, ...Array.from(document.querySelectorAll('input,textarea')).map(feld => feld.value),
            JSON.stringify(Object.entries(localStorage)), JSON.stringify(Object.entries(sessionStorage))];
          return alle.reduce((summe, quelle) => summe + quelle.split(text).length - 1, 0);
        }
        """, text);
}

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
    public ILocator Kopfeintrag => seite.Locator("#rechte-link");
    public ILocator Hinweistitel => seite.Locator("#hinweis-titel");
    public ILocator Hinweistext => seite.Locator("#hinweis-text");
    public ILocator ZurBoardauswahl => seite.Locator("#hinweis-boardauswahl-knopf");
    public ILocator Bahnen => seite.Locator("#bahnen .bahn");
    public ILocator Boardtitel => seite.Locator("#boardsicht-titel");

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

    public Task<int> VorkommenImDokumentAsync(string text) => seite.EvaluateAsync<int>("""
        text => {
          const alle = [document.documentElement.outerHTML, ...Array.from(document.querySelectorAll('input,textarea')).map(feld => feld.value),
            JSON.stringify(Object.entries(localStorage)), JSON.stringify(Object.entries(sessionStorage))];
          return alle.reduce((summe, quelle) => summe + quelle.split(text).length - 1, 0);
        }
        """, text);
}

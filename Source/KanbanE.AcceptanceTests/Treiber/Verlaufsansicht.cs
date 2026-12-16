using System.Collections.Concurrent;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Browser-Treiber der Ansicht „Verlauf“ im Aufgabenfenster (I0113, R00170, Artboard D0011 #ansichten-verlauf): kennt als einziger die Selektoren der Ansicht,
// die Lesungen des Weges `GET /api/aufgaben/<id>/verlauf` (gezählt, auf Wunsch angehalten oder mit Fehler beantwortet) und die Messungen von Breite, Höhe und Kontrast.
internal sealed class Verlaufsansicht
{
    private const string Weg = "**/api/aufgaben/*/verlauf*";
    private readonly IPage _seite;
    private readonly ConcurrentQueue<string> _lesungen = new();
    private TaskCompletionSource? _gehalten;

    public Verlaufsansicht(IPage seite)
    {
        _seite = seite;
        _seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "GET" && anfrage.Url.Contains("/verlauf", StringComparison.Ordinal))
            {
                _lesungen.Enqueue(anfrage.Url);
            }
        };
    }

    private ILocator Bereich => _seite.Locator("#aufgabe-fenster [role=tabpanel]:visible").Filter(new() { Has = _seite.Locator("[data-verlauf=liste]") });
    private ILocator Liste => _seite.Locator("#aufgabe-fenster [data-verlauf=liste]");
    private ILocator Eintraege => Liste.Locator("li.verlauf-eintrag");
    private ILocator Ansage => _seite.Locator("#aufgabe-fenster [data-verlauf=ansage]");
    private ILocator Knopf(string name) => _seite.Locator("#aufgabe-fenster .verlauf-knopf").Filter(new() { HasTextString = name });

    public IReadOnlyList<string> Lesungen => [.. _lesungen];

    public int AnzahlLesungenMitCursor => _lesungen.Count(url => url.Contains("nach=", StringComparison.Ordinal));

    public async Task ZeigtEintraegeAsync(int anzahl) => await Assertions.Expect(Eintraege).ToHaveCountAsync(anzahl, new() { Timeout = 15000 });

    public async Task<IReadOnlyList<string>> TexteAsync() =>
        (await Eintraege.AllInnerTextsAsync()).Select(text => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim()).ToList();

    public async Task ZeigtKnopfAsync(string name) => await Assertions.Expect(Knopf(name)).ToBeVisibleAsync();

    public async Task ZeigtKeinenKnopfAsync(string name) => await Assertions.Expect(Knopf(name)).ToHaveCountAsync(0);

    public Task KlickeAsync(string name) => Knopf(name).ClickAsync();

    public Task DoppelklickeAsync(string name) => Knopf(name).DblClickAsync();

    public async Task ZeigtAnsageAsync(string text) => await Assertions.Expect(Ansage).ToHaveTextAsync(text);

    public async Task ZeigtMeldungAsync(string text) =>
        await Assertions.Expect(_seite.Locator("#aufgabe-fenster [data-verlauf=weiter] [role=alert], #aufgabe-fenster [data-verlauf=fehler] [role=alert]")).ToHaveTextAsync(text);

    public async Task FokusLiegtAufDemKnopfAsync(string name) => await Assertions.Expect(Knopf(name)).ToBeFocusedAsync();

    public async Task FokusLiegtAufEintragAsync(int index) => await Assertions.Expect(Eintraege.Nth(index)).ToBeFocusedAsync();

    // Die nächste Lesung (nur eine; weitere laufen echt) anhalten, bis GibFrei gerufen wird; mitFehler beantwortet sie dann mit 500.
    public async Task HalteDieNaechsteLesungAnAsync(bool mitFehler = false, bool nurMitCursor = false)
    {
        var freigabe = new TaskCompletionSource();
        _gehalten = freigabe;
        var gehalten = false;
        await _seite.RouteAsync(Weg, async route =>
        {
            var passt = route.Request.Method == "GET" && !gehalten && (!nurMitCursor || route.Request.Url.Contains("nach=", StringComparison.Ordinal));
            if (!passt)
            {
                await route.FallbackAsync();
                return;
            }

            gehalten = true;
            await freigabe.Task;
            if (mitFehler)
            {
                await route.FulfillAsync(new() { Status = 500, ContentType = "application/json", Body = "{}" });
                return;
            }

            await route.FallbackAsync();
        });
    }

    public void GibFrei() => _gehalten!.TrySetResult();

    public Task StelleDieBreiteEinAsync(int breite) => _seite.SetViewportSizeAsync(breite, 900);

    public Task StelleDasFarbschemaEinAsync(bool dunkel) => _seite.EmulateMediaAsync(new() { ColorScheme = dunkel ? ColorScheme.Dark : ColorScheme.Light });

    // Das Fenster und der Bereich der Ansicht scrollen nicht waagerecht (ein Rest von 1 px Rundung ist erlaubt).
    public async Task<int> WaagerechterUeberstandAsync() => await _seite.EvaluateAsync<int>("""
        () => {
          const fenster = document.querySelector("#aufgabe-fenster");
          const liste = fenster.querySelector("[data-verlauf=liste]");
          const betroffene = [document.documentElement, fenster, liste, liste.parentElement];
          return Math.max(...betroffene.map(element => element.scrollWidth - element.clientWidth), 0);
        }
        """);

    public async Task<double> HoeheDesKnopfesAsync(string name) => (await Knopf(name).BoundingBoxAsync())!.Height;

    // Kontrast (WCAG) der Schriftfarbe des Elements gegen den ersten deckenden Hintergrund darüber.
    public async Task<double> KontrastAsync(string selektor) => await _seite.Locator("#aufgabe-fenster " + selektor).First.EvaluateAsync<double>("""
        element => {
          // Jede CSS-Farbschreibweise (auch color-mix, oklab) wird über eine Zeichenfläche in sRGB mit Deckkraft gelesen.
          const flaeche = document.createElement("canvas").getContext("2d", { willReadFrequently: true });
          const zerlege = farbe => {
            flaeche.clearRect(0, 0, 1, 1);
            flaeche.fillStyle = "#000";
            flaeche.fillStyle = farbe;
            flaeche.fillRect(0, 0, 1, 1);
            const [r, g, b, a] = flaeche.getImageData(0, 0, 1, 1).data;
            return [r, g, b, a / 255];
          };
          const hell = kanaele => {
            const [r, g, b] = kanaele.slice(0, 3).map(wert => { const s = wert / 255; return s <= 0.03928 ? s / 12.92 : Math.pow((s + 0.055) / 1.055, 2.4); });
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
          };
          const vordergrund = zerlege(getComputedStyle(element).color);
          let hintergrund = [255, 255, 255];
          for (let knoten = element; knoten; knoten = knoten.parentElement) {
            const kanaele = zerlege(getComputedStyle(knoten).backgroundColor);
            if (kanaele.length >= 3 && (kanaele.length === 3 || kanaele[3] > 0.99)) { hintergrund = kanaele; break; }
          }
          const [a, b] = [hell(vordergrund), hell(hintergrund)].sort((x, y) => y - x);
          return (a + 0.05) / (b + 0.05);
        }
        """);
}

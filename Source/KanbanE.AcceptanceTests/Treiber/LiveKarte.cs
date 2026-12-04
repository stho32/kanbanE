using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class LiveKarte(IPage seite)
{
    public async Task ZeigtKlasseWieImFensterAsync(Guid aufgabe, string? bezeichnung)
    {
        await ZeigtKartenklasseAsync(aufgabe, bezeichnung);
        if (bezeichnung is null)
        {
            return;
        }

        var linieImFenster = await seite.Locator(".klassenkopf-farbfeld:not([hidden])").EvaluateAsync<string>(
            "feld => getComputedStyle(feld).backgroundColor");
        await Expect(Karte(aufgabe).Locator(".karte-klassenfarbe")).ToHaveCSSAsync("background-color", linieImFenster);
    }

    public async Task ZeigtKartenklasseAsync(Guid aufgabe, string? bezeichnung)
    {
        var karte = Karte(aufgabe);
        await Expect(karte).ToHaveCountAsync(1);
        var chip = karte.Locator(".karte-klasse");
        if (bezeichnung is null)
        {
            await Expect(chip).ToHaveCountAsync(0);
            await Expect(karte).ToHaveCSSAsync("border-inline-start-width", "1px");
            return;
        }

        await Expect(chip).ToHaveTextAsync(bezeichnung);
    }

    public Task IstFokussiertAsync(Guid aufgabe) => Expect(Kartenlink(aufgabe)).ToBeFocusedAsync();

    public Task LadeNeuAsync() => seite.ReloadAsync();

    public Task FokussiereAsync(Guid aufgabe) => Kartenlink(aufgabe).FocusAsync();

    public Task<string> AnsageAsync() => seite.Locator("#board-ansage").InnerTextAsync();

    public Task ZeigtMetadatumAsync(Guid aufgabe, string text) =>
        Expect(Kartenlink(aufgabe).Locator("..").GetByText(text, new() { Exact = true })).ToBeVisibleAsync();

    public Task ZeigtSignalAsync(Guid aufgabe, string text) =>
        Expect(Karte(aufgabe).GetByRole(AriaRole.Img, new() { Name = $"Signal: {text}", Exact = true })).ToBeVisibleAsync();

    public Task KartenlinkHeisstAsync(Guid aufgabe, string name) =>
        Expect(Kartenlink(aufgabe)).ToHaveAccessibleNameAsync(name);

    public Task KarteWirdNichtAngezeigtAsync(Guid aufgabe) => Expect(Kartenlink(aufgabe)).ToHaveCountAsync(0);

    public async Task GreifeKarteAsync(Guid aufgabe)
    {
        var karte = Karte(aufgabe);
        var rect = await karte.BoundingBoxAsync() ?? throw new InvalidOperationException("Die Karte fehlt.");
        await seite.Mouse.MoveAsync(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        await seite.Mouse.DownAsync();
        await seite.Mouse.MoveAsync(rect.X + rect.Width / 2 + 20, rect.Y + rect.Height / 2);
        await KarteWirdGehaltenAsync();
    }

    public Task KarteWirdGehaltenAsync() => Expect(seite.Locator(".zieh-karte")).ToHaveCountAsync(1);

    public async Task BrichZugAbAsync()
    {
        await seite.Keyboard.PressAsync("Escape");
        await seite.Mouse.UpAsync();
    }

    public async Task ZieheInSpalteAsync(Guid aufgabe, int ziel)
    {
        await GreifeKarteAsync(aufgabe);
        var liste = seite.Locator($".bahn[data-spalte='{ziel}'] .karten");
        var rect = await liste.BoundingBoxAsync() ?? throw new InvalidOperationException("Die Zielspalte fehlt.");
        await seite.Mouse.MoveAsync(rect.X + rect.Width / 2, rect.Y + 12, new() { Steps = 8 });
        await Expect(liste.Locator(".zieh-einfuegemarke")).ToBeVisibleAsync();
        await seite.Mouse.UpAsync();
    }

    public async Task<(Task Angefragt, Action Freigeben)> HalteDenNaechstenZugAnAsync()
    {
        var angefragt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.RouteAsync("**/bewegen", async route =>
        {
            angefragt.TrySetResult();
            await freigabe.Task;
            await route.FallbackAsync();
        }, new() { Times = 1 });
        return (angefragt.Task, () => freigabe.TrySetResult());
    }

    public async Task BeobachteStroemeNachNeuladenAsync()
    {
        await seite.AddInitScriptAsync("""
            window.stromprobe = [];
            window.weckrufe = [];
            const BrowserEventSource = window.EventSource;
            window.EventSource = class extends BrowserEventSource {
              constructor(...parameter) {
                super(...parameter);
                window.stromprobe.push(this);
                this.addEventListener("aufgabe.geaendert", ereignis => window.weckrufe.push(ereignis.data));
              }
            };
            """);
        await LadeNeuAsync();
    }

    public Task WarteAufWeckrufeAsync(int erwartet) =>
        seite.WaitForFunctionAsync("anzahl => window.weckrufe.length >= anzahl", erwartet, new() { Timeout = 10_000 });

    public Task<int> AnzahlStroemeAsync() => seite.EvaluateAsync<int>("() => window.stromprobe.length");

    public Task LasseStromUnerreichbarAsync() =>
        seite.RouteAsync("**/api/ereignisse?board=*", route => route.FulfillAsync(new() { Status = 204 }));

    public Task WarteAufStromzahlAsync(int erwartet) =>
        seite.WaitForFunctionAsync("anzahl => window.stromprobe.length === anzahl", erwartet, new() { Timeout = 10_000 });

    public Task SendeWeckrufAsync(int strom, string daten) =>
        seite.EvaluateAsync("([strom, data]) => window.stromprobe[strom].dispatchEvent(new MessageEvent('aufgabe.geaendert', { data }))",
            new object[] { strom, daten });

    public Task MeldeAufgabeAsync(int strom, Guid aufgabe) => SendeWeckrufAsync(strom, $$"""{"aufgabe":"{{aufgabe}}"}""");

    public async Task<IResponse> WarteAufSpaltenantwortAsync(string board, int? spalte = null)
    {
        var spaltenmuster = spalte?.ToString() ?? @"\d+";
        var pfad = new Regex($@"/api/boards/{Regex.Escape(board)}/spalten/{spaltenmuster}/karten\?");
        var antwort = await seite.WaitForResponseAsync(
            antwort => antwort.Request.Method == "GET" && pfad.IsMatch(antwort.Url), new() { Timeout = 10_000 });
        await antwort.FinishedAsync();
        return antwort;
    }

    public Func<int> ZaehleAufgabenlesungen(Guid aufgabe)
    {
        var anzahl = 0;
        seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "GET" && new Uri(anfrage.Url).AbsolutePath == $"/api/aufgaben/{aufgabe}")
            {
                Interlocked.Increment(ref anzahl);
            }
        };
        return () => Volatile.Read(ref anzahl);
    }

    public Func<string[]> ZaehleLesungen()
    {
        var lesungen = new ConcurrentQueue<string>();
        seite.Request += (_, anfrage) =>
        {
            var pfad = new Uri(anfrage.Url).AbsolutePath;
            if (anfrage.Method == "GET" && Regex.IsMatch(pfad, @"^/api/boards/[^/]+/spalten/\d+/karten$")
                && !anfrage.Headers.ContainsKey("x-spaltenprobe"))
            {
                lesungen.Enqueue(pfad);
            }
        };
        return lesungen.ToArray;
    }

    private ILocator Kartenlink(Guid aufgabe) => seite.Locator($"a.karte-link[data-aufgabe-link='{aufgabe}']");

    private ILocator Karte(Guid aufgabe) => Kartenlink(aufgabe).Locator("..");
}

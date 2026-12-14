using System.Runtime.CompilerServices;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Lädt das Tastenregister allein in eine leere Seite, ohne Programm und ohne Server: ein Modultest im Browser.
internal sealed class Tastenprobe : IAsyncDisposable
{
    private const string Inhalt = """
        <!DOCTYPE html><html><body>
        <button id="knopf" type="button">Knopf</button>
        <input id="feld" type="text">
        <textarea id="text"></textarea><span id="folgemarke" hidden></span>
        <div id="menue" role="menu" hidden><button type="button">Eintrag</button></div>
        </body></html>
        """;

    private readonly IPlaywright _playwright;
    private readonly IBrowser _browser;

    private Tastenprobe(IPlaywright playwright, IBrowser browser, IPage seite)
    {
        _playwright = playwright;
        _browser = browser;
        Seite = seite;
    }

    public IPage Seite { get; }

    public static async Task<Tastenprobe> StarteAsync([CallerFilePath] string dieseDatei = "")
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var seite = await browser.NewPageAsync();
        await seite.SetContentAsync(Inhalt);
        await seite.EvaluateAsync("() => { window.ausgeloest = []; }");
        await seite.AddScriptTagAsync(new PageAddScriptTagOptions { Path = Skriptpfad(dieseDatei) });
        return new Tastenprobe(playwright, browser, seite);
    }

    public Task RegistriereAsync(string ort, string kombination) => Seite.EvaluateAsync("""
        ([ort, kombination]) => window.kanbanE.tasten.registriere({ ort, kombination, text: kombination, aktion: () => window.ausgeloest.push(ort + ':' + kombination) })
        """, new[] { ort, kombination });

    public Task RegistriereWerfendAsync(string ort, string kombination) => Seite.EvaluateAsync("""
        ([ort, kombination]) => window.kanbanE.tasten.registriere({ ort, kombination, text: kombination, aktion: () => { throw new Error('kaputt'); } })
        """, new[] { ort, kombination });

    public Task<string?> RegistriereDoppeltAsync(string ort, string kombination) => Seite.EvaluateAsync<string?>("""
        ([ort, kombination]) => {
            try {
                window.kanbanE.tasten.registriere({ ort, kombination, text: 'zweiter', aktion: () => {} });
                return null;
            } catch (fehler) {
                return fehler.message;
            }
        }
        """, new[] { ort, kombination });

    public Task SetzeOrtAsync(string ort) => Seite.EvaluateAsync("ort => window.kanbanE.tasten.setzeOrt(ort)", ort);

    public Task OeffneFensterAsync(string ort) => Seite.EvaluateAsync("ort => window.kanbanE.tasten.oeffneFenster(ort)", ort);

    public Task SchliesseFensterAsync() => Seite.EvaluateAsync("() => window.kanbanE.tasten.schliesseFenster()");

    public Task ZeigeMenueAsync(bool sichtbar) => Seite.EvaluateAsync("sichtbar => { document.getElementById('menue').hidden = !sichtbar; }", sichtbar);

    public Task<string> KombinationAusAsync(object ereignis) => Seite.EvaluateAsync<string>("e => window.kanbanE.tasten.kombinationAus(e)", ereignis);

    public Task<string[]> AusgeloestAsync() => Seite.EvaluateAsync<string[]>("() => window.ausgeloest.slice()");

    public Task<string[]> ListeAsync(string ort) => Seite.EvaluateAsync<string[]>("ort => window.kanbanE.tasten.liste(ort).map(e => e.kombination)", ort);

    public async Task DrueckeAsync(string auswahl, string taste)
    {
        await Seite.Locator(auswahl).FocusAsync();
        await Seite.Keyboard.PressAsync(taste);
    }

    public Task SendeWiederholungAsync(string auswahl, string key, bool strg) => Seite.Locator(auswahl).DispatchEventAsync("keydown",
        new { key, ctrlKey = strg, repeat = true, bubbles = true, cancelable = true });

    public async ValueTask DisposeAsync()
    {
        await _browser.DisposeAsync();
        _playwright.Dispose();
    }

    private static string Skriptpfad(string dieseDatei)
    {
        var verzeichnis = new FileInfo(dieseDatei).Directory;
        while (verzeichnis is not null && !File.Exists(Path.Combine(verzeichnis.FullName, "kanbanE.sln")))
        {
            verzeichnis = verzeichnis.Parent;
        }

        if (verzeichnis is null)
        {
            throw new InvalidOperationException("Source/kanbanE.sln wurde oberhalb dieser Quelldatei nicht gefunden.");
        }

        return Path.Combine(verzeichnis.FullName, "KanbanE.Web", "wwwroot", "tasten.js");
    }
}

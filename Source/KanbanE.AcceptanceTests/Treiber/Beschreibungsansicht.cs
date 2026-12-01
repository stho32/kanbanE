using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class Beschreibungsansicht
{
    private const string Messung = """
        () => {
            const rechtecke = [...document.querySelectorAll('h2')].filter(h => h.textContent === arguments0).flatMap(h => {
                const bereich = document.createRange();
                bereich.selectNodeContents(h);
                return [...bereich.getClientRects()].map(r => r.right);
            });
            return { dokumentbreite: document.documentElement.scrollWidth, sichtbar: document.documentElement.clientWidth, rechterRand: Math.max(...rechtecke) };
        }
        """;

    public static async Task<Pfadmessung> MessePfadueberschriftAsync(string adresse, string schluesselPin, Seitenbreite breite, bool dunkel, string pfad)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = [$"--ignore-certificate-errors-spki-list={schluesselPin}"]
        });
        await using var kontext = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = breite.Breite, Height = breite.Hoehe },
            HasTouch = breite.Breite < 800,
            IsMobile = breite.Breite < 800,
            ColorScheme = dunkel ? ColorScheme.Dark : ColorScheme.Light
        });
        var seite = await kontext.NewPageAsync();
        await seite.GotoAsync($"{adresse}/api", new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await seite.EvaluateAsync("document.fonts.ready.then(() => true)");
        var werte = await seite.EvaluateAsync<JsonElement>(Messung.Replace("arguments0", $"'{pfad}'", StringComparison.Ordinal));
        return new Pfadmessung(werte.GetProperty("dokumentbreite").GetInt32(), werte.GetProperty("sichtbar").GetInt32(),
            werte.GetProperty("rechterRand").GetDouble());
    }
}

internal sealed record Pfadmessung(int Dokumentbreite, int Sichtbar, double RechterRand);

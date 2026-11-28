using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BrowserTreiber
{
    public async Task<Startseite> OeffneOberflaecheAsync(string adresse, string schluesselPin)
    {
        StelleBrowserpfadSicher();
        using var playwright = await Playwright.CreateAsync();
        var startoptionen = new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = [$"--ignore-certificate-errors-spki-list={schluesselPin}"]
        };
        await using var browser = await playwright.Chromium.LaunchAsync(startoptionen);
        await using var kontext = await browser.NewContextAsync();
        var seite = await kontext.NewPageAsync();

        var fehler = new List<string>();
        var dateien = new List<GeladeneDatei>();
        seite.Console += (_, nachricht) =>
        {
            if (nachricht.Type == "error")
            {
                fehler.Add(nachricht.Text);
            }
        };
        seite.PageError += (_, ausnahme) => fehler.Add(ausnahme);
        seite.Response += (_, antwort) => dateien.Add(new GeladeneDatei(antwort.Url, antwort.Status));

        await seite.GotoAsync(adresse, new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await seite.EvaluateAsync("document.fonts.ready.then(() => true)");

        var titel = await seite.TitleAsync();
        var schrift = await seite.EvaluateAsync<string>("getComputedStyle(document.body).fontFamily");
        var alleVonDerInstanzMit200 = dateien.All(datei => datei.Status == 200 && datei.Url.StartsWith(adresse, StringComparison.Ordinal));
        var befund = string.Join(" | ", dateien.Select(datei => $"{datei.Status} {datei.Url}"));

        return new Startseite(titel, schrift, alleVonDerInstanzMit200, fehler.Count == 0, $"{befund} · Fehler: {string.Join(" | ", fehler)}");
    }

    public async Task<string> VersucheOberflaecheOhneSchluesselPinAsync(string adresse)
    {
        StelleBrowserpfadSicher();
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        await using var kontext = await browser.NewContextAsync();
        var seite = await kontext.NewPageAsync();
        try
        {
            await seite.GotoAsync(adresse, new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        }
        catch (PlaywrightException fehler)
        {
            return fehler.Message;
        }

        return "geladen ohne Zertifikatsfehler";
    }

    private static void StelleBrowserpfadSicher()
    {
        var gesetzt = Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH");
        if (!string.IsNullOrWhiteSpace(gesetzt))
        {
            return;
        }

        var pfadDerLaufumgebung = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".cache",
            "software-factory",
            "kanbanE",
            "pw-browser");
        if (Directory.Exists(pfadDerLaufumgebung))
        {
            Environment.SetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH", pfadDerLaufumgebung);
        }
    }

    private sealed record GeladeneDatei(string Url, int Status);
}

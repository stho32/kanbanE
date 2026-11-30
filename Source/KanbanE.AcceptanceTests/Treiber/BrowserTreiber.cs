using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BrowserTreiber
{
    public async Task<Startseite> OeffneOberflaecheAsync(string adresse, string schluesselPin)
    {
        using var playwright = await Playwright.CreateAsync();
        var startoptionen = new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = [$"--ignore-certificate-errors-spki-list={schluesselPin}"]
        };
        await using var browser = await playwright.Chromium.LaunchAsync(startoptionen);
        await using var kontext = await browser.NewContextAsync();
        var seite = await kontext.NewPageAsync();

        var fehlerereignisse = new BrowserEreignisse<string>();
        seite.Console += (_, nachricht) =>
        {
            if (nachricht.Type == "error")
            {
                fehlerereignisse.Erfasse(nachricht.Text);
            }
        };
        seite.PageError += (_, ausnahme) => fehlerereignisse.Erfasse(ausnahme);
        var dateiereignisse = BeobachteDateien(seite);

        await seite.GotoAsync(adresse, new PageGotoOptions { WaitUntil = WaitUntilState.Load });
        await seite.EvaluateAsync("document.fonts.ready.then(() => true)");

        var titel = await seite.TitleAsync();
        var schrift = await seite.EvaluateAsync<string>("getComputedStyle(document.body).fontFamily");
        var dateien = dateiereignisse.Momentaufnahme();
        var fehler = fehlerereignisse.Momentaufnahme();
        var alleVonDerInstanzMit200 = dateien.All(datei => datei.Status == 200 && datei.Url.StartsWith(adresse, StringComparison.Ordinal));
        var befund = string.Join(" | ", dateien.Select(datei => $"{datei.Status} {datei.Url}"));

        return new Startseite(titel, schrift, alleVonDerInstanzMit200, fehler.Length == 0, $"{befund} · Fehler: {string.Join(" | ", fehler)}");
    }

    public async Task<string> VersucheOberflaecheOhneSchluesselPinAsync(string adresse)
    {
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

    internal static BrowserEreignisse<GeladeneDatei> BeobachteDateien(IPage seite)
    {
        var dateien = new BrowserEreignisse<GeladeneDatei>();
        seite.Response += (_, antwort) => dateien.Erfasse(new GeladeneDatei(antwort.Url, antwort.Status));
        return dateien;
    }

    internal sealed record GeladeneDatei(string Url, int Status);
}

using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal enum Infoschliessweg { KnopfInfo, SchliessenImBereich }
internal enum Infospeicherausgang { Konflikt, ZuSchnell, ZuLang, NichtErlaubt, ZuGross, Netzabbruch, Fristablauf }

internal sealed partial class Boardinfo(IPage seite)
{
    private ILocator Bereich => seite.GetByRole(AriaRole.Region, new() { Name = "Info", Exact = true });
    private ILocator Knopf => seite.GetByRole(AriaRole.Button, new() { NameRegex = new("^Info(, Text vorhanden)?$") });
    private ILocator Feld => Bereich.GetByRole(AriaRole.Textbox, new() { Name = "Info-Text als Markdown" });

    public async Task BlendeEinAsync()
    {
        await SchalteInfoAsync();
        await Assertions.Expect(Bereich).ToBeVisibleAsync();
    }

    private async Task SchalteInfoAsync()
    {
        var menue = seite.Locator("#mobilmenue");
        if (await menue.IsVisibleAsync())
        {
            await menue.ClickAsync();
            await seite.GetByRole(AriaRole.Menuitem, new() { Name = "Info" }).ClickAsync();
        }
        else await Knopf.ClickAsync();
    }

    public Task SchliesseAsync() => SchalteInfoAsync();
    public Task ZeigtTextAsync(string text) => Assertions.Expect(Bereich.Locator("#info-inhalt")).ToContainTextAsync(text);
    public Task StelleBrowseruhrAsync() => seite.Clock.InstallAsync();

    public async Task SetzeTextAsync(string text)
    {
        await BeginneEntwurfAsync(text);
        await SpeichereAsync();
    }

    public async Task BeginneEntwurfAsync(string text)
    {
        await Bereich.GetByRole(AriaRole.Button, new() { Name = "Bearbeiten", Exact = true }).ClickAsync();
        await Feld.FillAsync(text);
    }

    public Task SpeichereAsync() => Bereich.GetByRole(AriaRole.Button, new() { Name = "Speichern", Exact = true }).ClickAsync();

    public async Task ZeigtUeberschriftUndLinkAsync(string ueberschrift, string link)
    {
        await ZeigtUeberschriftAsync(ueberschrift);
        var doku = Bereich.GetByRole(AriaRole.Link, new() { Name = link });
        await Assertions.Expect(doku).ToHaveAttributeAsync("rel", "noopener");
        await Assertions.Expect(doku).ToHaveAttributeAsync("target", "_blank");
    }

    public Task ZeigtUeberschriftAsync(string ueberschrift) =>
        Assertions.Expect(Bereich.GetByRole(AriaRole.Heading, new() { Name = ueberschrift })).ToBeVisibleAsync();

    public async Task SpeichereUndBlendeZwischenzeitlichAusAsync(string text, Infoschliessweg weg, Infospeicherausgang ausgang)
    {
        const string pfad = "**/api/boards/*/info";
        var gesendet = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var antworten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var (status, grund, meldung) = Antwort(ausgang);
        async Task FangeAsync(IRoute anfrage)
        {
            if (anfrage.Request.Method != "PUT")
            {
                await anfrage.ContinueAsync();
                return;
            }

            gesendet.TrySetResult();
            await antworten.Task;
            if (ausgang is Infospeicherausgang.Netzabbruch or Infospeicherausgang.Fristablauf)
            {
                await anfrage.AbortAsync();
                return;
            }

            await anfrage.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = $$"""{"fehler":"{{grund}}"}""" });
        }

        await seite.RouteAsync(pfad, FangeAsync);
        try
        {
            await SetzeTextAsync(text);
            await gesendet.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Assertions.Expect(Bereich.GetByRole(AriaRole.Button, new() { Name = "Speichert …", Exact = true })).ToBeDisabledAsync();
            if (weg == Infoschliessweg.KnopfInfo)
            {
                await SchalteInfoAsync();
            }
            else
            {
                await Bereich.GetByRole(AriaRole.Button, new() { Name = "Info-Bereich ausblenden", Exact = true }).ClickAsync();
            }

            await Assertions.Expect(Bereich).ToBeHiddenAsync();
            if (ausgang == Infospeicherausgang.Fristablauf)
            {
                await seite.Clock.FastForwardAsync(15_001);
            }
            else
            {
                antworten.TrySetResult();
            }
            await BlendeEinAsync();
            await Assertions.Expect(Feld).ToHaveValueAsync(text);
            await Assertions.Expect(Bereich.GetByRole(AriaRole.Alert)).ToContainTextAsync(meldung);
            await Bereich.GetByRole(AriaRole.Button, new() { Name = "Abbrechen", Exact = true }).ClickAsync();
        }
        finally
        {
            antworten.TrySetResult();
            await seite.UnrouteAsync(pfad, FangeAsync);
        }
    }

    public async Task ZeigtNurErlaubtenLinkAsync()
    {
        var inhalt = Bereich.Locator("#info-inhalt");
        await Assertions.Expect(inhalt).ToContainTextAsync("<script>window.__infoProbe = 1</script>");
        await Assertions.Expect(inhalt).ToContainTextAsync("![Bild](https://example.org/p.png)");
        await Assertions.Expect(inhalt.GetByRole(AriaRole.Link)).ToHaveCountAsync(1);
        var doku = inhalt.GetByRole(AriaRole.Link, new() { Name = "Doku" });
        await Assertions.Expect(doku).ToHaveAttributeAsync("href", "https://example.org/doku");
        await Assertions.Expect(inhalt.Locator("script, img, iframe, svg")).ToHaveCountAsync(0);
    }

    private static (int Status, string Grund, string Meldung) Antwort(Infospeicherausgang ausgang) => ausgang switch
    {
        Infospeicherausgang.Konflikt => (409, "info.veraltet", "Der Text wurde inzwischen geändert."),
        Infospeicherausgang.ZuSchnell => (503, "info.zu-schnell", "Bitte gleich noch einmal."),
        Infospeicherausgang.ZuLang => (400, "info.text-zu-lang", "Der Text ist zu lang"),
        Infospeicherausgang.NichtErlaubt => (403, "recht.fehlt", "Du darfst auf diesem Board keinen Info-Text setzen."),
        Infospeicherausgang.ZuGross => (413, "anfrage.zu-gross", "Der Text konnte nicht gespeichert werden."),
        Infospeicherausgang.Netzabbruch or Infospeicherausgang.Fristablauf => (0, "", "Das Speichern konnte nicht bestätigt werden."),
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang))
    };
}

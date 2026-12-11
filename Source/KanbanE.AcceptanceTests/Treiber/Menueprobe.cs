using System.Runtime.CompilerServices;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Menueprobe(IPlaywright playwright, IBrowser browser, IBrowserContext kontext, IPage seite) : IAsyncDisposable
{
    private ILocator Menue => seite.GetByRole(AriaRole.Menu);
    private ILocator Knopf(string name) => seite.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
    private ILocator Eintrag(string name) => Menue.GetByRole(AriaRole.Menuitem, new() { Name = name, Exact = true });

    public static async Task<Menueprobe> StarteAsync([CallerFilePath] string dieseDatei = "")
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        var kontext = await browser.NewContextAsync();
        var seite = await kontext.NewPageAsync();
        var probe = new Menueprobe(playwright, browser, kontext, seite);
        try
        {
            await probe.LadeBausteineAsync(dieseDatei);
            return probe;
        }
        catch
        {
            await probe.DisposeAsync();
            throw;
        }
    }

    private async Task LadeBausteineAsync(string dieseDatei)
    {
        await seite.SetContentAsync("""
            <!doctype html>
            <button type="button">Vorher</button>
            <button type="button" aria-haspopup="menu" aria-expanded="false">Erstes Menü</button>
            <button type="button">Nachher</button>
            <button type="button" aria-haspopup="menu" aria-expanded="false">Zweites Menü</button>
            <output id="aktionen"></output>
            """);
        var source = new FileInfo(dieseDatei).Directory;
        while (source is not null && !File.Exists(Path.Combine(source.FullName, "kanbanE.sln")))
        {
            source = source.Parent;
        }

        var web = Path.Combine(source?.FullName ?? throw new InvalidOperationException("Source/kanbanE.sln fehlt."), "KanbanE.Web", "wwwroot");
        var seitenquelltext = await File.ReadAllTextAsync(Path.Combine(web, "index.html"));
        foreach (var datei in new[] { "kd-tokens.css", "kd-base.css", "menue.css" })
        {
            if (seitenquelltext.Contains($"href=\"/{datei}\"", StringComparison.Ordinal))
            {
                await seite.AddStyleTagAsync(new() { Path = Path.Combine(web, datei) });
            }
        }

        foreach (var datei in new[] { "menue.js", "spalten-menue.js" })
        {
            if (seitenquelltext.Contains($"src=\"/{datei}\"", StringComparison.Ordinal))
            {
                await seite.AddScriptTagAsync(new() { Path = Path.Combine(web, datei) });
            }
        }
    }

    public Task OeffneAsync(string knopf, bool letzter = false) => Knopf(knopf).EvaluateAsync("""
        (anker, letzter) => {
            const eintraege = [
                { id: 'erst', text: 'Erste Aktion' },
                { id: 'gesperrt', text: 'Gesperrte Aktion', grund: 'Die Spalte ist leer' },
                { id: 'fremdtext', text: '<b>x</b>' }
            ].map(eintrag => ({ ...eintrag, aktion() {
                const menus = document.querySelectorAll('[role=menu]').length;
                const fokus = document.activeElement.textContent;
                document.getElementById('aktionen').append(`${eintrag.text}:${menus}:${fokus}\n`);
            } }));
            window.kanbanE?.menue?.oeffne({ anker, eintraege, letzter });
        }
        """, letzter);

    public async Task ZeigtDreiEintraegeMitFokusAsync(string anker, string fokus)
    {
        await Assertions.Expect(Menue).ToHaveCountAsync(1);
        var kontrolliertesMenue = await Knopf(anker).GetAttributeAsync("aria-controls");
        Assert.That(kontrolliertesMenue, Is.Not.Null.And.Not.Empty);
        await Assertions.Expect(Menue).ToHaveAttributeAsync("id", kontrolliertesMenue!);
        await Assertions.Expect(Knopf(anker)).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(Menue.GetByRole(AriaRole.Menuitem)).ToHaveCountAsync(3);
        await EintragIstFokussiertAsync(fokus);
    }

    public Task TextIstKeinMarkupAsync() => Assertions.Expect(Menue.Locator("b")).ToHaveCountAsync(0);

    public Task EintragIstFokussiertAsync(string name) => Assertions.Expect(Eintrag(name)).ToBeFocusedAsync();

    public Task KnopfIstEingeklapptAsync(string name) => Assertions.Expect(Knopf(name)).ToHaveAttributeAsync("aria-expanded", "false");

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public async Task DrueckeUndPruefeFokusAsync(string taste, string ziel)
    {
        await DrueckeAsync(taste);
        await EintragIstFokussiertAsync(ziel);
    }

    public async Task GesperrterEintragZeigtSeinenGrundAsync()
    {
        var gesperrt = Eintrag("Gesperrte Aktion");
        await Assertions.Expect(gesperrt).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(gesperrt).ToHaveAccessibleDescriptionAsync("Die Spalte ist leer");
        await Assertions.Expect(Menue.GetByText("Die Spalte ist leer", new() { Exact = true })).ToBeVisibleAsync();
    }

    public async Task HatAktionenAsync(params string[] aktionen)
    {
        var text = await seite.Locator("#aktionen").TextContentAsync();
        Assert.That(text!.Split('\n', StringSplitOptions.RemoveEmptyEntries), Is.EqualTo(aktionen));
    }

    public Task SchliesseAsync() => seite.EvaluateAsync("() => window.kanbanE.menue.schliesse(true)");

    public Task SchliesseUeberAsync(string weg)
    {
        if (weg == "Klick")
        {
            return Knopf("Zweites Menü").ClickAsync();
        }

        return DrueckeAsync(weg);
    }

    public async Task IstGeschlossenMitFokusAsync(string ziel, string anker = "Zweites Menü")
    {
        await Assertions.Expect(Menue).ToHaveCountAsync(0);
        await KnopfIstEingeklapptAsync(anker);
        await Assertions.Expect(Knopf(ziel)).ToBeFocusedAsync();
    }

    public Task<string[]?> TexteFuerRechtAsync(string recht) =>
        seite.EvaluateAsync<string[]?>("recht => window.kanbanE?.spaltenMenueEintraege?.(recht, { id: 2 }).map(eintrag => eintrag.text) ?? null", recht);

    public async Task SetzeAnkerAnFensterrandAsync(bool rechts)
    {
        await seite.SetViewportSizeAsync(360, 640);
        await Knopf("Erstes Menü").EvaluateAsync("""
            (anker, rechts) => {
                anker.style.position = 'fixed';
                anker.style.top = '50px';
                if (rechts) anker.style.right = '0';
                else anker.style.left = '0';
            }
            """, rechts);
    }

    public async Task PasstAmFensterrandAsync(bool rechts)
    {
        var flaeche = await Menue.BoundingBoxAsync() ?? throw new AssertionException("Die Menüfläche fehlt.");
        var eintrag = await Eintrag("Erste Aktion").BoundingBoxAsync() ?? throw new AssertionException("Der Eintrag fehlt.");
        var rand = rechts ? 360 - flaeche.X - flaeche.Width : flaeche.X;
        Assert.Multiple(() =>
        {
            Assert.That(rand, Is.EqualTo(8).Within(1));
            Assert.That(flaeche.Width, Is.LessThanOrEqualTo(344));
            Assert.That(eintrag.Width, Is.GreaterThanOrEqualTo(44));
            Assert.That(eintrag.Height, Is.GreaterThanOrEqualTo(44));
        });
    }

    public async ValueTask DisposeAsync()
    {
        await kontext.DisposeAsync();
        await browser.DisposeAsync();
        playwright.Dispose();
    }
}

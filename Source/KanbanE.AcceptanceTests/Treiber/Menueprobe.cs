using System.Runtime.CompilerServices;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Menueprobe(IPlaywright playwright, IBrowser browser, IBrowserContext kontext, IPage seite) : IAsyncDisposable
{
    private const int Fensterbreite = 360;
    private ILocator Menue => seite.GetByRole(AriaRole.Menu);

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
        var web = FindeWebwurzel(dieseDatei);
        var seitenquelltext = await File.ReadAllTextAsync(Path.Combine(web, "index.html"));
        await LadeStileAsync(web, seitenquelltext);
        await LadeSkripteAsync(web, seitenquelltext);
    }

    private static string FindeWebwurzel(string dieseDatei)
    {
        for (var source = new FileInfo(dieseDatei).Directory; source is not null; source = source.Parent)
        {
            var istSource = File.Exists(Path.Combine(source.FullName, "kanbanE.sln"));
            if (istSource)
            {
                return Path.Combine(source.FullName, "KanbanE.Web", "wwwroot");
            }
        }

        throw new InvalidOperationException("Source/kanbanE.sln fehlt.");
    }

    private async Task LadeStileAsync(string web, string seitenquelltext)
    {
        foreach (var datei in new[] { "kd-tokens.css", "kd-base.css", "menue.css" })
        {
            var gehoertZurSeite = seitenquelltext.Contains($"href=\"/{datei}\"", StringComparison.Ordinal);
            if (gehoertZurSeite)
            {
                await seite.AddStyleTagAsync(new() { Path = Path.Combine(web, datei) });
            }
        }
    }

    private async Task LadeSkripteAsync(string web, string seitenquelltext)
    {
        foreach (var datei in new[] { "menue.js", "spalten-menue.js" })
        {
            var gehoertZurSeite = seitenquelltext.Contains($"src=\"/{datei}\"", StringComparison.Ordinal);
            if (gehoertZurSeite)
            {
                await seite.AddScriptTagAsync(new() { Path = Path.Combine(web, datei) });
            }
        }
    }

    public async Task PruefeKuerzelAsync()
    {
        var abweisung = Assert.ThrowsAsync<PlaywrightException>(async () => await Knopf("Erstes Menü").EvaluateAsync("""
            anker => kanbanE.menue.oeffne({ anker, eintraege: [{ text: "Extern", href: "https://example.org/" }] })
            """), "Nur interne Seitenziele sind erlaubt");
        Assert.That(abweisung?.Message, Does.Contain("Nur interne Seitenziele sind erlaubt."));
        await Knopf("Erstes Menü").EvaluateAsync("""
            anker => kanbanE.menue.oeffne({ anker, eintraege: [
                { text: 'Board', aktion() {} }, { text: 'Benutzer', kuerzel: 'g p', aktion() {} }
            ] })
            """);
        var eintraege = Menue.GetByRole(AriaRole.Menuitem);
        await Assertions.Expect(eintraege.First).ToHaveAccessibleNameAsync("Board");
        await Assertions.Expect(eintraege.First.Locator("kbd")).ToHaveCountAsync(0);
        await Assertions.Expect(eintraege.Last).ToHaveAccessibleNameAsync("Benutzer, Kürzel g dann p");
        await Assertions.Expect(eintraege.Last.Locator("kbd[aria-hidden=true]")).ToHaveTextAsync("g p");
        await Assertions.Expect(Menue.Locator("[aria-keyshortcuts]")).ToHaveCountAsync(0);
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
        seite.EvaluateAsync<string[]?>("""
            recht => window.kanbanE?.spaltenMenueEintraege?.(recht, { id: 2 }, { position: 1, anzahlSpalten: 3 })
                .map(eintrag => eintrag.text) ?? null
            """, recht);

    public async Task SetzeAnkerAnFensterrandAsync(bool rechts)
    {
        await seite.SetViewportSizeAsync(Fensterbreite, 640);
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
        var flaeche = await Menue.BoundingBoxAsync();
        var eintrag = await Eintrag("Erste Aktion").BoundingBoxAsync();
        Assert.That(flaeche, Is.Not.Null, "Die Menüfläche fehlt.");
        Assert.That(eintrag, Is.Not.Null, "Der Eintrag fehlt.");
        var rand = flaeche!.X;
        if (rechts)
        {
            rand = Fensterbreite - flaeche.X - flaeche.Width;
        }

        const int fensterrand = 8;
        const int mindestziel = 44;
        Assert.Multiple(() =>
        {
            Assert.That(rand, Is.EqualTo(fensterrand).Within(1));
            Assert.That(flaeche.Width, Is.LessThanOrEqualTo(Fensterbreite - 2 * fensterrand));
            Assert.That(eintrag!.Width, Is.GreaterThanOrEqualTo(mindestziel));
            Assert.That(eintrag.Height, Is.GreaterThanOrEqualTo(mindestziel));
        });
    }

    public async ValueTask DisposeAsync()
    {
        await kontext.DisposeAsync();
        await browser.DisposeAsync();
        playwright.Dispose();
    }

    private ILocator Knopf(string name) => seite.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private ILocator Eintrag(string name) => Menue.GetByRole(AriaRole.Menuitem, new() { Name = name, Exact = true });
}

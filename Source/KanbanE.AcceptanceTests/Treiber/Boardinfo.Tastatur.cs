using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Boardinfo
{
    private ILocator Infotext => Bereich.Locator("#info-inhalt");
    private ILocator Tabelle => Infotext.GetByRole(AriaRole.Region, new() { Name = "Tabelle", Exact = true });
    private ILocator Codeblock => Infotext.GetByRole(AriaRole.Region, new() { Name = "Codeblock", Exact = true });
    private ILocator Link(string name) => Infotext.GetByRole(AriaRole.Link, new() { Name = name + " (öffnet in einem neuen Tab)", Exact = true });

    public async Task TabbtZuLimitsAsync()
    {
        await Infotext.FocusAsync();
        await seite.Keyboard.PressAsync("Tab");
        await ZeigtFokusAufLimitsAsync();
    }

    public async Task TabbtZurTabelleAsync()
    {
        await seite.Keyboard.PressAsync("Tab");
        await ZeigtFokusAufTabelleAsync();
    }

    public async Task TabbtZuDokuAsync(int vorkommen = 1)
    {
        await seite.Keyboard.PressAsync("Tab");
        await ZeigtFokusAufDokuAsync(vorkommen);
    }

    public async Task TabbtZumCodeblockAsync()
    {
        await seite.Keyboard.PressAsync("Tab");
        await ZeigtSichtbarenFokusAsync(Codeblock);
    }

    public async Task TabbtAusDemInfotextAsync()
    {
        await seite.Keyboard.PressAsync("Tab");
        var istImText = await Infotext.EvaluateAsync<bool>("text => text.contains(document.activeElement)");
        Assert.That(istImText, Is.False, "Text ohne Hüllen enthält nach dem Link keinen weiteren Tab-Halt");
    }

    public Task ZeigtFokusAufLimitsAsync() => ZeigtSichtbarenFokusAsync(Link("Limits"));
    public Task ZeigtFokusAufTabelleAsync() => ZeigtSichtbarenFokusAsync(Tabelle);
    public Task ZeigtFokusAufDokuAsync(int vorkommen) => ZeigtSichtbarenFokusAsync(Link("Doku").Nth(vorkommen - 1));
    public async Task ZeigtFokusAufInfotextAsync()
    {
        await ZeigtSichtbarenFokusAsync(Infotext);
        await Assertions.Expect(Bereich.GetByRole(AriaRole.Region, new() { Name = "Info-Text", Exact = true })).ToBeVisibleAsync();
    }

    public Task FokussiereInfoKnopfAsync() => Knopf.FocusAsync();
    public Task ZeigtFokusAufInfoKnopfAsync() => Assertions.Expect(Knopf).ToBeFocusedAsync();
    public Task FokussiereBoardtitelAsync() => seite.Locator("#boardsicht-titel").FocusAsync();
    public Task ZeigtFokusAufBoardtitelAsync() => Assertions.Expect(seite.Locator("#boardsicht-titel")).ToBeFocusedAsync();

    public async Task PfeilRechtsScrolltDieFokussierteHuelleAsync()
    {
        const string versatz = "() => document.activeElement.scrollLeft";
        var vorher = await seite.EvaluateAsync<double>(versatz);
        await seite.Keyboard.PressAsync("ArrowRight");
        await seite.WaitForFunctionAsync($"vorher => ({versatz})() > vorher", vorher, new() { Timeout = 3000 });
    }

    public async Task ZeigtUngebrocheneScrollbareCodezeileAsync(string zeile)
    {
        var code = Infotext.Locator("pre code");
        await Assertions.Expect(code).ToHaveTextAsync(zeile);
        var zeilenhoehen = await code.EvaluateAsync<int>("""
            code => {
                const bereich = document.createRange();
                bereich.selectNodeContents(code);
                return [...bereich.getClientRects()].filter(rect => rect.width > 0).length;
            }
            """);
        Assert.That(zeilenhoehen, Is.EqualTo(1), "die 200 Zeichen stehen in einer Zeile");
        var istScrollbar = await code.EvaluateAsync<bool>("code => code.parentElement.scrollWidth > code.parentElement.clientWidth");
        Assert.That(istScrollbar, Is.True, "die Codezeile ist breiter als ihre Hülle");
    }

    public async Task ZeigtTabelleOhneSeitenueberlaufAsync(bool mitLink)
    {
        var tabelle = Infotext.Locator(".md-tab");
        var doku = Link("Doku");
        await ZeigtKeinenSeitenueberlaufAsync();
        if (mitLink)
            await Assertions.Expect(doku).ToHaveCountAsync(1);
        else
            await Assertions.Expect(doku).ToHaveCountAsync(0);
        var erreichtRechtesEnde = await tabelle.EvaluateAsync<bool>("""
            huelle => {
                huelle.scrollLeft = huelle.scrollWidth;
                return huelle.scrollLeft > 0 && Math.abs(huelle.scrollLeft + huelle.clientWidth - huelle.scrollWidth) <= 1;
            }
            """);
        Assert.That(erreichtRechtesEnde, Is.True, "die Tabelle reicht über die Hülle hinaus und scrollt tatsächlich");
        await ZeigtKeinenSeitenueberlaufAsync();
    }

    public async Task ZeigtKeinenSeitenueberlaufAsync()
    {
        var breiten = await seite.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, window.innerWidth]");
        Assert.That(breiten[0], Is.EqualTo(breiten[1]), "Dokumentbreite stimmt mit Fensterbreite überein");
    }

    private static async Task ZeigtSichtbarenFokusAsync(ILocator ziel)
    {
        await Assertions.Expect(ziel).ToBeFocusedAsync(new() { Timeout = 3000 });
        var istSichtbar = await ziel.EvaluateAsync<bool>("""
            ziel => ziel.matches(":focus-visible") && getComputedStyle(ziel).outlineStyle !== "none"
                && getComputedStyle(ziel).outlineWidth === "2px"
            """);
        Assert.That(istSichtbar, Is.True, "sichtbarer Tastaturfokus mit 2 px Ring");
        await Assertions.Expect(ziel).ToBeInViewportAsync();
    }
}

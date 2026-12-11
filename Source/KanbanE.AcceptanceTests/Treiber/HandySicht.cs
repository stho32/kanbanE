using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class HandySicht(IPage seite)
{
    private ILocator Bahnen => seite.Locator("#bahnen");
    private ILocator Gruppe => seite.GetByRole(AriaRole.Group, new() { Name = "Spalten", Exact = true });
    private ILocator Waehler => Gruppe.Locator("[aria-haspopup=menu]");
    private ILocator Menue => seite.GetByRole(AriaRole.Menu, new() { Name = "Spalten", Exact = true });

    public async Task PruefeBahnbreiteAsync(int breite)
    {
        var bahnbreiten = await Bahnen.EvaluateAsync<double[]>("""
            reihe => [...reihe.children].map(bahn => bahn.getBoundingClientRect().width)
            """);
        Assert.That(bahnbreiten.Length, Is.GreaterThan(1));
        if (breite >= 600)
        {
            Assert.That(bahnbreiten, Is.All.EqualTo(272));
            await Assertions.Expect(Gruppe).ToBeHiddenAsync();
            return;
        }

        var reihenbreite = await Bahnen.EvaluateAsync<int>("reihe => reihe.clientWidth");
        Assert.That(bahnbreiten, Is.All.EqualTo(reihenbreite).Within(1));
        await Assertions.Expect(Bahnen).ToHaveCSSAsync("scroll-snap-type", "x mandatory");
        await Assertions.Expect(Bahnen).ToHaveCSSAsync("overscroll-behavior-x", "contain");
        Assert.That(await new Boardumschalter(seite).SeiteScrolltNichtQuerAsync(), Is.True);
    }

    public async Task IstEingerastetAsync(int index)
    {
        await seite.WaitForFunctionAsync("""
            index => {
                const reihe = document.getElementById("bahnen");
                const bahn = reihe.children[index];
                return Math.abs(bahn.getBoundingClientRect().left - reihe.getBoundingClientRect().left - reihe.clientLeft) < 1;
            }
            """, index, new() { Timeout = 5000 });
    }

    public async Task WischeNachLinksAsync()
    {
        var rahmen = await Bahnen.BoundingBoxAsync();
        Assert.That(rahmen, Is.Not.Null);
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            await sitzung.SendAsync("Input.synthesizeScrollGesture", new Dictionary<string, object>
            {
                ["x"] = rahmen!.X + 0.8 * rahmen.Width,
                ["y"] = rahmen.Y + 24,
                ["xDistance"] = -0.65 * rahmen.Width,
                ["speed"] = 450,
                ["preventFling"] = true,
                ["gestureSourceType"] = "touch"
            });
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    public async Task WaehleZweiteSpalteMitTastaturAsync()
    {
        await Waehler.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Menue.GetByRole(AriaRole.Menuitem).First).ToHaveAttributeAsync("aria-current", "true");
        await seite.Keyboard.PressAsync("ArrowDown");
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Waehler).ToBeFocusedAsync();
    }

    public async Task PruefeAnzeigeUndAnsageAsync(string spalte, int stelle, int anzahl, string karten)
    {
        await Assertions.Expect(Waehler).ToHaveAccessibleNameAsync($"{spalte}, {stelle} von {anzahl}, {karten}");
        await Assertions.Expect(Gruppe.GetByRole(AriaRole.Status)).ToHaveTextAsync($"Spalte „{spalte}“, {stelle} von {anzahl}, {karten}");
    }

    public async Task PruefeSichtAsync()
    {
        var verstosse = await seite.EvaluateAsync<string[]>(MissVerstoesse);
        Assert.That(verstosse, Is.Empty, string.Join("; ", verstosse));
    }

    private const string MissVerstoesse = """
        () => {
            const wurzel = document.documentElement;
            const breite = wurzel.clientWidth;
            const verstosse = [];
            for (const flaeche of [wurzel, document.body]) {
                if (flaeche.scrollWidth > flaeche.clientWidth) {
                    verstosse.push(`Seitenüberlauf: ${flaeche.tagName} ${flaeche.scrollWidth}/${flaeche.clientWidth}`);
                }
            }
            const reihe = document.getElementById("bahnen");
            const reihenRect = reihe.getBoundingClientRect();
            const volleBahnen = [...reihe.children].filter(bahn => {
                const rect = bahn.getBoundingClientRect();
                return Math.abs(rect.left - reihenRect.left - reihe.clientLeft) < 1 &&
                    Math.abs(rect.width - reihe.clientWidth) < 1;
            });
            if (volleBahnen.length !== 1) verstosse.push("Keine ganze Spalte im Bild");
            for (const element of document.body.querySelectorAll("*")) {
                if (element.matches("#bahnen, .md-tab, pre[tabindex]")) continue;
                const stil = getComputedStyle(element);
                if (["auto", "scroll"].includes(stil.overflowX) && element.scrollWidth > element.clientWidth) {
                    verstosse.push(`Quer scrollender Behälter: ${element.id || element.className || element.tagName}`);
                }
            }
            return verstosse;
        }
        """;
}

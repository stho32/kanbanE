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

    public Task WischeNachLinksAsync() => WischeUeberAsync(Bahnen, nachLinks: true, hoeheImZiel: 60);

    private async Task WischeUeberAsync(ILocator flaeche, bool nachLinks, double hoeheImZiel)
    {
        var rahmen = await flaeche.BoundingBoxAsync();
        Assert.That(rahmen, Is.Not.Null);
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            var startanteil = 0.80;
            var richtung = -1;
            if (!nachLinks)
            {
                startanteil = 1 - startanteil;
                richtung = 1;
            }
            var startX = rahmen!.X + startanteil * rahmen.Width;
            var y = rahmen.Y + hoeheImZiel;
            await SendeTouchAsync(sitzung, "touchStart", [new { x = startX, y }]);
            for (var schritt = 1; schritt <= 10; schritt++)
            {
                var x = startX + richtung * schritt * 0.065 * rahmen.Width;
                await SendeTouchAsync(sitzung, "touchMove", [new { x, y }]);
            }
            await SendeTouchAsync(sitzung, "touchEnd", []);
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    public async Task WischeUeberZweiSpaltenAsync()
    {
        var rahmen = await Bahnen.BoundingBoxAsync();
        Assert.That(rahmen, Is.Not.Null);
        await Bahnen.EvaluateAsync("""
            reihe => {
                window.spaltenwischAbgeschlossen = false;
                reihe.addEventListener("scrollend", () => { window.spaltenwischAbgeschlossen = true; }, { once: true });
            }
            """);
        var sitzung = await seite.Context.NewCDPSessionAsync(seite);
        try
        {
            await SendeWischUeberZweiSpaltenAsync(sitzung, rahmen!);
            await seite.WaitForFunctionAsync("() => window.spaltenwischAbgeschlossen", null, new() { Timeout = 5000 });
        }
        finally
        {
            await sitzung.DetachAsync();
        }
    }

    private async Task SendeWischUeberZweiSpaltenAsync(ICDPSession sitzung, LocatorBoundingBoxResult rahmen)
    {
        const double startanteil = 0.89;
        const double hoeheImZiel = 60;
        var startX = rahmen.X + startanteil * rahmen.Width;
        var y = rahmen.Y + hoeheImZiel;
        var startzeitInSekunden = await seite.EvaluateAsync<double>("() => Date.now() / 1000");
        await SendeTouchAsync(sitzung, "touchStart", [new { x = startX, y }], startzeitInSekunden);

        // CDP führt einen Kontakt über die Sichtkante hinaus, unabhängig von Chromiums Schwungphysik.
        var wegInPixel = 2 * rahmen.Width;
        const int schritte = 10;
        const int tempoInPixelJeSekunde = 500;
        for (var schritt = 1; schritt <= schritte; schritt++)
        {
            var weg = schritt * wegInPixel / schritte;
            var zeitInSekunden = startzeitInSekunden + weg / tempoInPixelJeSekunde;
            await SendeTouchAsync(sitzung, "touchMove", [new { x = startX - weg, y }], zeitInSekunden);
            var istAufHoeheDerZweitenSpalte = schritt == schritte / 2;
            if (istAufHoeheDerZweitenSpalte)
            {
                await seite.WaitForFunctionAsync("""
                    () => {
                        const reihe = document.getElementById("bahnen");
                        return Math.round(reihe.scrollLeft / reihe.clientWidth) === 1;
                    }
                    """, null, new() { Timeout = 5000 });
            }
        }
        const double abstandZurLetztenBeruehrungInSekunden = 0.001;
        var endeInSekunden = startzeitInSekunden + wegInPixel / tempoInPixelJeSekunde + abstandZurLetztenBeruehrungInSekunden;
        await SendeTouchAsync(sitzung, "touchEnd", [], endeInSekunden);
    }

    private static Task SendeTouchAsync(ICDPSession sitzung, string typ, object[] punkte, double? zeitInSekunden = null)
    {
        var parameter = new Dictionary<string, object> { ["type"] = typ, ["touchPoints"] = punkte };
        if (zeitInSekunden.HasValue) parameter["timestamp"] = zeitInSekunden.Value;
        return sitzung.SendAsync("Input.dispatchTouchEvent", parameter);
    }

    public async Task PruefeSenkrechtenBildlaufAsync(int index)
    {
        await seite.SetViewportSizeAsync(320, 640);
        var liste = Bahnen.Locator(".karten").Nth(index);
        var vorher = await LiesKopflageAsync(index);
        await liste.EvaluateAsync("liste => { liste.scrollTop = 2000; }");
        var bildlauf = await liste.EvaluateAsync<int>("liste => liste.scrollTop");
        Assert.That(bildlauf, Is.GreaterThan(1000));
        Assert.That(await LiesKopflageAsync(index), Is.EqualTo(vorher));
        Assert.That(await seite.EvaluateAsync<int>("() => document.scrollingElement.scrollTop"), Is.Zero);
    }

    private Task<double[]> LiesKopflageAsync(int index) =>
        seite.Locator($".kz, .bahn:nth-child({index + 1}) .bahn-kopf").EvaluateAllAsync<double[]>(
            "koepfe => koepfe.map(kopf => kopf.getBoundingClientRect().top)");

    public async Task PruefeLangenSpaltenkopfAsync(string name)
    {
        var kopf = Bahnen.Locator(".bahn-kopf").First;
        await Assertions.Expect(kopf.GetByRole(AriaRole.Heading)).ToHaveAccessibleNameAsync(new System.Text.RegularExpressions.Regex("^" + name + "\\b"));
        var verstosse = await kopf.EvaluateAsync<string[]>("""
            kopf => [...kopf.querySelectorAll("button:not(.spaltenlage-knopf)")].filter(knopf => {
                const rect = knopf.getBoundingClientRect();
                return rect.width < 44 || rect.height < 44 || rect.right > innerWidth || rect.left < 0;
            }).map(knopf => knopf.className)
            """);
        Assert.That(await kopf.GetByRole(AriaRole.Button).CountAsync(), Is.EqualTo(2));
        Assert.That(verstosse, Is.Empty);
    }

    public async Task PruefeHandyOhneStreifenAsync()
    {
        await seite.SetViewportSizeAsync(320, 640);
        await Assertions.Expect(Bahnen.Locator(".spaltenlage-zu")).ToHaveCountAsync(0);
        await Assertions.Expect(Bahnen.Locator(".spaltenlage-knopf:visible")).ToHaveCountAsync(0);
    }

    public Task VerbreitereSichtAsync() => seite.SetViewportSizeAsync(1280, 800);

    public async Task WaehleZweiteSpalteMitTastaturAsync()
    {
        await Waehler.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Menue.GetByRole(AriaRole.Menuitem).First).ToHaveAttributeAsync("aria-current", "true");
        await seite.Keyboard.PressAsync("ArrowDown");
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Waehler).ToBeFocusedAsync();
    }

    public async Task WaehlePerTippAsync(string spalte)
    {
        await Waehler.TapAsync();
        await Menue.GetByRole(AriaRole.Menuitem).Filter(new() { HasTextString = spalte + " · " }).TapAsync();
        await Assertions.Expect(Waehler).ToBeFocusedAsync();
    }

    public async Task BlaetterePerTippAsync(bool vor)
    {
        var pfeil = Pfeil(vor);
        await pfeil.TapAsync();
    }

    public async Task PruefeUnwirksamenRandpfeilAsync(bool vor, int spalte)
    {
        var pfeil = Pfeil(vor);
        await Assertions.Expect(pfeil).ToHaveAttributeAsync("aria-disabled", "true");
        await pfeil.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(pfeil).ToBeFocusedAsync();
        await IstEingerastetAsync(spalte);
    }

    private ILocator Pfeil(bool vor)
    {
        var name = "Vorige Spalte";
        if (vor) name = "Nächste Spalte";
        return Gruppe.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
    }

    public async Task PruefeSpaltennameAlsTextAsync(string name)
    {
        await Waehler.TapAsync();
        await Assertions.Expect(Menue.GetByText(name + " · 0 Karten", new() { Exact = true })).ToBeVisibleAsync();
        await Assertions.Expect(Menue.Locator("b")).ToHaveCountAsync(0);
        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(Waehler).ToBeFocusedAsync();
    }

    public Task PruefeWaehlernameAsync(string name) =>
        Assertions.Expect(Waehler).ToHaveAccessibleNameAsync(name);

    public Task PruefeSichtbareStellungAsync(string stellung) =>
        Assertions.Expect(Waehler.Locator(".spalten-waehler-position")).ToHaveTextAsync(stellung);

    public Task KartenlinkHatFokusAsync(string titel) =>
        Assertions.Expect(Bahnen.GetByRole(AriaRole.Link).Filter(new() { HasTextString = titel })).ToBeFocusedAsync();

    public async Task PruefeAnzeigeUndAnsageAsync(string spalte, int stelle, int anzahl, string karten)
    {
        await Assertions.Expect(Waehler).ToHaveAccessibleNameAsync($"{spalte}, {stelle} von {anzahl}, {karten}");
        await Assertions.Expect(Gruppe.GetByRole(AriaRole.Status)).ToHaveTextAsync($"Spalte „{spalte}“, {stelle} von {anzahl}, {karten}");
    }

    public async Task BeobachteSpaltenansagenAsync()
    {
        await Gruppe.GetByRole(AriaRole.Status).EvaluateAsync("""
            region => {
                window.spaltenansagen = [];
                const beobachter = new MutationObserver(() => window.spaltenansagen.push(region.textContent));
                beobachter.observe(region, { childList: true });
            }
            """);
    }

    public async Task PruefeEinzelneAnsageAsync(string ansage)
    {
        await Assertions.Expect(Gruppe.GetByRole(AriaRole.Status)).ToHaveTextAsync(ansage);
        var meldungen = await seite.EvaluateAsync<string[]>("() => window.spaltenansagen");
        Assert.That(meldungen, Is.EqualTo(new[] { ansage }));
    }

    public async Task RolleUeberZweiSpaltenAsync()
    {
        await Bahnen.EvaluateAsync("reihe => reihe.scrollTo({ left: 2 * reihe.clientWidth, behavior: 'smooth' })");
        await IstEingerastetAsync(2);
    }

    public async Task TabbeZurNaechstenSpalteAsync()
    {
        await Bahnen.Locator(".bahn:first-child a.karte-link").Last.FocusAsync();
        await seite.Keyboard.PressAsync("Tab");
        await Assertions.Expect(Bahnen.Locator(".bahn").Nth(1).Locator(".plus")).ToBeFocusedAsync();
        await IstEingerastetAsync(1);
    }

    public async Task BlaettereOhneAnimationZurueckAsync()
    {
        await seite.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        var gezeichnetePosition = await Pfeil(vor: false).EvaluateAsync<int>("""
            async pfeil => {
                pfeil.click();
                await new Promise(resolve => requestAnimationFrame(resolve));
                return document.getElementById("bahnen").scrollLeft;
            }
            """);
        Assert.That(gezeichnetePosition, Is.Zero);
        await IstEingerastetAsync(0);
    }

    public async Task WaehlePerTastaturAsync(int index)
    {
        await Waehler.FocusAsync();
        await seite.Keyboard.PressAsync("Enter");
        await seite.Keyboard.PressAsync("Home");
        for (var schritt = 0; schritt < index; schritt++)
        {
            await seite.Keyboard.PressAsync("ArrowDown");
        }
        await seite.Keyboard.PressAsync("Enter");
        await Assertions.Expect(Waehler).ToBeFocusedAsync();
    }

}

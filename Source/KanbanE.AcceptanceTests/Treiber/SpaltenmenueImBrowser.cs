using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Menueausloeser
{
    Knopf,
    Rechtsklick,
    Menuetaste,
    UmschaltF10
}

internal sealed class SpaltenmenueImBrowser(IPage seite)
{
    private ILocator AlleKoepfe => seite.Locator(".bahn-kopf");
    private ILocator Menue => seite.GetByRole(AriaRole.Menu);
    private ILocator Eintraege => Menue.GetByRole(AriaRole.Menuitem);

    public async Task OeffneAsync(string spalte, Menueausloeser ausloeser)
    {
        switch (ausloeser)
        {
            case Menueausloeser.Knopf:
                await Assertions.Expect(Knopf(spalte)).ToBeVisibleAsync();
                await Knopf(spalte).ClickAsync();
                break;
            case Menueausloeser.Rechtsklick:
                await RechtsklickAsync(spalte, true);
                break;
            case Menueausloeser.Menuetaste:
                await DrueckeImKopfAsync(spalte, "ContextMenu");
                break;
            case Menueausloeser.UmschaltF10:
                await DrueckeImKopfAsync(spalte, "Shift+F10");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(ausloeser), ausloeser, null);
        }
    }

    public async Task ZeigtNurKarteHinzufuegenAsync(string spalte)
    {
        var knopf = Knopf(spalte);
        await Assertions.Expect(Menue).ToHaveCountAsync(1);
        await Assertions.Expect(knopf).ToHaveAttributeAsync("aria-haspopup", "menu");
        await Assertions.Expect(knopf).ToHaveAttributeAsync("aria-expanded", "true");
        var kontrolliertesMenue = await knopf.GetAttributeAsync("aria-controls");
        Assert.That(kontrolliertesMenue, Is.Not.Null.And.Not.Empty);
        await Assertions.Expect(Menue).ToHaveAttributeAsync("id", kontrolliertesMenue!);
        await Assertions.Expect(Eintraege).ToHaveTextAsync(["Karte hinzufügen"]);
        await Assertions.Expect(Eintraege.First).ToBeFocusedAsync();
        await Assertions.Expect(Kopf(spalte).GetByRole(AriaRole.Button).First)
            .ToHaveAccessibleNameAsync($"Neue Aufgabe in {spalte}");
    }

    public Task WaehleKarteHinzufuegenAsync() => Menue.GetByRole(AriaRole.Menuitem, new() { Name = "Karte hinzufügen", Exact = true }).ClickAsync();

    public Task ZeigtAdministratoreintraegeAsync() =>
        Assertions.Expect(Eintraege).ToHaveTextAsync(["Karte hinzufügen", "Spalte nach links", "Spalte nach rechts", "Spalten einrichten"]);

    public async Task WaehleSpaltenEinrichtenAsync(bool perTastatur, string slug)
    {
        await WaehleAsync("Spalten einrichten", perTastatur);
        await Assertions.Expect(seite).ToHaveURLAsync(new System.Text.RegularExpressions.Regex($@"#/board/{Uri.EscapeDataString(slug)}/spalten$"));
        var ueberschrift = seite.GetByRole(AriaRole.Heading, new() { Name = "Spalten", Exact = true });
        await Assertions.Expect(ueberschrift).ToBeFocusedAsync();
        await seite.GetByRole(AriaRole.Link, new() { Name = "Zurück zum Board", Exact = true }).ClickAsync();
        await Assertions.Expect(seite).ToHaveURLAsync(new System.Text.RegularExpressions.Regex($@"#/board/{Uri.EscapeDataString(slug)}$"));
    }

    public Task OrdneNachLinksAsync(bool perTastatur = false) => WaehleAsync("Spalte nach links", perTastatur);

    public Task OrdneNachRechtsAsync() => WaehleAsync("Spalte nach rechts", false);

    public async Task VersucheGesperrtenZugAsync(string richtung, string grund)
    {
        var eintrag = Eintrag($"Spalte nach {richtung}");
        await Assertions.Expect(eintrag).ToHaveAttributeAsync("aria-disabled", "true");
        await Assertions.Expect(eintrag).ToHaveAccessibleDescriptionAsync(grund);
        await Assertions.Expect(Menue.GetByText(grund, new() { Exact = true }).First).ToBeVisibleAsync();
        await eintrag.PressAsync("Enter");
        await Assertions.Expect(eintrag).ToBeFocusedAsync();
    }

    public Task SagtAnAsync(string text) => Assertions.Expect(seite.GetByRole(AriaRole.Status, new() { Name = "Board-Ansagen" })).ToHaveTextAsync(text);

    public async Task ZeigtAbschlusshinweisAsync(string text)
    {
        await Assertions.Expect(seite.GetByRole(AriaRole.Status, new() { Name = "Board-Ansagen" })).ToContainTextAsync(text);
        var hinweis = seite.Locator(".board-abschluss-hinweis");
        await Assertions.Expect(hinweis).ToHaveTextAsync(text);
        await Assertions.Expect(hinweis).ToBeVisibleAsync();
    }

    public Task MeldetFehlerAsync(string text) => Assertions.Expect(seite.GetByRole(AriaRole.Alert).Filter(new() { HasText = text })).ToBeVisibleAsync();

    public Task BoardtitelIstFokussiertAsync(string titel) =>
        Assertions.Expect(seite.GetByRole(AriaRole.Heading, new() { Name = titel, Exact = true })).ToBeFocusedAsync();

    public Task UnterdrueckeLiveWeckrufeAsync() => seite.RouteAsync("**/api/ereignisse?*", route => route.AbortAsync());

    public Task SperreSchreibenMitKonfliktAsync() =>
        seite.RouteAsync("**/spalten/*/stelle", route => route.FulfillAsync(new() { Status = 409, Json = new { fehler = "spalte.veraltet" } }));

    private ILocator Eintrag(string name) => Menue.GetByRole(AriaRole.Menuitem, new() { Name = name, Exact = true });

    private async Task WaehleAsync(string name, bool perTastatur)
    {
        var eintrag = Eintrag(name);
        await Assertions.Expect(eintrag).ToBeVisibleAsync();
        if (perTastatur)
        {
            await eintrag.PressAsync("Enter");
            return;
        }

        await eintrag.ClickAsync();
    }

    public Task IstGeschlossenAsync() => Assertions.Expect(Menue).ToHaveCountAsync(0);

    public async Task KnopfIstFokussiertAsync(string spalte)
    {
        await KnopfIstEingeklapptAsync(spalte);
        await Assertions.Expect(Knopf(spalte)).ToBeFocusedAsync();
    }

    public Task KnopfIstEingeklapptAsync(string spalte) => Assertions.Expect(Knopf(spalte)).ToHaveAttributeAsync("aria-expanded", "false");

    public Task SpaltenkopfIstFokussiertAsync(string spalte) => Assertions.Expect(Kopf(spalte).GetByRole(AriaRole.Heading)).ToBeFocusedAsync();

    public async Task KoepfeHabenNurSpaltenlageschalterAsync()
    {
        var knoepfe = AlleKoepfe.GetByRole(AriaRole.Button);
        await Assertions.Expect(knoepfe).ToHaveCountAsync(await AlleKoepfe.CountAsync());
        await Assertions.Expect(AlleKoepfe.Locator("button:not(.spaltenlage-knopf)")).ToHaveCountAsync(0);
    }

    public async Task KontextwegeOeffnenNichtsAsync(string spalte)
    {
        await RechtsklickAsync(spalte, false);
        await IstGeschlossenAsync();
        foreach (var taste in new[] { "ContextMenu", "Shift+F10" })
        {
            await Kopf(spalte).GetByRole(AriaRole.Heading).EvaluateAsync("kopf => { kopf.tabIndex = -1; kopf.focus(); }");
            await DrueckeAsync(taste);
            await IstGeschlossenAsync();
        }
    }

    public async Task DrueckeAmKnopfAsync(string spalte, string taste)
    {
        await Assertions.Expect(Knopf(spalte)).ToBeVisibleAsync();
        await Knopf(spalte).FocusAsync();
        await DrueckeAsync(taste);
    }

    public Task DrueckeAsync(string taste) => seite.Keyboard.PressAsync(taste);

    public Task KopfEnthaeltKeinFettElementAsync(string spalte) => Assertions.Expect(Kopf(spalte).Locator("b")).ToHaveCountAsync(0);

    public Task TippeDenKnopfAsync(string spalte) => Knopf(spalte).TapAsync();

    public Task SendeTouchKontextereignisAsync(string spalte) => Kopf(spalte).GetByRole(AriaRole.Heading).EvaluateAsync("""
        kopf => kopf.dispatchEvent(new PointerEvent('contextmenu', { pointerType: 'touch', bubbles: true, cancelable: true }))
        """);

    public async Task PasstInsFensterAsync(string spalte, int breite)
    {
        var menue = await MissRechteckAsync(Menue, "Menü");
        var knopf = await MissRechteckAsync(Knopf(spalte), "Menüknopf");
        var fensterbreite = await seite.EvaluateAsync<int>("document.documentElement.clientWidth");
        PruefeLage(breite, fensterbreite, menue, knopf);

        var mindestziel = await MindestzielAsync();
        PruefeZielgroesse(knopf, mindestziel, "Menüknopf");
        foreach (var eintrag in await Eintraege.AllAsync())
        {
            PruefeZielgroesse(await MissRechteckAsync(eintrag, "Menüeintrag"), mindestziel, "Menüeintrag");
        }

        var scrolltQuer = await seite.EvaluateAsync<bool>("document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(scrolltQuer, Is.False);
        await PruefeKontrastUndTreffbarkeitAsync();
    }

    private void PruefeLage(int breite, int fensterbreite, LocatorBoundingBoxResult menue, LocatorBoundingBoxResult knopf)
    {
        const int fensterrand = 8;
        var letzteLinkeKante = breite - fensterrand - menue.Width;
        Assert.That(letzteLinkeKante, Is.GreaterThanOrEqualTo(fensterrand), "Menübreite mit Rand");
        Assert.Multiple(() =>
        {
            Assert.That(fensterbreite, Is.EqualTo(breite));
            Assert.That(menue.X, Is.EqualTo(Math.Clamp(knopf.X + knopf.Width - menue.Width, fensterrand, letzteLinkeKante)).Within(1));
            Assert.That(menue.Y, Is.GreaterThanOrEqualTo(knopf.Y + knopf.Height));
            Assert.That(menue.Y + menue.Height, Is.LessThanOrEqualTo(seite.ViewportSize!.Height));
        });
    }

    private static async Task<LocatorBoundingBoxResult> MissRechteckAsync(ILocator element, string name)
    {
        var rechteck = await element.BoundingBoxAsync();
        Assert.That(rechteck, Is.Not.Null, $"{name} fehlt.");
        return rechteck!;
    }

    private async Task<int> MindestzielAsync()
    {
        const int mindestzielZeiger = 44;
        const int mindestzielTouch = 48;
        var istTouch = await seite.EvaluateAsync<bool>("matchMedia('(pointer: coarse)').matches");
        if (istTouch)
        {
            return mindestzielTouch;
        }

        return mindestzielZeiger;
    }

    private static void PruefeZielgroesse(LocatorBoundingBoxResult rechteck, int mindestziel, string name)
    {
        Assert.That(rechteck.Width, Is.GreaterThanOrEqualTo(mindestziel), $"Breite: {name}");
        Assert.That(rechteck.Height, Is.GreaterThanOrEqualTo(mindestziel), $"Höhe: {name}");
    }

    private async Task PruefeKontrastUndTreffbarkeitAsync()
    {
        const double mindestkontrast = 4.5;
        var kontrast = await new FeldkontrastImBrowser(seite).MissTextkontrastAsync(".aktionsmenue [role=menuitem]");
        Assert.That(kontrast, Has.Length.EqualTo(await Eintraege.CountAsync()));
        foreach (var messung in kontrast)
        {
            Assert.That(messung.Kontrast, Is.GreaterThanOrEqualTo(mindestkontrast));
        }

        var getroffen = await Eintraege.First.EvaluateAsync<bool>("""
            element => {
                const rect = element.getBoundingClientRect();
                return element.contains(document.elementFromPoint(rect.x + rect.width / 2, rect.y + rect.height / 2));
            }
            """);
        Assert.That(getroffen, Is.True, "Menüeintrag nicht abgeschnitten oder überdeckt");
    }

    private async Task DrueckeImKopfAsync(string spalte, string taste)
    {
        await Kopf(spalte).GetByRole(AriaRole.Button, new() { Name = $"Neue Aufgabe in {spalte}", Exact = true }).FocusAsync();
        await DrueckeAsync(taste);
    }

    private async Task RechtsklickAsync(string spalte, bool menueErwartet)
    {
        var ueberschrift = Kopf(spalte).GetByRole(AriaRole.Heading);
        await ueberschrift.EvaluateAsync("""
            kopf => document.addEventListener('contextmenu', ereignis => {
                kopf.dataset.testKontextmenue = String(ereignis.defaultPrevented);
            }, { once: true })
            """);
        await ueberschrift.ClickAsync(new() { Button = MouseButton.Right });
        await Assertions.Expect(ueberschrift).ToHaveAttributeAsync("data-test-kontextmenue", menueErwartet.ToString().ToLowerInvariant());
    }

    private ILocator Knopf(string spalte) => seite.GetByRole(AriaRole.Button, new() { Name = $"Menü der Spalte {spalte}", Exact = true });

    private ILocator Kopf(string spalte) => AlleKoepfe.Filter(new()
    {
        Has = seite.Locator(".name").Filter(new() { HasTextRegex = new("^" + System.Text.RegularExpressions.Regex.Escape(spalte) + "$") })
    });
}

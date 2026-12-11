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

        var eintrag = await MissRechteckAsync(Eintraege.First, "Menüeintrag");
        var mindestziel = await MindestzielAsync();
        PruefeZielgroesse(knopf, mindestziel, "Menüknopf");
        PruefeZielgroesse(eintrag, mindestziel, "Menüeintrag");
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
        Assert.That(kontrast, Has.Length.EqualTo(1));
        Assert.That(kontrast[0].Kontrast, Is.GreaterThanOrEqualTo(mindestkontrast));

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

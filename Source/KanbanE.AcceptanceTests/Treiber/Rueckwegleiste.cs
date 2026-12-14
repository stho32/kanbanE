using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Treiber;

public enum Rueckwegwahl
{
    Klick,
    Tippen,
    UmschaltTabVomSeitentitel,
    TabAusDerKopfzeile
}

internal sealed record Rueckweglage(double Links, double Oben, double Hoehe, double Rechts, double KopfUnten, double Fensterbreite, bool ScrolltWaagerecht);

internal sealed class Rueckwegleiste(IPage seite)
{
    public const string Name = "Zurück zum Board";
    public const string Instanzname = "Einstellungen der Instanz";

    private ILocator Leiste => seite.GetByRole(AriaRole.Navigation, new() { Name = "Rückweg", Exact = true });

    public ILocator ZumBoard => seite.GetByRole(AriaRole.Link, new() { Name = Name, Exact = true });

    public ILocator ZurInstanz => Leiste.GetByRole(AriaRole.Link, new() { Name = Instanzname, Exact = true });

    public ILocator Startseitenlinks => seite.GetByRole(AriaRole.Link, new() { Name = "Zur Startseite", Exact = true });

    public ILocator LinksZumBoard => seite.Locator("a[href='#/']:visible:not(#zum-board)");

    public ILocator Seitentitel => seite.Locator("h1:visible");

    public Task StellBreiteEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 800);

    public Task WechsleZurAdresseAsync(string hash) => seite.EvaluateAsync("hash => { window.location.hash = hash; }", hash);

    public async Task OeffneUeberKontomenueAsync(string eintrag)
    {
        if (eintrag == "Benutzer") await new Personenmaske(seite).OeffneUeberHauptmenueAsync();
        else
        {
            await seite.Locator("#kontoknopf").ClickAsync();
            await seite.GetByRole(AriaRole.Menuitem, new() { Name = eintrag, Exact = true }).ClickAsync();
        }
        await WarteBisEineSeiteOhneBoardStehtAsync();
    }

    public async Task WarteBisEineSeiteOhneBoardStehtAsync()
    {
        await Expect(seite.Locator("#board-bereich")).ToBeHiddenAsync();
        await seite.WaitForFunctionAsync("() => document.body.dataset.zustand && document.body.dataset.zustand !== 'laedt'");
    }

    // Die Seitenmenge kommt aus den bedienbaren Links des Kontomenüs und der Navigation „Instanz“, nicht aus einer festen Liste.
    public async Task<IReadOnlyList<string>> AdressenAusKontomenueUndInstanznavigationAsync()
    {
        await seite.Locator("#hauptnavigation button:visible").ClickAsync();
        var adressen = await seite.EvaluateAsync<string[]>("""
            () => {
              const ausDemKontomenue = Array.from(document.querySelectorAll("#kontomenue a[role=menuitem][href], #aktionsmenue a:not([href='#/'],[href='#/boards'])"))
                .filter(eintrag => !eintrag.hidden)
                .map(eintrag => eintrag.getAttribute("href"));
              const ausDerInstanznavigation = Array.from(document.querySelectorAll("nav[aria-label=Instanz] a[href]"))
                .map(eintrag => eintrag.getAttribute("href"));
              return Array.from(new Set(ausDemKontomenue.concat(ausDerInstanznavigation)));
            }
            """);
        await seite.Keyboard.PressAsync("Escape");
        return adressen;
    }

    public async Task WaehleZumBoardAsync(Rueckwegwahl wahl)
    {
        switch (wahl)
        {
            case Rueckwegwahl.Klick:
                await ZumBoard.ClickAsync();
                return;
            case Rueckwegwahl.Tippen:
                await ZumBoard.TapAsync();
                return;
            case Rueckwegwahl.UmschaltTabVomSeitentitel:
                await Expect(Seitentitel.First).ToBeFocusedAsync();
                await seite.Keyboard.PressAsync("Shift+Tab");
                await Expect(ZumBoard).ToBeFocusedAsync();
                await seite.Keyboard.PressAsync("Enter");
                return;
            case Rueckwegwahl.TabAusDerKopfzeile:
                await seite.Locator("#kontoknopf").FocusAsync();
                await seite.Keyboard.PressAsync("Tab");
                await Expect(ZumBoard).ToBeFocusedAsync();
                await seite.Keyboard.PressAsync("Enter");
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(wahl), wahl, "unbekannte Wahl");
        }
    }

    public Task WaehleZurInstanzAsync() => ZurInstanz.ClickAsync();

    public async Task<Rueckweglage> LageAsync()
    {
        var werte = await ZumBoard.EvaluateAsync<double[]>("""
            link => {
              const linkRect = link.getBoundingClientRect();
              const kopfRect = document.querySelector("header.kz").getBoundingClientRect();
              const leisteRect = link.closest("nav").getBoundingClientRect();
              const wurzel = document.documentElement;
              const scrolltWaagerecht = wurzel.scrollWidth > wurzel.clientWidth;
              return [linkRect.left, leisteRect.top, linkRect.height, linkRect.right, kopfRect.bottom, window.innerWidth, Number(scrolltWaagerecht)];
            }
            """);
        return new Rueckweglage(werte[0], werte[1], werte[2], werte[3], werte[4], werte[5], werte[6] > 0);
    }

    public Task FokusLiegtImBoardAsync() => Expect(seite.Locator("#board-bereich:focus-within")).ToHaveCountAsync(1);

    // Fokus sichtbar auf dem Board: das fokussierte Element liegt in der sichtbaren Board-Fläche, im Sichtbereich und unverdeckt.
    public async Task<string> SichtbarkeitDesFokusImBoardAsync()
    {
        return await seite.EvaluateAsync<string>("""
            () => {
              const flaeche = document.getElementById("board-bereich");
              const aktiv = document.activeElement;
              const name = aktiv.id || aktiv.tagName;
              if (flaeche.hidden || !flaeche.contains(aktiv)) { return "Fokus auf " + name; }
              const rect = aktiv.getBoundingClientRect();
              const mitteX = (Math.max(rect.left, 0) + Math.min(rect.right, window.innerWidth)) / 2;
              const mitteY = (Math.max(rect.top, 0) + Math.min(rect.bottom, window.innerHeight)) / 2;
              const imSichtbereich = rect.width > 0 && rect.height > 0 && rect.bottom > 0 && rect.top < window.innerHeight;
              if (!imSichtbereich) { return name + " außerhalb des Sichtbereichs"; }
              const getroffen = document.elementFromPoint(mitteX, mitteY);
              if (getroffen === null || !(aktiv === getroffen || aktiv.contains(getroffen))) { return name + " verdeckt von " + (getroffen && (getroffen.id || getroffen.tagName)); }
              return "ok";
            }
            """);
    }

    public Task AdresseEndetAufAsync(string hash) => Expect(seite).ToHaveURLAsync(new Regex(Regex.Escape(hash) + "$"));
}

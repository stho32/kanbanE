using System.Text.Json;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class HandySicht
{
    public Task StellHandyformatEinAsync(int breite) => seite.SetViewportSizeAsync(breite, 640);

    public async Task PruefeSichtzustaendeAsync(int index, string kartentitel, bool darfBearbeiten)
    {
        await PruefeSichtAsync();
        await Waehler.TapAsync();
        await Assertions.Expect(Menue.GetByRole(AriaRole.Menuitem).Nth(index)).ToHaveAttributeAsync("aria-current", "true");
        await Assertions.Expect(Menue.GetByRole(AriaRole.Menuitem).Nth(index)).ToBeFocusedAsync();
        await PruefeUndSchliesseAsync(Menue, "Spaltenwähler");
        await new Boardumschalter(seite).OeffneBoardsMitDemUmschalterAsync();
        await PruefeUndSchliesseAsync(seite.Locator("#board-popover"), "Board-Umschalter");
        var bahn = Bahnen.Locator(".bahn").Nth(index);
        if (darfBearbeiten)
        {
            await bahn.Locator(".spaltenmenue-knopf").TapAsync();
            await PruefeUndSchliesseAsync(seite.Locator("#aktionsmenue"), "Spaltenmenü");
        }

        await bahn.GetByRole(AriaRole.Link, new() { NameRegex = new(System.Text.RegularExpressions.Regex.Escape(kartentitel)) }).TapAsync();
        var fenster = seite.Locator("#aufgabe-fenster");
        await Assertions.Expect(fenster.Locator("#aufgabe-fenster-titeltext")).ToHaveTextAsync(kartentitel);
        await PruefeSichtAsync("Aufgabenfenster");
        await fenster.GetByRole(AriaRole.Button, new() { Name = "Aufgabenfenster schließen" }).TapAsync();
        await Assertions.Expect(fenster).ToBeHiddenAsync();
        if (darfBearbeiten)
        {
            var boardsicht = new Boardsicht(seite);
            await boardsicht.BeiGegriffenerKarteAsync(index, kartentitel, () => PruefeSichtAsync("laufender Zug"));
        }
    }

    private async Task PruefeUndSchliesseAsync(ILocator flaeche, string zustand)
    {
        await Assertions.Expect(flaeche).ToBeVisibleAsync();
        await PruefeSichtAsync(zustand);
        await seite.Keyboard.PressAsync("Escape");
        await Assertions.Expect(flaeche).ToBeHiddenAsync();
    }

    public async Task PruefeSichtAsync(string zustand = "Ruhe")
    {
        var messung = await VermesseSichtAsync();
        Assert.That(messung.Zielzahl, Is.GreaterThan(0), $"Keine Bedienziele in {zustand}");
        Assert.That(messung.Verstoesse, Is.Empty, $"{zustand}: {string.Join("; ", messung.Verstoesse)}");
    }

    public async Task PruefeMitMutantAsync(string mutant, string erwarteterVerstoss)
    {
        var css = await seite.EvaluateHandleAsync("""
            mutant => {
                const css = new CSSStyleSheet();
                css.replaceSync(mutant);
                document.adoptedStyleSheets = [...document.adoptedStyleSheets, css];
                return css;
            }
            """, mutant);
        try
        {
            var messung = await VermesseSichtAsync();
            Assert.That(messung.Verstoesse, Has.Some.StartsWith(erwarteterVerstoss), string.Join("; ", messung.Verstoesse));
            TestContext.Out.WriteLine($"{erwarteterVerstoss}: {string.Join("; ", messung.Verstoesse)}");
        }
        finally
        {
            await css.EvaluateAsync("css => { document.adoptedStyleSheets = document.adoptedStyleSheets.filter(stil => stil !== css); }");
            await css.DisposeAsync();
        }
    }

    private async Task<HandySichtMessung> VermesseSichtAsync()
    {
        var roh = await seite.EvaluateAsync<JsonElement>(MissVerstoesse);
        var zielzahl = roh.GetProperty("Zielzahl").GetInt32();
        var verstosse = roh.GetProperty("Verstoesse").EnumerateArray().Select(eintrag => eintrag.GetString()!).ToArray();
        return new HandySichtMessung(zielzahl, verstosse);
    }

    private sealed record HandySichtMessung(int Zielzahl, string[] Verstoesse);

    private const string MissVerstoesse = """
        () => {
            const wurzel = document.documentElement;
            const breite = wurzel.clientWidth;
            const hoehe = wurzel.clientHeight;
            const verstosse = [];
            const fremdtextHuelle = ".md-tab, pre[tabindex]";
            const reiterband = "#aufgabe-fenster .ansichten-band";
            // Jede dieser Flächen hat einen eigenen Bildlauf; das Dokument selbst darf nicht quer scrollen.
            const querErlaubt = "#bahnen, " + reiterband + ", " + fremdtextHuelle;
            // Volltext im zugänglichen Namen, im Spaltenkopf oder im Menü „Spalten“.
            const ellipseErlaubt = "#board-aktuell, .bahn-kopf-titel .name, .spalten-waehler .name";
            const gestalt = ".kz, .board-bereich .titelzeile, #spalten-waehler, .bahn, :modal";
            const zielselektor = "button,select,input:not([type=hidden]),textarea,label:has(> input:is([hidden],[type=file])),a[href]," +
                "[role=button],[role=checkbox],[role=radio],[role=menuitem],[role=menuitemradio],[role=menuitemcheckbox]," +
                "[role=tab],[role=switch],summary,[tabindex]";

            for (const flaeche of [wurzel, document.body]) {
                if (flaeche.scrollWidth > flaeche.clientWidth) {
                    verstosse.push(`Seitenüberlauf: ${flaeche.tagName} ${flaeche.scrollWidth}/${flaeche.clientWidth}`);
                }
            }

            const reihe = document.getElementById("bahnen");
            const umschalter = document.getElementById("board-umschalter");
            const umschalterbreite = umschalter.getBoundingClientRect().width;
            if (umschalterbreite > 0 && umschalterbreite < 2 * 44) {
                verstosse.push(`Kopfzeilenbudget: Umschalter nur ${umschalterbreite}px`);
            }
            const reihenRect = reihe.getBoundingClientRect();
            const bahnen = [...reihe.children];
            const zugLaeuft = reihe.classList.contains("bahnzug-laeuft");
            const volleBahnen = bahnen.filter(bahn => {
                const rect = bahn.getBoundingClientRect();
                return Math.abs(rect.left - reihenRect.left - reihe.clientLeft) < 1 &&
                    Math.abs(rect.width - reihe.clientWidth) < 1;
            });
            if (!zugLaeuft && volleBahnen.length !== 1) verstosse.push("Keine ganze Spalte im Bild");

            const modalDomElement = document.querySelector(":modal");
            // Diese Layer dürfen Hintergrundziele an ihrem Platz verdecken; ihr eigener Mittelpunkt wird trotzdem geprüft.
            const layer = [...document.querySelectorAll("#aktionsmenue, #board-popover:not([hidden]), #kontomenue:not([hidden])")];
            let zielzahl = 0;
            for (const element of document.body.querySelectorAll("*")) {
                if (!element.checkVisibility({ visibilityProperty: true }) || element.closest(".nur-screen, .zieh-karte")) continue;
                const stil = getComputedStyle(element);
                const beschreibung = element.id || element.getAttribute("class") || element.tagName;
                if (["auto", "scroll"].includes(stil.overflowX) && element.scrollWidth > element.clientWidth &&
                    !element.matches(querErlaubt)) {
                    verstosse.push(`Quer scrollender Behälter: ${beschreibung}`);
                }
                const rect = element.getBoundingClientRect();
                if (rect.height === 0 || rect.width === 0 || rect.bottom <= 0 || rect.top >= hoehe) continue;
                const bahn = element.closest(".bahn");
                if (bahn && !volleBahnen.includes(bahn)) continue;
                const listenRect = element.closest(".karten")?.getBoundingClientRect();
                if (listenRect && (rect.top >= listenRect.bottom || rect.bottom <= listenRect.top)) continue;
                const bandDomElement = element.closest(reiterband);
                if (bandDomElement && element.matches("[role=tab]")) {
                    zielzahl++;
                    pruefeReiter(element, rect, bandDomElement, verstosse);
                    continue;
                }
                if (bandDomElement && element.matches("[role=tablist]")) continue;
                if (element.closest(gestalt) && !element.closest(fremdtextHuelle)) {
                    if (rect.left < -1 || rect.right > breite + 1) verstosse.push(`Abgeschnitten: ${beschreibung}`);
                    if (element.clientWidth > 0 && element.scrollWidth > element.clientWidth + 1 &&
                        !element.matches(ellipseErlaubt) && element.childElementCount === 0) {
                        verstosse.push(`Textüberlauf: ${beschreibung}`);
                    }
                }
                if (!element.matches(zielselektor) || element.matches(querErlaubt)) continue;
                if (element.matches("[tabindex]") && element.tabIndex < 0 && !element.matches("a[href],button,[role=menuitem]")) continue;
                if (element.matches(".md a") && stil.display === "inline") continue;
                if (modalDomElement && !modalDomElement.contains(element)) continue;
                if (element.matches(".karten")) continue; // Scrollfläche für die Tastatur, kein Punktziel.
                const x = rect.left + rect.width / 2;
                const y = rect.top + rect.height / 2;
                if (listenRect && (y < listenRect.top || y >= listenRect.bottom)) continue;
                if (y < 0 || y >= hoehe) continue;
                if (layer.some(flaeche => {
                    if (flaeche.contains(element)) return false;
                    const r = flaeche.getBoundingClientRect();
                    return x >= r.left && x < r.right && y >= r.top && y < r.bottom;
                })) continue;
                zielzahl++;
                if (rect.width < 44 || rect.height < 44) {
                    verstosse.push(`Zielgröße: ${beschreibung} ${rect.width}×${rect.height}`);
                }
                if (!element.contains(document.elementFromPoint(x, y))) verstosse.push(`Überdeckt: ${beschreibung}`);
            }
            return { Zielzahl: zielzahl, Verstoesse: verstosse };

            function pruefeReiter(reiter, rect, band, verstosse) {
                const name = reiter.textContent.trim();
                if (rect.width < 48 || rect.height < 48) verstosse.push(`Zielgröße Reiter: ${name} ${rect.width}×${rect.height}`);

                const bandRect = band.getBoundingClientRect();
                const liegtGanzImBand = rect.left >= bandRect.left - 1 && rect.right <= bandRect.right + 1;
                if (!liegtGanzImBand) {
                    const istAktivOderFokussiert = reiter.getAttribute("aria-selected") === "true" || reiter === document.activeElement;
                    if (istAktivOderFokussiert) verstosse.push(`Aktiver oder fokussierter Reiter abgeschnitten: ${name}`);
                    if (!["auto", "scroll"].includes(getComputedStyle(band).overflowX)) verstosse.push(`Nicht wischbarer Reiter: ${name}`);
                    return;
                }

                const x = rect.left + rect.width / 2;
                const y = rect.top + rect.height / 2;
                if (!reiter.contains(document.elementFromPoint(x, y))) verstosse.push(`Überdeckt: ${name}`);
            }
        }
        """;
}

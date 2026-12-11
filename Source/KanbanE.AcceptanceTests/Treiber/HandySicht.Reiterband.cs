using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class HandySicht
{
    public async Task PruefeReiterbandAsync(string kartentitel)
    {
        await Bahnen.GetByRole(AriaRole.Link, new() { NameRegex = new(kartentitel) }).TapAsync();
        var band = seite.Locator("#aufgabe-fenster .ansichten-band");
        var reiter = band.GetByRole(AriaRole.Tab);
        var inhalt = band.GetByRole(AriaRole.Tab, new() { Name = "Inhalt", Exact = true });
        var verlauf = band.GetByRole(AriaRole.Tab, new() { Name = "Verlauf", Exact = true });
        await Assertions.Expect(inhalt).ToHaveAttributeAsync("aria-selected", "true");
        var verlaufIstAngeschnitten = await verlauf.EvaluateAsync<bool>("""
            reiter => {
                const band = reiter.closest(".ansichten-band").getBoundingClientRect();
                const kanten = reiter.getBoundingClientRect();
                return kanten.left < band.right && kanten.right > band.right;
            }
            """);
        Assert.That(verlaufIstAngeschnitten, Is.True, "Verlauf muss anfangs den seitlichen Bildlauf andeuten.");
        await PruefeSichtAsync("Reiterband in Ruhe");

        await PruefeReiterPerTouchAsync(band, reiter);
        await PruefeReiterPerTastaturAsync(inhalt, reiter);
        await inhalt.PressAsync("Home");
        await PruefeGewaehltUndGanzImBandAsync(inhalt);
        await PruefeMitMutantAsync(".ansichten-band{overflow-x:hidden!important}", "Nicht wischbarer Reiter: Verlauf");
        await PruefeSichtAsync("Reiterband nach Rücknahme des Mutanten");
    }

    private async Task PruefeReiterPerTouchAsync(ILocator band, ILocator reiter)
    {
        await WischeUeberAsync(band, nachLinks: true, hoeheImZiel: 24);
        var anzahl = await reiter.CountAsync();
        for (var index = anzahl - 1; index >= 0; index--)
        {
            var ziel = reiter.Nth(index);
            if (index == 0) await WischeUeberAsync(band, nachLinks: false, hoeheImZiel: 24);
            await WarteBisReiterGanzImBandAsync(ziel);
            await ziel.TapAsync();
            await PruefeGewaehltUndGanzImBandAsync(ziel);
        }
    }

    private async Task PruefeReiterPerTastaturAsync(ILocator inhalt, ILocator reiter)
    {
        await Assertions.Expect(inhalt).ToBeFocusedAsync();
        var anzahl = await reiter.CountAsync();
        for (var schritt = 1; schritt <= anzahl; schritt++)
        {
            await seite.Keyboard.PressAsync("ArrowRight");
            await PruefeGewaehltUndGanzImBandAsync(reiter.Nth(schritt % anzahl));
        }
    }

    private async Task PruefeGewaehltUndGanzImBandAsync(ILocator reiter)
    {
        await Assertions.Expect(reiter).ToHaveAttributeAsync("aria-selected", "true");
        await Assertions.Expect(reiter).ToBeFocusedAsync();
        await WarteBisReiterGanzImBandAsync(reiter);
        var seiteBleibtInIhrerBreite = await seite.EvaluateAsync<bool>("""
            () => [document.documentElement, document.body].every(flaeche => flaeche.scrollWidth <= flaeche.clientWidth)
            """);
        Assert.That(seiteBleibtInIhrerBreite, Is.True, "Dokument und Body dürfen beim Reiterwechsel nicht quer scrollen.");
    }

    private async Task WarteBisReiterGanzImBandAsync(ILocator reiter)
    {
        var kennung = await reiter.GetAttributeAsync("id");
        await seite.WaitForFunctionAsync("""
            kennung => {
                const reiter = document.getElementById(kennung);
                const band = reiter.closest(".ansichten-band").getBoundingClientRect();
                const kanten = reiter.getBoundingClientRect();
                const x = kanten.left + kanten.width / 2;
                const y = kanten.top + kanten.height / 2;
                return kanten.left >= band.left - 1 && kanten.right <= band.right + 1 &&
                    kanten.width >= 48 && kanten.height >= 48 &&
                    reiter.contains(document.elementFromPoint(x, y));
            }
            """, kennung, new() { Timeout = 3000 });
    }
}

using KanbanE.AcceptanceTests.Testsprache.Boards;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00149 F0121 B1539 (I0076): Darstellung und Tastatur — 360 px (Touch) und breit, hell und dunkel, ohne waagrechtes Scrollen, Ziele groß genug (≥ 44 px bei Touch, ≥ 24 px mit Zeiger),
// die Fokusreihenfolge durch die fünf Felder je Zeile, Schalter und Wahl per Tastatur. Der Fremdtext steht im ersten Test dieser Klasse.
public sealed partial class SpalteneinstellungenImBrowserTests
{
    [TestCase(360, false, 44)]
    [TestCase(360, true, 44)]
    [TestCase(1120, false, 24)]
    [TestCase(1120, true, 24)]
    public async Task Wenn_die_Seite_in_Breite_und_Thema_geoeffnet_wird_dann_scrollt_sie_nicht_waagrecht_und_alle_Ziele_sind_gross_genug(int breite, bool dunkel, int ziel)
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi,
            """{"wipGrenze":3,"notiz":"nur Fertiges mit einer langen Notiz, die in schmaler Breite umbrechen muss","farbe":"green","eigentuemer":"human","datumstrenner":true}""");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi", dunkel: dunkel, breite: breite);

        await mi.OeffneSpaltenUeberEinrichtenAsync();
        await Expect(mi.WipFeld("In Arbeit")).ToHaveValueAsync("3");
        await mi.FarbwahlOeffner("In Arbeit").ClickAsync();
        await Expect(mi.Farbwahl("In Arbeit")).ToHaveAttributeAsync("open", "");

        Assert.That(await mi.SeiteScrolltWaagrechtAsync(), Is.False, $"{breite} px {(dunkel ? "dunkel" : "hell")}: kein waagrechtes Scrollen");
        Assert.That(await mi.ZaehleZieleKleinerAlsAsync(ziel), Is.Empty, $"{breite} px: jedes Ziel mindestens {ziel} px");
        Assert.That(await mi.ZaehleZieleKleinerAlsAsync(5000), Is.Not.Empty, "Positivkontrolle der Messung: mit einer unerreichbaren Grenze meldet sie Ziele");
    }

    [Test]
    public async Task Wenn_die_Felder_einer_Zeile_per_Tastatur_bedient_werden_dann_folgen_sie_einander_und_Wahl_und_Schalter_schreiben()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();

        await mi.WipFeld("In Arbeit").FocusAsync();
        await mi.TabAsync();
        await Expect(mi.NotizFeld("In Arbeit")).ToBeFocusedAsync();
        await mi.TabAsync();
        await Expect(mi.FarbwahlOeffner("In Arbeit")).ToBeFocusedAsync();
        await mi.TabAsync();
        await Expect(mi.EigentuemerFeld("In Arbeit")).ToBeFocusedAsync();
        await mi.TabAsync();
        await Expect(mi.TrennerSchalter("In Arbeit")).ToBeFocusedAsync();
        await mi.UmschaltTabAsync();
        await Expect(mi.EigentuemerFeld("In Arbeit")).ToBeFocusedAsync();

        await mi.TrennerSchalter("In Arbeit").FocusAsync();
        await mi.TasteAsync("Space");
        await Expect(mi.TrennerSchalter("In Arbeit")).ToBeCheckedAsync();
        await WarteAufAsync(welt, inArbeit, "-|-|-|-|1");
        await mi.TasteAsync("Space");
        await WarteAufAsync(welt, inArbeit, "-|-|-|-|0");

        await mi.FarbwahlOeffner("In Arbeit").FocusAsync();
        await mi.TasteAsync("Enter");
        await Expect(mi.Farbwahl("In Arbeit")).ToHaveAttributeAsync("open", "");
        await mi.TasteAsync("Escape");
        await Expect(mi.Farbwahl("In Arbeit")).Not.ToHaveAttributeAsync("open", "");
        await Expect(mi.FarbwahlOeffner("In Arbeit")).ToBeFocusedAsync();

        await mi.WaehleFarbeMitTastaturAsync("In Arbeit", 1);
        await WarteAufAsync(welt, inArbeit, "-|-|yellow|-|0");
    }
}

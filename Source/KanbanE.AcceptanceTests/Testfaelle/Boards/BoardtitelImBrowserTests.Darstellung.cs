using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

public sealed partial class BoardtitelImBrowserTests
{
    [Test]
    public async Task Wenn_zwei_Titel_wie_Markup_aussehen_dann_erscheinen_beide_als_Text_mit_Adresse()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatZweiBauAsync();
        const string fremdtext = "<img src=x onerror=alert(1)>";
        await fall.GegebenMiHatUmbenanntAsync("entwicklung", fremdtext);
        await fall.GegebenMiHatUmbenanntAsync("personal", fremdtext);
        await fall.GegebenMiWarZuletztAufAsync("personal", imBrowser: false);
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");

        await seite.Boardwechsel.OeffneAsync();

        await seite.Boardwechsel.ZeigtBoardsMitAdressenAsync((fremdtext, "entwicklung"), (fremdtext, "personal"));
        await seite.Boardwechsel.KeinBildInOptionenAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Umschalter_360_Pixel_breit_ist_dann_bleiben_lange_Adressen_umgebrochen_und_kontrastreich(bool dunkel)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        var lang = new string('w', 40);
        await fall.GegebenMiHatAngelegtAsync(lang);
        await fall.GegebenMiHatUmbenanntAsync(lang, "Bau");
        await fall.GegebenMiHatUmbenanntAsync("entwicklung", "Bau");
        await fall.GegebenMiWarZuletztAufAsync(lang, imBrowser: false);
        var darstellung = new Darstellung(IstTouch: true, IstDunkel: dunkel);
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung", darstellung);
        var wechsel = seite.Boardwechsel;
        await wechsel.SetzeAnsichtAsync(new Ansicht(360, 740, true));

        await wechsel.OeffneAsync();

        await wechsel.ZeigtBoardsMitAdressenAsync(("Bau", "entwicklung"), ("Bau", lang));
        Assert.That(await wechsel.LangeAdresseBrichtOhneUeberlaufUmAsync(lang), Is.True);
        await wechsel.AdressenHabenKontrastAsync();
        await wechsel.TasteAsync("ArrowDown");
        await wechsel.AktiveOptionIstGanzSichtbarAsync(1);
        await wechsel.AdressenHabenKontrastAsync();
    }
}

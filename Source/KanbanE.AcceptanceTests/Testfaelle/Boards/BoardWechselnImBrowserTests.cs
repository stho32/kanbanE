using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardWechselnImBrowserTests
{
    // Erwartet rot bis B0177.
    [Test]
    public async Task Wenn_mi_Boards_benutzt_hat_dann_beginnt_der_Umschalter_mit_dem_juengsten()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Gentest");
        await fall.GegebenMiHatAngelegtAsync("Planung Entwicklung");
        await fall.GegebenMiWarZuletztAufAsync("entwicklung", imBrowser: false);
        await fall.GegebenMiWarZuletztAufAsync("gentest", imBrowser: false);
        await fall.GegebenMiWarZuletztAufAsync("planung-entwicklung", imBrowser: false);
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/planung-entwicklung");

        await seite.Boardwechsel.OeffneAsync();

        await seite.Boardwechsel.ZeigtBoardsAsync("Planung Entwicklung", "Gentest", "Entwicklung");
    }

    // Erwartet rot bis B0179.
    [Test]
    public async Task Wenn_mi_sucht_und_Pfeil_und_Enter_drueckt_dann_oeffnet_das_zweite_Board()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Gentest");
        await fall.GegebenMiHatAngelegtAsync("Planung Entwicklung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");

        await seite.Boardwechsel.OeffneAsync();
        await seite.Boardwechsel.SucheAsync("ent");
        await seite.Boardwechsel.ZeigtBoardsAsync("Entwicklung", "Gentest", "Planung Entwicklung");
        await seite.Boardwechsel.WaehleZweitenTrefferAsync();

        await seite.Boardsicht.AdresseEndetAufAsync("/#/board/gentest");
        await seite.Boardsicht.ZeigtTitelAsync("Gentest");
    }
}

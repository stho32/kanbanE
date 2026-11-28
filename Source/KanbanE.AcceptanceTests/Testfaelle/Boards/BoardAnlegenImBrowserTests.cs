using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
public sealed class BoardAnlegenImBrowserTests
{
    private const string OhneAdresse = "Aus diesem Titel entsteht keine Adresse — er braucht mindestens einen der Buchstaben a–z, ä, ö, ü, ß oder eine Ziffer.";
    private const string Unbestaetigt = "Das Anlegen konnte nicht bestätigt werden. Das Board kann trotzdem angelegt worden sein.";

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_mi_ueber_einen_der_Zugaenge_anlegt_dann_entsteht_das_Board_Entwicklung(bool imBrowser)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await fall.DannKannMiEinBoardAnlegenAsync(imBrowser, "Entwicklung", "entwicklung");

        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [Test]
    public async Task Wenn_Konflikt_ungueltiger_Titel_oder_Abbruch_dann_bleibt_das_Board_aktuell()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Entwicklung");
        await PruefeEntwicklungAsync(boards);

        await fall.WennMiImUmschalterAnlegtAsync(boards, "Entwicklung");
        await boards.ZeigtFehlerAsync("Es gibt schon ein Board unter der Adresse entwicklung.", "Entwicklung", true);
        await PruefeEntwicklungAsync(boards);
        await boards.BrichAbAsync(false);
        await PruefeEntwicklungAsync(boards);

        await fall.WennMiImUmschalterAnlegtAsync(boards, "!!!");
        await boards.ZeigtFehlerAsync(OhneAdresse, "!!!", true);
        await PruefeEntwicklungAsync(boards);
        await boards.BrichAbAsync(true);
        await PruefeEntwicklungAsync(boards);
        await boards.OeffneAnlegenAsync("Planung");
        await boards.PruefeTabfolgeAsync();
        await PruefeEntwicklungAsync(boards);
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_die_vergebene_Adresse_40_Zeichen_hat_dann_passt_sie_bei_320_px_ins_Fenster(bool dunkel)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        var slug = new string('a', 40);
        var angelegt = await fall.WennMiPerApiAnlegtAsync(slug);
        BoardAnlegen.DannIstDasBoardAngelegt(angelegt, slug, slug);
        await using var seite = await fall.GegebenMiImBrowserAsync(new Darstellung(true, dunkel));
        var boards = seite.Boardumschalter;
        await boards.SetzeSchmalenViewportAsync();

        await fall.WennMiImUmschalterAnlegtAsync(boards, slug);

        await boards.ZeigtFehlerAsync($"Es gibt schon ein Board unter der Adresse {slug}.", slug, true);
        Assert.That(await boards.MeldungPasstInViewportAsync(), Is.True);
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Ausgang_nicht_bestaetigt_ist_dann_aendert_erst_eine_neue_201_das_Board(bool fristablauf)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Entwicklung");
        await PruefeEntwicklungAsync(boards);

        await boards.OeffneAnlegenAsync("Planung");
        if (fristablauf)
        {
            await boards.PruefeFristUndEinmaligesSendenAsync();
        }
        else
        {
            await boards.UnterbrichNetzAsync();
            await boards.SendeAsync();
        }

        await boards.ZeigtFehlerAsync(Unbestaetigt, "Planung", false);
        await PruefeEntwicklungAsync(boards);
        await fall.DannSindBoardsGespeichertAsync(1);
        await boards.HebeAbfangenAufAsync();
        await boards.SendeAsync();
        await boards.ZeigtAktuellAsync("Planung");
        await boards.AdresseIstAsync("planung");
        await fall.DannSindBoardsGespeichertAsync(2);
    }

    [Test]
    public async Task Wenn_die_Anfrage_bestaetigt_abgelehnt_wird_dann_bleibt_das_bisherige_Board_aktuell()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Entwicklung");
        await PruefeEntwicklungAsync(boards);
        await boards.AntworteMitAblehnungAsync();

        await fall.WennMiImUmschalterAnlegtAsync(boards, "Planung");

        await boards.ZeigtFehlerAsync("Das Anlegen hat nicht geklappt. Bitte erneut versuchen.", "Planung", false);
        await PruefeEntwicklungAsync(boards);
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [Test]
    public async Task Wenn_ein_Titel_Markup_enthaelt_dann_bleibt_es_Text_und_steht_nicht_im_Protokoll()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        const string titel = "Plan <em>Prüfmarke</em>";

        await fall.DannKannMiEinBoardAnlegenAsync(true, titel, "plan-em-pruefmarke-em");

        await fall.DannSindBoardsGespeichertAsync(1);
        fall.DannStehtDerTitelNichtImProtokoll(titel);
    }

    private static async Task PruefeEntwicklungAsync(Boardumschalter boards)
    {
        await boards.ZeigtAktuellAsync("Entwicklung");
        await boards.AdresseIstAsync("entwicklung");
    }
}

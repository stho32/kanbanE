using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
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
            Assert.That(await boards.PruefeFristUndEinmaligesSendenAsync(), Is.EqualTo(1));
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

    [TestCase(Anlegeausgang.AdresseVergeben, Verlassen.Tab)]
    [TestCase(Anlegeausgang.AdresseVergeben, Verlassen.KlickDaneben)]
    [TestCase(Anlegeausgang.TitelUngueltig, Verlassen.Tab)]
    [TestCase(Anlegeausgang.Netzabbruch, Verlassen.Tab)]
    [TestCase(Anlegeausgang.Fristablauf, Verlassen.Tab)]
    [TestCase(Anlegeausgang.Fristablauf, Verlassen.KlickDaneben)]
    [TestCase(Anlegeausgang.Angelegt, Verlassen.Tab)]
    [TestCase(Anlegeausgang.Angelegt, Verlassen.KlickDaneben)]
    public async Task Wenn_das_Popover_waehrend_der_Anfrage_verlassen_wird_dann_bleibt_der_Ausgang_sichtbar_und_angesagt(
        Anlegeausgang ausgang, Verlassen weg)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Entwicklung");
        await PruefeEntwicklungAsync(boards);
        var titel = ausgang switch
        {
            Anlegeausgang.AdresseVergeben => "Entwicklung",
            Anlegeausgang.TitelUngueltig => "!!!",
            _ => "Planung"
        };
        await boards.OeffneAnlegenAsync(titel);

        await boards.SendeUndVerlasseDasPopoverAsync(weg, ausgang);

        if (ausgang == Anlegeausgang.Angelegt)
        {
            await boards.ZeigtAngelegtOhneFokusAsync("Planung");
            await boards.AdresseIstAsync("planung");
            await fall.DannSindBoardsGespeichertAsync(2);
            return;
        }

        var text = ausgang switch
        {
            Anlegeausgang.AdresseVergeben => "Es gibt schon ein Board unter der Adresse entwicklung.",
            Anlegeausgang.TitelUngueltig => OhneAdresse,
            _ => Unbestaetigt
        };
        await boards.ZeigtAusgangOhneFokusAsync(text, titel, ausgang is Anlegeausgang.Netzabbruch or Anlegeausgang.Fristablauf);
        await PruefeEntwicklungAsync(boards);
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    [TestCase(false, Anlegeausgang.AdresseVergeben)]
    [TestCase(false, Anlegeausgang.TitelUngueltig)]
    [TestCase(false, Anlegeausgang.Netzabbruch)]
    [TestCase(false, Anlegeausgang.Fristablauf)]
    [TestCase(false, Anlegeausgang.Angelegt)]
    [TestCase(true, Anlegeausgang.AdresseVergeben)]
    [TestCase(true, Anlegeausgang.TitelUngueltig)]
    [TestCase(true, Anlegeausgang.Netzabbruch)]
    [TestCase(true, Anlegeausgang.Fristablauf)]
    [TestCase(true, Anlegeausgang.Angelegt)]
    public async Task Wenn_das_Popover_ueber_den_Kontoknopf_verlassen_wird_dann_verdeckt_der_Ausgang_das_Kontomenue_nicht(
        bool superadmin, Anlegeausgang ausgang)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = superadmin ? await fall.GegebenDerSuperadminImBrowserAsync() : await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;
        await boards.SetzeSchmalenViewportAsync();
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Entwicklung");
        await PruefeEntwicklungAsync(boards);
        var titel = ausgang switch
        {
            Anlegeausgang.AdresseVergeben => "Entwicklung",
            Anlegeausgang.TitelUngueltig => "!!!",
            _ => "Planung"
        };
        await boards.OeffneAnlegenAsync(titel);

        await boards.SendeUndVerlasseDasPopoverAsync(Verlassen.Kontoknopf, ausgang);

        if (ausgang == Anlegeausgang.Angelegt)
        {
            await boards.ZeigtAngelegtOhneFokusAsync("Planung");
            await boards.AdresseIstAsync("planung");
            await boards.ZeigtAusgangUndOffenesKontomenueAsync(false);
            await fall.DannSindBoardsGespeichertAsync(2, superadmin ? 0 : 2);
            return;
        }

        var text = ausgang switch
        {
            Anlegeausgang.AdresseVergeben => "Es gibt schon ein Board unter der Adresse entwicklung.",
            Anlegeausgang.TitelUngueltig => OhneAdresse,
            _ => Unbestaetigt
        };
        await boards.ZeigtAusgangOhneFokusAsync(text, titel, ausgang is Anlegeausgang.Netzabbruch or Anlegeausgang.Fristablauf);
        await boards.ZeigtAusgangUndOffenesKontomenueAsync(true);
        await PruefeEntwicklungAsync(boards);
        await fall.DannSindBoardsGespeichertAsync(1, superadmin ? 0 : 1);
    }

    private static async Task PruefeEntwicklungAsync(Boardumschalter boards)
    {
        await boards.ZeigtAktuellAsync("Entwicklung");
        await boards.AdresseIstAsync("entwicklung");
    }
}

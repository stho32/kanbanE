using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class BoardAnlegenImBrowserTests
{
    [Test]
    public async Task Planung_aus_dem_Umschalter_meldet_Fehler_und_oeffnet_das_Board()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;
        await fall.WennMiImUmschalterAnlegtAsync(boards, "!!!");
        await boards.ZeigtFehlerAsync(OhneAdresse, "!!!", true);
        await boards.BrichAbAsync(false);
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Planung 2027");
        await boards.ZeigtAngelegtAsync("Planung 2027");
        await boards.AdresseIstAsync("planung-2027");
        await seite.Boardsicht.IstMitFertigerKopfzeileGeladenAsync();
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Planung 2027");
        await boards.ZeigtFehlerAsync("Es gibt schon ein Board unter der Adresse planung-2027.", "Planung 2027", true);
        await boards.BrichAbAsync(false);
        await fall.DannSindBoardsGespeichertAsync(1);
    }

    private const string OhneAdresse = "Aus diesem Titel entsteht keine Adresse — er braucht mindestens einen der Buchstaben a–z, ä, ö, ü, ß oder eine Ziffer.";
    private const string TitelUngueltig = "Gib einen Titel mit 1 bis 100 Zeichen ohne Steuerzeichen ein.";
    private const string Unbestaetigt = "Das Anlegen konnte nicht bestätigt werden. Das Board kann trotzdem angelegt worden sein.";

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_mi_ueber_einen_der_Zugaenge_anlegt_dann_entsteht_das_Board_Entwicklung(bool imBrowser)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await fall.DannKannMiEinBoardAnlegenAsync(imBrowser, "Entwicklung", "entwicklung");

        await fall.DannSindBoardsGespeichertAsync(1);
    }

    // R00061 US-3, K3, B0692: Fehlerpfad durch die Oberfläche (Wortlaut PO 2026-12-03).
    [Test]
    public async Task Wenn_mi_einen_Titel_mit_Richtungsumschalter_einsetzt_dann_steht_der_Fehler_am_Feld_und_Entwicklung_2_entsteht_danach()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;

        await fall.WennMiImUmschalterAnlegtAsync(boards, "A\u202EB");

        await boards.ZeigtFehlerAsync(TitelUngueltig, "A\u202EB", true);
        await Assertions.Expect(boards.Titelfeld).ToHaveAttributeAsync("aria-invalid", "true");
        await Assertions.Expect(boards.Titelfeld).ToHaveAttributeAsync("aria-describedby", "board-titel-hilfe board-fehler");
        await fall.DannSindBoardsGespeichertAsync(0);
        await boards.Titelfeld.FillAsync("Entwicklung 2");
        await boards.SendeAsync();
        await boards.ZeigtAngelegtAsync("Entwicklung 2");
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
        await seite.Boardsicht.IstMitFertigerKopfzeileGeladenAsync();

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

    // Kreuzprodukt aus den Enums: ein neuer Ausgang oder Weg ist rot, bis er hier gedeckt ist (Projektregel „Formular in einem flüchtigen Behälter“).
    public static IEnumerable<TestCaseData> AusgangMalWegMalRolle()
    {
        foreach (var superadmin in new[] { false, true })
        {
            foreach (var weg in Enum.GetValues<Verlassen>())
            {
                foreach (var ausgang in Enum.GetValues<Anlegeausgang>())
                {
                    yield return new TestCaseData(ausgang, weg, superadmin).SetArgDisplayNames(ausgang.ToString(), weg.ToString(), superadmin ? "superadmin" : "mi");
                }
            }
        }
    }

    [TestCaseSource(nameof(AusgangMalWegMalRolle))]
    public Task Wenn_das_Popover_waehrend_der_Anfrage_verlassen_wird_dann_bleibt_der_Ausgang_sichtbar_und_angesagt(
        Anlegeausgang ausgang, Verlassen weg, bool superadmin) =>
        PruefeVerlassenWaehrendDerAnfrageAsync(ausgang, weg, superadmin, TimeSpan.Zero);

    [TestCase(false)]
    [TestCase(true)]
    public Task Wenn_das_neue_Board_zwei_Sekunden_laedt_dann_bleibt_der_Fokus_ab_dem_Wechsel_sichtbar(bool superadmin) =>
        PruefeVerlassenWaehrendDerAnfrageAsync(Anlegeausgang.Angelegt, Verlassen.Tab, superadmin, TimeSpan.FromSeconds(2));

    [TestCase(Kopfziel.Board)]
    [TestCase(Kopfziel.Mehr)]
    [TestCase(Kopfziel.Rechte)]
    [TestCase(Kopfziel.Info)]
    [TestCase(Kopfziel.Konto)]
    public async Task Wenn_mi_im_Boardverlauf_zurueck_und_vor_geht_dann_bleibt_der_Fokus_im_Kopf(Kopfziel kopfziel)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Entwicklung");
        await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");
        await fall.WennMiImUmschalterAnlegtAsync(boards, "Planung");
        await seite.Boardsicht.ZeigtTitelAsync("Planung");

        await boards.SetzeTastaturfokusImKopfAsync(kopfziel);
        await boards.WechsleImVerlaufAsync(zurueck: true);
        await PruefeVerlaufszielAsync(seite, kopfziel, "Entwicklung", "entwicklung");

        await boards.SetzeTastaturfokusImKopfAsync(kopfziel);
        await boards.WechsleImVerlaufAsync(zurueck: false);
        await PruefeVerlaufszielAsync(seite, kopfziel, "Planung", "planung");
    }

    private static async Task PruefeVerlaufszielAsync(Anmeldeseite seite, Kopfziel kopfziel, string titel, string slug)
    {
        await seite.Boardumschalter.AdresseIstAsync(slug);
        await seite.Boardsicht.ZeigtTitelAsync(titel);
        await seite.Boardsicht.IstMitFertigerKopfzeileGeladenAsync();
        await seite.Boardumschalter.PruefeFokusNachVerlaufswechselAsync(kopfziel);
    }

    private static async Task PruefeVerlassenWaehrendDerAnfrageAsync(Anlegeausgang ausgang, Verlassen weg, bool superadmin, TimeSpan leseVerzoegerung)
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await using var seite = superadmin ? await fall.GegebenDerSuperadminImBrowserAsync() : await fall.GegebenMiImBrowserAsync();
        var boards = seite.Boardumschalter;

        if (weg == Verlassen.Kontoknopf)
        {
            await boards.SetzeSchmalenViewportAsync();
        }

        await fall.WennMiImUmschalterAnlegtAsync(boards, "Entwicklung");
        await PruefeEntwicklungAsync(boards);
        await seite.Boardsicht.IstMitFertigerKopfzeileGeladenAsync();
        var titel = TitelFuer(ausgang);
        await boards.OeffneAnlegenAsync(titel);

        var prueftFokusuebergabe = ausgang == Anlegeausgang.Angelegt && weg == Verlassen.Tab;
        var prueftLadephase = leseVerzoegerung > TimeSpan.Zero;
        if (prueftFokusuebergabe)
        {
            if (prueftLadephase)
            {
                await seite.Boardsicht.VerzoegereLesenUmAsync("planung", leseVerzoegerung);
            }

            await boards.SendeErfolgreichUndVerlasseMitTabAsync();
            await seite.Boardsicht.ZeigtTitelAsync(titel);
            await seite.Boardsicht.IstMitFertigerKopfzeileGeladenAsync();
            await boards.PruefeFokusNachAnlegenAsync(prueftLadephase);
        }
        else
        {
            await boards.SendeUndVerlasseDasPopoverAsync(weg, ausgang);
        }

        var eigeneRechte = superadmin ? 0 : 1;
        if (ausgang == Anlegeausgang.Angelegt)
        {
            await PruefeAngelegtAsync(fall, boards, weg, eigeneRechte);
            if (prueftLadephase)
            {
                await seite.NeuLadenAsync();
                await seite.Boardsicht.ZeigtTitelAsync(titel);
                await boards.AdresseIstAsync("planung");
            }

            return;
        }

        var neutral = ausgang is Anlegeausgang.Netzabbruch or Anlegeausgang.Fristablauf;
        if (weg == Verlassen.Escape)
        {
            // Escape wirkt nicht, solange die Anfrage läuft; nach dem Ausgang schließt es und gibt den Fokus an den Umschalter.
            await boards.ZeigtFehlerAsync(TextFuer(ausgang), titel, !neutral);
            await boards.BrichAbAsync(true);
        }
        else
        {
            await boards.ZeigtAusgangOhneFokusAsync(TextFuer(ausgang), titel, neutral);
        }

        if (weg == Verlassen.Kontoknopf)
        {
            await boards.ZeigtAusgangUndOffenesKontomenueAsync();
        }

        await PruefeEntwicklungAsync(boards);
        await fall.DannSindBoardsGespeichertAsync(1, eigeneRechte);
    }

    [Test]
    public async Task Wenn_das_Board_waehrend_der_Eingabe_nicht_geladen_werden_kann_dann_bleibt_das_Popover_mit_dem_Titel_offen()
    {
        await using var fall = await BoardAnlegen.GegebenMiOhneBoardAsync();
        await fall.WennMiPerApiAnlegtAsync("Entwicklung");
        await using var seite = await fall.GegebenMiImBrowserAsync();
        await seite.OeffneAsync("/#/irgendwo");
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await seite.Boardsicht.LasseLesenScheiternAsync("entwicklung", Ladeausfall.Serverfehler, freigabe);
        await seite.OeffneAsync("/#/board/entwicklung");
        await seite.Boardumschalter.OeffneAnlegenAsync("Planung");

        freigabe.SetResult();

        await seite.Boardsicht.IstImZustandAsync("ladefehler");
        await seite.Boardumschalter.BleibtMitTitelOffenAsync("Planung");
    }

    private static string TitelFuer(Anlegeausgang ausgang) => ausgang switch
    {
        Anlegeausgang.AdresseVergeben => "Entwicklung",
        Anlegeausgang.TitelUngueltig => "!!!",
        _ => "Planung"
    };

    private static string TextFuer(Anlegeausgang ausgang) => ausgang switch
    {
        Anlegeausgang.AdresseVergeben => "Es gibt schon ein Board unter der Adresse entwicklung.",
        Anlegeausgang.TitelUngueltig => OhneAdresse,
        _ => Unbestaetigt
    };

    private static async Task PruefeAngelegtAsync(BoardAnlegen fall, Boardumschalter boards, Verlassen weg, int eigeneRechte)
    {
        if (weg is Verlassen.Escape or Verlassen.Tab)
        {
            await boards.ZeigtAngelegtAsync("Planung");
        }
        else
        {
            await boards.ZeigtAngelegtOhneFokusAsync("Planung");
        }

        await boards.AdresseIstAsync("planung");
        if (weg == Verlassen.Kontoknopf)
        {
            await boards.ZeigtGeladenesBoardMitOffenemKontomenueAsync("Planung");
        }

        await fall.DannSindBoardsGespeichertAsync(2, eigeneRechte == 0 ? 0 : 2);
    }

    private static async Task PruefeEntwicklungAsync(Boardumschalter boards)
    {
        await boards.ZeigtAktuellAsync("Entwicklung");
        await boards.AdresseIstAsync("entwicklung");
    }
}

using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class BoardAnsehenImBrowserTests
{
    private const string BoardNichtGefunden = "Unter dieser Adresse gibt es kein Board, das du sehen kannst.";
    private const string SeiteNichtGefunden = "Diese Adresse führt zu keiner Seite.";

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Karten_in_Zu_erledigen_und_Erledigt_liegen_dann_zeigt_die_Sicht_die_erste_Seite_in_Board_Reihenfolge(bool dunkel)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenKartenAsync("entwicklung", "Zu erledigen",
            (Guid.Parse("5d26d87a-0000-4000-8000-000000000001"), 30),
            (Guid.Parse("3fe29425-0000-4000-8000-000000000002"), 10),
            (Guid.Parse("4b8b4fd5-0000-4000-8000-000000000003"), 20));
        await fall.GegebenKartenAsync("entwicklung", "In Arbeit", (Guid.Parse("7c1e0000-0000-4000-8000-000000000004"), 10));
        await fall.GegebenVieleKartenAsync("entwicklung", "Erledigt", 1234);

        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung", new Darstellung(false, dunkel));
        var sicht = seite.Boardsicht;

        await sicht.ZeigtSpaltenAsync(("Zu erledigen", "3"), ("In Arbeit", "1"), ("Erledigt", "1.234"));
        await sicht.ZeigtKartenAsync(0, "Aufgabe 3fe29425", "Aufgabe 4b8b4fd5", "Aufgabe 5d26d87a");
        Assert.That(await sicht.KartenanzahlAsync(2), Is.EqualTo(50));
        await sicht.ZeigtKeinenFussAsync(0);
        await sicht.ZeigtFussAsync(2, "50 von 1.234 angezeigt");
        foreach (var breite in new[] { 320, 375, 414, 768, 1280 })
        {
            Assert.That(await sicht.PasstOhneWaagrechtesScrollenAsync(breite), Is.True, $"{breite} px");
        }

        Assert.That(seite.Merkanfragen, Is.EqualTo(1));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_das_Board_noch_laedt_dann_nennt_der_Umschalter_Kein_Board_und_die_Flaeche_sagt_Board_wird_geladen()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/irgendwo");
        var sicht = seite.Boardsicht;
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await sicht.VerzoegereLesenAsync("entwicklung", freigabe);

        await seite.OeffneAsync("/#/board/entwicklung");

        await sicht.ZeigtLadenAsync();
        await seite.Boardumschalter.ZeigtAktuellAsync("Kein Board");
        await sicht.UmschalterIstBedienbarAsync();
        Assert.That(seite.Merkanfragen, Is.Zero);
        freigabe.SetResult();
        await sicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await seite.Boardumschalter.ZeigtAktuellAsync("Entwicklung");
        await sicht.AnsageIstLeerAsync();
    }

    [Test]
    public async Task Wenn_mi_waehrend_des_Ladens_zu_einer_unbekannten_Adresse_wechselt_dann_ist_die_Ansage_sofort_und_nach_der_alten_Antwort_leer()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/irgendwo");
        var sicht = seite.Boardsicht;
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await sicht.VerzoegereLesenAsync("entwicklung", freigabe);
        await seite.OeffneAsync("/#/board/entwicklung");
        await sicht.AnsageIstAsync("Board wird geladen …");

        await sicht.WechsleZurAdresseAsync("#/boards/entwicklung");

        await sicht.ZeigtHinweisAsync("seite-nicht-gefunden", "Seite nicht gefunden", SeiteNichtGefunden, true);
        await sicht.AnsageIstLeerAsync();
        await sicht.GibLesenFreiAsync("entwicklung", freigabe);
        await sicht.AnsageIstLeerAsync();
        await sicht.ZeigtHinweisAsync("seite-nicht-gefunden", "Seite nicht gefunden", SeiteNichtGefunden, true);
        Assert.That(seite.Merkanfragen, Is.Zero);
    }

    [Test]
    public async Task Wenn_mi_waehrend_des_Ladens_zu_einem_anderen_Board_wechselt_dann_gehoert_die_Ansage_dem_neuen_Laden()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/irgendwo");
        var sicht = seite.Boardsicht;
        var alt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var neu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await sicht.VerzoegereLesenAsync("entwicklung", alt);
        await sicht.VerzoegereLesenAsync("planung", neu);
        await seite.OeffneAsync("/#/board/entwicklung");
        await sicht.AnsageIstAsync("Board wird geladen …");

        await sicht.WechsleZurAdresseAsync("#/board/planung");
        await sicht.GibLesenFreiAsync("entwicklung", alt);

        await sicht.ZeigtLadenAsync();
        await sicht.AnsageIstAsync("Board wird geladen …");
        neu.SetResult();
        await sicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await seite.Boardumschalter.ZeigtAktuellAsync("Planung");
        await sicht.AnsageIstLeerAsync();
    }

    [Test]
    public async Task Wenn_mi_ein_fehlendes_und_jb_ein_fremdes_Board_oeffnet_dann_steht_Board_nicht_gefunden_und_die_Adresse_bleibt()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();

        await using (var mi = await fall.WennMiImBrowserOeffnetAsync("/#/board/gibtsnicht"))
        {
            await PruefeMeldungAsync(mi, "/#/board/gibtsnicht", "board-nicht-gefunden", "Board nicht gefunden", BoardNichtGefunden);
        }

        await using var jb = await fall.WennJbImBrowserOeffnetAsync("/#/board/entwicklung");
        await PruefeMeldungAsync(jb, "/#/board/entwicklung", "board-nicht-gefunden", "Board nicht gefunden", BoardNichtGefunden);
        Assert.That(await fall.NutzungenAsync(BoardAnsehen.Jb), Is.Zero);
        Assert.That(jb.Merkanfragen, Is.Zero);
    }

    [TestCase("/#/boards/entwicklung")]
    [TestCase("/#/irgendwo")]
    public async Task Wenn_mi_eine_unbekannte_Adresse_oeffnet_dann_steht_Seite_nicht_gefunden_und_die_Adresse_bleibt(string adresse)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync(adresse);

        await PruefeMeldungAsync(seite, adresse, "seite-nicht-gefunden", "Seite nicht gefunden", SeiteNichtGefunden);
        Assert.That(seite.Merkanfragen, Is.Zero);
    }

    [Test]
    public async Task Wenn_mi_auf_einer_Meldungsseite_Zur_Startseite_waehlt_dann_oeffnet_das_zuletzt_benutzte_Board()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiWarZuletztAufAsync("entwicklung", imBrowser: false);
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/gibtsnicht");
        await seite.Boardsicht.IstImZustandAsync("board-nicht-gefunden");

        await seite.Boardsicht.ZurStartseiteAsync();

        await BoardAnsehen.PruefeImBrowserAsync(seite, "entwicklung", "Entwicklung");
        await seite.ZurueckAsync();
        await seite.Boardsicht.AdresseEndetAufAsync("/#/board/gibtsnicht");
        await seite.Boardsicht.IstImZustandAsync("board-nicht-gefunden");
    }

    [TestCase(Ladeausfall.Serverfehler)]
    [TestCase(Ladeausfall.KeineAntwort)]
    public async Task Wenn_das_Lesen_verzoegert_scheitert_dann_steht_der_Ladefehler_und_Erneut_versuchen_zeigt_das_Board(Ladeausfall ausfall)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/irgendwo");
        var sicht = seite.Boardsicht;
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await sicht.LasseLesenScheiternAsync("entwicklung", ausfall, freigabe);

        await seite.OeffneAsync("/#/board/entwicklung");
        await sicht.ZeigtLadenAsync();
        freigabe.SetResult();

        await sicht.ZeigtLadefehlerAsync();
        await sicht.AdresseEndetAufAsync("/#/board/entwicklung");
        await seite.Boardumschalter.ZeigtAktuellAsync("Kein Board");
        Assert.That(seite.Merkanfragen, Is.Zero);
        await sicht.HebeAbfangenAufAsync();
        await sicht.VersucheErneutAsync();

        await sicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
        await sicht.UeberschriftIstFokussiertAsync("Entwicklung");
        await sicht.KeineSichtbareMeldungAsync();
        await seite.WarteAufMerkanfragenAsync(1);
    }

    [TestCase(Ladeausfall.Serverfehler)]
    [TestCase(Ladeausfall.KeineAntwort)]
    public async Task Wenn_das_Merken_scheitert_dann_bleibt_das_Board_ohne_Meldung(Ladeausfall ausfall)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/irgendwo");
        var sicht = seite.Boardsicht;
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await sicht.LasseMerkenScheiternAsync(ausfall, angekommen, freigabe);
        if (ausfall == Ladeausfall.KeineAntwort)
        {
            await sicht.FriereDieUhrEinAsync();
        }

        try
        {
            await seite.OeffneAsync("/#/board/entwicklung");
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await sicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));

            await sicht.LasseDasMerkenAusgehenAsync(ausfall, freigabe);
            await sicht.WarteBisDieSeiteDenAusgangVerarbeitetHatAsync();

            await sicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
            await sicht.KeineSichtbareMeldungAsync();
            await seite.Boardumschalter.ZeigtAktuellAsync("Entwicklung");
            Assert.That(await fall.NutzungenAsync("mi"), Is.Zero);
            Assert.That(seite.Merkanfragen, Is.EqualTo(1));
        }
        finally
        {
            freigabe.TrySetResult();
            if (ausfall == Ladeausfall.KeineAntwort)
            {
                await sicht.TaueDieUhrAufAsync();
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_nacheinander_Planung_und_Entwicklung_sieht_dann_oeffnet_die_Neuanmeldung_Entwicklung(bool planungWirdSpaeterVerarbeitet)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/irgendwo");
        var sicht = seite.Boardsicht;
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (planungWirdSpaeterVerarbeitet)
        {
            await sicht.HalteMerkenAnAsync("planung", freigabe);
        }

        await seite.OeffneAsync("/#/board/planung");
        await sicht.ZeigtTitelAsync("Planung");
        await seite.OeffneAsync("/#/board/entwicklung");
        await BoardAnsehen.PruefeImBrowserAsync(seite, "entwicklung", "Entwicklung");
        freigabe.TrySetResult();
        await fall.WarteAufNutzungenAsync("mi", 2);
        await seite.MeldeAbAsync();

        await using var neu = await fall.WennMiImBrowserOeffnetAsync("/#/");

        await BoardAnsehen.PruefeImBrowserAsync(neu, "entwicklung", "Entwicklung");
    }

    [Test]
    public async Task Wenn_mi_abmeldet_waehrend_das_Merken_des_vorigen_Boards_noch_wartet_dann_oeffnet_die_Neuanmeldung_das_zuletzt_gesehene_Board()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/irgendwo");
        var sicht = seite.Boardsicht;
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await sicht.HalteMerkenAnAsync("planung", freigabe);
        await seite.OeffneAsync("/#/board/planung");
        await sicht.ZeigtTitelAsync("Planung");
        await seite.OeffneAsync("/#/board/entwicklung");
        await BoardAnsehen.PruefeImBrowserAsync(seite, "entwicklung", "Entwicklung");

        await seite.KlickeAbmeldenAsync();
        freigabe.TrySetResult();
        await seite.WarteAufAbgemeldetAsync();
        await fall.WarteAufNutzungenAsync("mi", 2);

        await using var neu = await fall.WennMiImBrowserOeffnetAsync("/#/");
        await BoardAnsehen.PruefeImBrowserAsync(neu, "entwicklung", "Entwicklung");
    }

    [Test]
    public async Task Wenn_mi_ohne_Board_sich_an_der_Startadresse_anmeldet_dann_nennt_der_Umschalter_Kein_Board_und_nichts_wird_gemerkt()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/");
        var sicht = seite.Boardsicht;

        await sicht.ZeigtHinweisAsync("kein-board", "Noch kein Board", "Über den Board-Umschalter oben legst du ein Board an.", false);
        await seite.Boardumschalter.ZeigtAktuellAsync("Kein Board");
        Assert.That(seite.Adresse, Does.Not.Contain("#/board"));
        await seite.NeuLadenAsync();
        await sicht.IstImZustandAsync("kein-board");
        Assert.That(seite.Merkanfragen, Is.Zero);
        Assert.That(await fall.NutzungenAsync("mi"), Is.Zero);
    }

    [Test]
    public async Task Wenn_ein_Board_angezeigt_wird_dann_sagt_das_Popover_beim_ersten_Oeffnen_nicht_Noch_kein_Board()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        await BoardAnsehen.PruefeImBrowserAsync(seite, "entwicklung", "Entwicklung");
        await fall.WarteAufNutzungenAsync("mi", 1);

        await seite.Boardsicht.OeffnetDasPopoverMitNochKeinBoardAsync(false);
        await seite.Boardsicht.OeffnetDasPopoverMitNochKeinBoardAsync(false);
    }

    [Test]
    public async Task Wenn_kein_Board_angezeigt_wird_dann_sagt_das_Popover_Noch_kein_Board()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/");
        await seite.Boardsicht.IstImZustandAsync("kein-board");

        await seite.Boardsicht.OeffnetDasPopoverMitNochKeinBoardAsync(true);
    }

    [Test]
    public async Task Wenn_unter_der_Adresse_kein_Board_ist_und_mi_es_anlegt_dann_ersetzt_die_Sicht_die_Meldung_durch_das_Board()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        await seite.Boardsicht.IstImZustandAsync("board-nicht-gefunden");

        await seite.Boardumschalter.OeffneAnlegenAsync("Entwicklung");
        await seite.Boardumschalter.SendeAsync();

        await BoardAnsehen.PruefeImBrowserAsync(seite, "entwicklung", "Entwicklung");
    }

    [Test]
    public async Task Wenn_mi_im_Umschalter_ein_Board_anlegt_dann_oeffnet_die_Sicht_es_und_merkt_es_einmal()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/");
        await seite.Boardsicht.IstImZustandAsync("kein-board");

        await seite.Boardumschalter.OeffneAnlegenAsync("Entwicklung");
        await seite.Boardumschalter.SendeAsync();

        await BoardAnsehen.PruefeImBrowserAsync(seite, "entwicklung", "Entwicklung");
        await seite.WarteAufMerkanfragenAsync(1);
        Assert.That(await fall.NutzungenAsync("mi"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Sicht_wechselt_dann_nennt_der_Seitentitel_die_Anwendung_und_die_Ansicht()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var sicht = seite.Boardsicht;
        await sicht.ZeigtTitelAsync("Entwicklung");
        await sicht.SeitentitelIstAsync("kanbanE – Entwicklung");
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await sicht.VerzoegereLesenAsync("planung", freigabe);

        await sicht.WechsleZurAdresseAsync("#/board/planung");
        await sicht.IstImZustandAsync("laedt");
        await sicht.SeitentitelIstAsync("kanbanE");
        freigabe.SetResult();
        await sicht.ZeigtTitelAsync("Planung");
        await sicht.SeitentitelIstAsync("kanbanE – Planung");
        await sicht.WechsleZurAdresseAsync("#/boards/entwicklung");
        await sicht.ZeigtHinweisAsync("seite-nicht-gefunden", "Seite nicht gefunden", SeiteNichtGefunden, true);
        await sicht.SeitentitelIstAsync("kanbanE – Seite nicht gefunden");
        await sicht.WechsleZurAdresseAsync("#/board/gibtsnicht");
        await sicht.ZeigtHinweisAsync("board-nicht-gefunden", "Board nicht gefunden", BoardNichtGefunden, true);
        await sicht.SeitentitelIstAsync("kanbanE – Board nicht gefunden");
    }

    [Test]
    public async Task Wenn_mi_noch_kein_Board_hat_dann_heisst_die_Startseite_wie_die_Anwendung()
    {
        await using var fall = await BoardAnsehen.GegebenMiUndJbAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/");

        await seite.Boardsicht.ZeigtHinweisAsync("kein-board", "Noch kein Board", "Über den Board-Umschalter oben legst du ein Board an.", false);

        await seite.Boardsicht.SeitentitelIstAsync("kanbanE");
    }

    [TestCase("#/board/planung", "Planung", false)]
    [TestCase("#/board/planung", "Planung", true)]
    [TestCase("#/boards/planung", "Seite nicht gefunden", false)]
    [TestCase("#/board/gibtsnicht", "Board nicht gefunden", false)]
    public async Task Wenn_die_Adresse_aus_einer_Kartenliste_heraus_wechselt_dann_steht_der_Fokus_auf_der_neuen_Ueberschrift(
        string hash, string ueberschrift, bool verzoegert)
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var sicht = seite.Boardsicht;
        await sicht.ZeigtTitelAsync("Entwicklung");
        await sicht.FokussiereDieKartenlisteAsync(1);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (verzoegert)
        {
            await sicht.VerzoegereLesenAsync("planung", freigabe);
        }

        await sicht.WechsleZurAdresseAsync(hash);
        if (verzoegert)
        {
            await sicht.IstImZustandAsync("laedt");
            freigabe.SetResult();
        }

        await sicht.UeberschriftIstFokussiertAsync(ueberschrift);
    }

    [Test]
    public async Task Wenn_mi_im_Umschalter_tippt_waehrend_die_Adresse_wechselt_dann_bleibt_der_Fokus_im_Popover()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await fall.GegebenMiHatAngelegtAsync("Planung");
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        var sicht = seite.Boardsicht;
        await sicht.ZeigtTitelAsync("Entwicklung");
        await seite.Boardumschalter.OeffneAnlegenAsync("Betrieb");

        await sicht.WechsleZurAdresseAsync("#/board/planung");
        await sicht.ZeigtTitelAsync("Planung");

        await seite.Boardumschalter.TitelIstFokussiertAsync();
    }

    [Test]
    public async Task Wenn_die_Seite_Ansagen_macht_dann_hat_die_Statusregion_der_Boards_einen_Namen()
    {
        await using var fall = await BoardAnsehen.GegebenMiHatEntwicklungAngelegtAsync();
        await using var seite = await fall.WennMiImBrowserOeffnetAsync("/#/board/entwicklung");
        await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");

        await seite.Boardsicht.AnsageRegionHatNamenAsync("Board-Ansagen");
    }

    private static async Task PruefeMeldungAsync(Anmeldeseite seite, string adresse, string zustand, string ueberschrift, string satz)
    {
        var sicht = seite.Boardsicht;
        var mitLink = zustand != "kein-board";
        await sicht.ZeigtHinweisAsync(zustand, ueberschrift, satz, mitLink);
        await sicht.AdresseEndetAufAsync(adresse);
        await seite.Boardumschalter.ZeigtAktuellAsync("Kein Board");
        await sicht.UmschalterIstBedienbarAsync();
        Assert.That(await sicht.PasstOhneWaagrechtesScrollenAsync(320), Is.True);
        await seite.NeuLadenAsync();
        await sicht.ZeigtHinweisAsync(zustand, ueberschrift, satz, mitLink);
        await sicht.AdresseEndetAufAsync(adresse);
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }
}

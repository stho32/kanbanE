using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KarteZiehenTests
{
    [Test]
    public async Task Wenn_zwei_Zuege_vor_der_ersten_Antwort_erfolgen_dann_bleibt_der_zweite_Stand()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenKarteInSpalteAsync("Zweite", "In Arbeit");
        await board.GegebenKarteInSpalteAsync("Erste", "In Arbeit");
        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync();

        await seite.Boardsicht.ZieheZweimalVorDerErstenAntwortAsync(titel);

        Assert.That((await board.KartenAsync("Erledigt")).Select(karte => karte.Titel), Is.EqualTo(new[] { titel }));
        Assert.That(await board.KartenAsync("Zu erledigen"), Is.Empty);
        Assert.That((await board.BestandAsync())[4], Is.EqualTo(vorher[4] + 2));
    }

    public static IEnumerable<TestCaseData> ZweiZuegeUeberEineAntwort() =>
        from antwort in Enum.GetValues<Erstantwort>()
        from eingabe in Enum.GetValues<Zieheingabe>()
        from stand in Enum.GetValues<Zugstand>()
        from ziel in Enum.GetValues<Zugziel>()
        where eingabe == Zieheingabe.Maus || ziel == Zugziel.InArbeit
        select new TestCaseData(antwort, eingabe, stand, ziel);

    // Bei 360 px steht „Erledigt“ nicht im Bild, deshalb zielt Touch nur auf „In Arbeit“.
    [TestCaseSource(nameof(ZweiZuegeUeberEineAntwort))]
    public async Task Wenn_die_Antwort_auf_den_ersten_Zug_waehrend_der_zweiten_Geste_eintrifft_dann_bleibt_die_Geste_und_beide_Zuege_gehen_hinaus(
        Erstantwort antwort, Zieheingabe eingabe, Zugstand stand, Zugziel ziel)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenKarteInSpalteAsync("Zweite", "In Arbeit");
        await board.GegebenKarteInSpalteAsync("Erste", "In Arbeit");
        await board.GegebenKarteInSpalteAsync("Passwort prüfen", "Zu erledigen");
        await board.GegebenKarteInSpalteAsync("Login reparieren", "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(eingabe == Zieheingabe.Touch, false));

        await seite.Boardsicht.ZieheZweiKartenUeberDieErsteAntwortAsync(antwort, eingabe, stand, ziel, "Login reparieren", "Passwort prüfen");

        var ersteLiegtInArbeit = antwort == Erstantwort.Bestaetigt;
        var inArbeit = new List<string> { "Erste", "Zweite" };
        var zuErledigen = new List<string>();
        var erledigt = new List<string>();
        if (ersteLiegtInArbeit)
        {
            inArbeit.Insert(1, "Login reparieren");
        }
        else
        {
            zuErledigen.Add("Login reparieren");
        }

        if (ziel == Zugziel.InArbeit)
        {
            inArbeit.Insert(0, "Passwort prüfen");
        }
        else
        {
            erledigt.Add("Passwort prüfen");
        }

        Assert.That((await board.KartenAsync("In Arbeit")).Select(karte => karte.Titel), Is.EqualTo(inArbeit));
        Assert.That((await board.KartenAsync("Zu erledigen")).Select(karte => karte.Titel), Is.EqualTo(zuErledigen));
        Assert.That((await board.KartenAsync("Erledigt")).Select(karte => karte.Titel), Is.EqualTo(erledigt));
        var spaltenwechsel = vorher[4] + 1;
        if (ersteLiegtInArbeit)
        {
            spaltenwechsel += 1;
        }

        Assert.That((await board.BestandAsync())[4], Is.EqualTo(spaltenwechsel), "die Historie zeigt je gespeichertem Zug einen Wechsel");
    }

    public static IEnumerable<TestCaseData> ZuegeUnterFehlerantworten() =>
        from antwort in Enum.GetValues<Fehlerantwort>()
        from eingabe in Enum.GetValues<Zieheingabe>()
        from haltepunkt in Enum.GetValues<Haltepunkt>()
        from ende in Enum.GetValues<Zugende>()
        where haltepunkt == Haltepunkt.LueckeInDerZielspalte || ende == Zugende.Ablegen
        select new TestCaseData(antwort, eingabe, haltepunkt, ende);

    // Gehaltene Karte, Fehlerantwort auf den ersten Zug, Loslassen ohne weitere Zeigerbewegung: Die Ablagestelle ist die, über der der Zeiger
    // lag; die Meldung darf sie nicht verschieben. Mit „Quellspalte“ zeichnet die Antwort die Spalte der gegriffenen Karte neu: Die
    // gegriffene Karte zählt dann auch nach dem Neuzeichnen nicht als Nachbar.
    [TestCaseSource(nameof(ZuegeUnterFehlerantworten))]
    public async Task Wenn_die_Fehlerantwort_auf_den_ersten_Zug_eintrifft_waehrend_eine_zweite_Karte_gehalten_wird_dann_gilt_die_Stelle_unter_dem_Zeiger(
        Fehlerantwort antwort, Zieheingabe eingabe, Haltepunkt haltepunkt, Zugende ende)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        foreach (var karte in new[] { "Beta", "Alpha" })
        {
            await board.GegebenKarteInSpalteAsync(karte, "In Arbeit");
        }

        foreach (var karte in new[] { "Delta", "Gamma" })
        {
            await board.GegebenKarteInSpalteAsync(karte, "Erledigt");
        }

        await board.GegebenKarteInSpalteAsync("Erste", "Zu erledigen");
        await board.GegebenKarteInSpalteAsync("Zweite", "Zu erledigen");
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(eingabe == Zieheingabe.Touch, false));

        await seite.Boardsicht.ZieheWaehrendDerFehlerantwortOhneNeuMessungAsync(antwort, eingabe, haltepunkt, ende, "Erste", "Zweite");

        var zuErledigen = new List<string> { "Zweite", "Erste" };
        var inArbeit = new List<string> { "Alpha", "Beta" };
        var erledigt = new List<string> { "Gamma", "Delta" };
        if (ende == Zugende.Ablegen)
        {
            var zielspalte = erledigt;
            if (eingabe == Zieheingabe.Touch)
            {
                zielspalte = inArbeit;
            }

            if (haltepunkt == Haltepunkt.LueckeInDerZielspalte)
            {
                zuErledigen = ["Erste"];
                zielspalte.Insert(1, "Zweite");
            }
            else
            {
                zuErledigen = ["Erste", "Zweite"];
            }
        }

        Assert.That((await board.KartenAsync("Zu erledigen")).Select(karte => karte.Titel), Is.EqualTo(zuErledigen));
        Assert.That((await board.KartenAsync("In Arbeit")).Select(karte => karte.Titel), Is.EqualTo(inArbeit));
        Assert.That((await board.KartenAsync("Erledigt")).Select(karte => karte.Titel), Is.EqualTo(erledigt));
    }

    [Test]
    public async Task Wenn_die_Seite_nach_dem_Ablegen_neu_laedt_waehrend_die_Antwort_aussteht_dann_kommt_der_Zug_beim_Server_an()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenKarteInSpalteAsync("Zweite", "In Arbeit");
        await board.GegebenKarteInSpalteAsync("Erste", "In Arbeit");
        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync();

        await seite.Boardsicht.LegeAbUndLadeNeuWaehrendDieAntwortAussteht(titel);

        await board.WartetBisKartenInSpalteStehenAsync("In Arbeit", "Erste", titel, "Zweite");
    }

    [Test]
    public async Task Wenn_eine_Karte_gegriffen_und_ueber_Stellen_gehalten_wird_dann_nennt_die_Ansage_Karte_und_Einfuegestelle_wortgleich()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        foreach (var andereKarte in new[] { "Server warten", "Bericht schreiben", "Anmeldung prüfen" })
        {
            await board.GegebenKarteInSpalteAsync(andereKarte, "In Arbeit");
        }

        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(true, false));

        await seite.Boardsicht.PruefeAnsagenBeimZiehenAsync(titel);

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
    }

    [TestCase(Zieheingabe.Maus, 1280)]
    [TestCase(Zieheingabe.Touch, 360)]
    [TestCase(Zieheingabe.Touch, 320)]
    public async Task Wenn_die_Karte_mittig_ueber_der_Luecke_gehalten_wird_dann_bleiben_Linie_und_Endmarken_der_Einfuegemarke_sichtbar(
        Zieheingabe eingabe, int breite)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        string[] vonObenNachUnten = ["Obere Karte", "Mittlere Karte", "Untere Karte"];
        foreach (var titel in vonObenNachUnten.Reverse())
        {
            await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        }

        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(eingabe == Zieheingabe.Touch, false));

        var oben = await seite.Boardsicht.LiesDenObersteTrefferAnDerEinfuegemarkeAsync(eingabe, breite, vonObenNachUnten);

        Assert.That(oben, Is.EqualTo(Enumerable.Repeat("zieh-einfuegemarke", 7)),
            "Linie (Mitte, Viertel, Ende) und beide Endquadrate liegen über der Kartenkopie");
    }

    [TestCase(320, true)]
    [TestCase(360, true)]
    [TestCase(360, false)]
    public async Task Wenn_eine_Karte_gegriffen_wird_dann_erreichen_Nummer_und_Titel_der_Kartenkopie_4_5_zu_1(int breite, bool dunkel)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(true, dunkel));

        var kontraste = await seite.Boardsicht.LiesDenKontrastDerGezogenenKarteAsync(breite, titel);

        Assert.That(kontraste[0], Is.GreaterThanOrEqualTo(4.5), "Kartennummer (12 px)");
        Assert.That(kontraste[1], Is.GreaterThanOrEqualTo(4.5), "Titel");
    }

    [TestCase(320)]
    [TestCase(360)]
    public async Task Wenn_Touch_die_Karte_in_der_Nachbarspalte_ablegt_dann_liegt_der_Fokus_im_Ausschnitt_und_Pfeil_abwaerts_scrollt_dort(int breite)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(true, false));

        await seite.Boardsicht.ZieheNachInArbeitUndDrueckePfeilAbwaertsAsync(breite, titel);

        Assert.That((await board.KartenAsync("In Arbeit")).Select(karte => karte.Titel), Is.EqualTo(new[] { titel }));
    }

    [Test]
    public async Task Wenn_Touch_vor_Ablauf_der_Haltefrist_wischt_dann_scrollt_die_Spalte_ohne_Zug()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        for (var i = 0; i < 9; i++)
        {
            await board.GegebenKarteInSpalteAsync("Testkarte " + i, "Zu erledigen");
        }

        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(true, false));
        await seite.Boardsicht.WischeVorDerHaltefristAsync(titel);

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        Assert.That((await board.KartenAsync("Zu erledigen"))[0].Titel, Is.EqualTo(titel));
    }

    [Test]
    public async Task Wenn_Touch_am_rechten_Rand_haelt_dann_wird_die_letzte_Spalte_erreichbar()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(true, false));

        await seite.Boardsicht.ZieheAmRechtenRandBisErledigtAsync(titel);

        Assert.That((await board.KartenAsync("Erledigt")).Select(karte => karte.Titel), Is.EqualTo(new[] { titel }));
    }

    [Test]
    public async Task Wenn_die_Maus_am_unteren_Rand_haelt_dann_wird_Platz_50_erreichbar()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        for (var i = 0; i < 49; i++)
        {
            await board.GegebenKarteInSpalteAsync("Testkarte " + i, "Zu erledigen");
        }

        const string titel = "Login reparieren";
        await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await seite.Boardsicht.ZieheAmUnterenRandBisAnsEndeAsync(titel);

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        Assert.That((await board.KartenAsync("Zu erledigen"))[49].Titel, Is.EqualTo(titel));
    }

    public static IEnumerable<TestCaseData> Zuege() =>
        from ausgang in Enum.GetValues<Bewegungsausgang>()
        from abbruch in Enum.GetValues<Ziehabbruch>()
        from eingabe in Enum.GetValues<Zieheingabe>()
        select new TestCaseData(ausgang, abbruch, eingabe);

    [TestCaseSource(nameof(Zuege))]
    public async Task Wenn_mi_zieht_dann_entscheidet_der_Ausgang_ueber_Bestaetigung_oder_Rueckkehr(
        Bewegungsausgang ausgang, Ziehabbruch abbruch, Zieheingabe eingabe)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string titel = "<b>x</b>";
        const string ziel = "In Arbeit";
        foreach (var andereKarte in new[] { "Server warten", "Bericht schreiben", "Anmeldung prüfen" })
        {
            await board.GegebenKarteInSpalteAsync(andereKarte, ziel);
        }

        var karte = await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        var spalte = await board.SpalteAsync(AufgabeAnlegen.Board, ziel);
        if (ausgang == Bewegungsausgang.Bleibt)
        {
            await board.WennMiKarteAnPlatzLegtAsync(karte, titel, 2, false);
        }

        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(eingabe == Zieheingabe.Touch, false));
        await seite.Boardsicht.PruefeZugAsync(ausgang, abbruch, eingabe, titel, spalte);

        var hatGespeichert = ausgang == Bewegungsausgang.Bestaetigt && abbruch == Ziehabbruch.Keiner;
        if (hatGespeichert)
        {
            vorher[4] += 1;
        }

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        var sollInArbeitSein = hatGespeichert || ausgang == Bewegungsausgang.Bleibt;
        if (sollInArbeitSein)
        {
            Assert.That((await board.KartenAsync(ziel))[1].Titel, Is.EqualTo(titel));
        }
        else
        {
            Assert.That((await board.KartenAsync("Zu erledigen")).Select(karte => karte.Titel), Is.EqualTo(new[] { titel }));
        }
    }
}

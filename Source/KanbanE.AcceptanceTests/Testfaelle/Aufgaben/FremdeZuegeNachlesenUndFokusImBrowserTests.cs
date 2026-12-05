using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit zu I0070 F0023–F0025 nach dem Code-Review (M1–M5) und dem UX-Review (Fokus sichtbar): je Spalte höchstens eine offene Lesung,
// Signale zeichnen nie vor dem Zugende oder in einer fremden Sicht, ein später Fokus-Nachzug stiehlt keinen Fokus, genaue Lesezähler
// je Einzelmeldung und der Fokus einer fremd bewegten Karte kommt im Bild an.
// Testwelt aus R00042: Entwicklung mit „Rechnung prüfen“ in „Zu erledigen“ und „Login reparieren“ in „In Arbeit“; „Personal“ gehört ka.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class FremdeZuegeNachlesenUndFokusImBrowserTests
{
    private const string FehlerAufZuErledigen = "Die Spalte „Zu erledigen“ konnte nicht neu geladen werden.";

    // M1: Anlage und Meldung derselben Spalte lesen nie gleichzeitig; wer währenddessen wünscht, bekommt nach dem Ende eine weitere Lesung.
    [TestCase(true)]
    [TestCase(false)]
    [CancelAfter(180_000)]
    public async Task M1_Wenn_eigene_Anlage_und_Strommeldung_derselben_Spalte_zusammentreffen_dann_ist_hoechstens_eine_Lesung_offen(bool meldungZuerst)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserOhneStromAsync();
        await mi.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "1"), ("In Arbeit", "1"), ("Erledigt", "0"));
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var lesungen = await mi.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            if (meldungZuerst)
            {
                await SendeDieMeldungDerAnlageAsync(mi, fall, eZu);
                await lesungen.WarteAufAsync(1);
                await LegeEigeneAufgabeAnAsync(mi);
            }
            else
            {
                await LegeEigeneAufgabeAnAsync(mi);
                await lesungen.WarteAufAsync(1);
                await SendeDieMeldungDerAnlageAsync(mi, fall, eZu);
            }

            await mi.WarteEinenZeichenschrittAsync();
            Assert.That(lesungen.Anzahl(), Is.EqualTo(1), "je Spalte läuft höchstens eine Lesung, die zweite wartet auf ihr Ende");

            await lesungen.GibFreiAsync(0);
            await lesungen.WarteAufAsync(2);
            await lesungen.GibFreiAsync(1);
            await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "2"), ("In Arbeit", "1"), ("Erledigt", "0"));
            await mi.Boardsicht.ZeigtKartenAsync(0, "Eigene Anlage", "Rechnung prüfen");
            await mi.Boardsicht.ZeigtKeinenSpaltenfehlerAsync();
            Assert.That(await mi.LiveKarte.AnzahlKartenImBoardAsync(), Is.EqualTo(3), "keine Karte steht doppelt");
            Assert.That(lesungen.Anzahl(), Is.EqualTo(2), "nach dem Ende genau eine weitere Lesung");
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    // M1/I0094: zwei eigene Anlagen derselben Spalte bei laufender Strom-Lesung lesen je für sich, erst nach deren Ende und nie parallel zu ihr.
    [Test]
    [CancelAfter(180_000)]
    public async Task M1_Wenn_zwei_Anlagen_bei_gehaltener_Strommeldung_bestaetigt_werden_dann_liest_jede_fuer_sich_nach_dem_Ende_der_Strom_Lesung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserOhneStromAsync();
        await mi.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "1"), ("In Arbeit", "1"), ("Erledigt", "0"));
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var lesungen = await mi.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            await SendeDieMeldungDerAnlageAsync(mi, fall, eZu);
            await lesungen.WarteAufAsync(1);
            await LegeEigeneAufgabeAnAsync(mi, "Erste Anlage");
            await LegeEigeneAufgabeAnAsync(mi, "Zweite Anlage");

            await mi.WarteEinenZeichenschrittAsync();
            Assert.That(lesungen.Anzahl(), Is.EqualTo(1), "keine Anlage liest parallel zur Strom-Lesung");

            await lesungen.GibFreiAsync(0);
            await lesungen.WarteAufAsync(3);
            await mi.WarteEinenZeichenschrittAsync();
            Assert.That(lesungen.Anzahl(), Is.EqualTo(3), "jede Anlage liest für sich: Strom-Lesung plus zwei Anlage-Lesungen");
            await lesungen.GibFreiAsync(1);
            await lesungen.GibFreiAsync(2);
            await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "3"), ("In Arbeit", "1"), ("Erledigt", "0"));
            await mi.Boardsicht.ZeigtKartenAsync(0, "Zweite Anlage", "Erste Anlage", "Rechnung prüfen");
            await mi.Boardsicht.ZeigtKeinenSpaltenfehlerAsync();
            Assert.That(await mi.LiveKarte.AnzahlKartenImBoardAsync(), Is.EqualTo(4), "jede Karte steht genau einmal da");
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    // M1: scheitern beide Lesungen, sagt die Sicht trotzdem, dass die Aufgabe angelegt ist, und „Neu laden“ holt die Karte ohne zweite Anlage.
    [TestCase(true)]
    [TestCase(false)]
    [CancelAfter(180_000)]
    public async Task M1_Wenn_Anlage_und_Strommeldung_beide_scheitern_dann_nennt_die_Sicht_die_Anlage_und_Neu_laden_holt_die_Karte(bool meldungZuerst)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserOhneStromAsync();
        await mi.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "1"), ("In Arbeit", "1"), ("Erledigt", "0"));
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        await mi.Boardsicht.LasseSpaltenlesenScheiternAsync("entwicklung", Ladeausfall.Serverfehler);

        if (meldungZuerst)
        {
            await SendeDieMeldungDerAnlageAsync(mi, fall, eZu);
            await LegeEigeneAufgabeAnAsync(mi);
        }
        else
        {
            await LegeEigeneAufgabeAnAsync(mi);
            await SendeDieMeldungDerAnlageAsync(mi, fall, eZu);
        }

        await mi.Boardsicht.ZeigtSpaltenfehlerAsync(FehlerAufZuErledigen);
        await mi.Boardsicht.HebeAbfangenAufAsync();
        await mi.Boardsicht.LadeDieSpalteNeuAsync();
        await mi.Boardsicht.ZeigtKartenAsync(0, "Eigene Anlage", "Rechnung prüfen");
        await mi.Boardsicht.ZeigtKeinenSpaltenfehlerAsync();
        Assert.That(await mi.LiveKarte.AnzahlKartenImBoardAsync(), Is.EqualTo(3), "keine Karte steht doppelt");
    }

    // Nacharbeit 3 (eine Wache für jede Folgelesung): die wartende Anlage-Lesung gehört der Sicht, in der sie bestätigt wurde. Wechselt die Sicht,
    // während sie auf die Strom-Lesung wartet, verwirft sie sich selbst: kein Spalten-GET an das neue Board.
    [Test]
    [CancelAfter(180_000)]
    public async Task W1_Wenn_waehrend_der_Wartezeit_der_Anlage_das_Board_wechselt_dann_liest_die_Anlage_im_neuen_Board_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var sa = await fall.GegebenSuperadminImBrowserAsync();
        await sa.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await sa.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var lesungen = await sa.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            await SendeDieMeldungDerAnlageAsync(sa, fall, eZu);
            await lesungen.WarteAufAsync(1);
            await LegeEigeneAufgabeAnAsync(sa);
            await sa.OeffneHashAsync("#/board/personal");
            await sa.Boardsicht.AdresseEndetAufAsync("/board/personal");
            await sa.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen");
            var fremdeLesungen = sa.LiveKarte.ZaehleLesungen();

            await lesungen.GibFreiAsync(0);
            await sa.WarteEinenZeichenschrittAsync();
            await Task.Delay(300);
            Assert.That(fremdeLesungen(), Is.Empty, "die Anlage der verlassenen Sicht liest im neuen Board nichts");
            Assert.That(lesungen.Anzahl(), Is.EqualTo(1), "und auch im alten Board keine weitere Lesung");
            await sa.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen");
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    // Dieselbe Wache bei der Rückkehr: die Fortsetzung der verlassenen Sicht verdrängt die gültige Strom-Antwort der neuen Sicht desselben Boards nicht.
    [Test]
    [CancelAfter(180_000)]
    public async Task W1_Wenn_das_Board_gewechselt_und_wieder_gezeigt_wird_dann_verdraengt_die_alte_Anlage_keine_gueltige_Antwort()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var sa = await fall.GegebenSuperadminImBrowserAsync();
        await sa.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await sa.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var lesungen = await sa.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            await SendeDieMeldungDerAnlageAsync(sa, fall, eZu);
            await lesungen.WarteAufAsync(1);
            await LegeEigeneAufgabeAnAsync(sa);
            await sa.OeffneHashAsync("#/board/personal");
            await sa.Boardsicht.AdresseEndetAufAsync("/board/personal");
            await sa.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen");
            await sa.OeffneHashAsync("#/board/entwicklung");
            await sa.Boardsicht.AdresseEndetAufAsync("/board/entwicklung");
            await sa.Boardsicht.ZeigtKartenAsync(0, "Eigene Anlage", "Rechnung prüfen");

            await lesungen.GibFreiAsync(0);
            await sa.WarteEinenZeichenschrittAsync();
            await Task.Delay(300);
            Assert.That(lesungen.Anzahl(), Is.EqualTo(1), "die verworfene Anlage der alten Sicht liest nicht noch einmal");
            await sa.Boardsicht.ZeigtKartenAsync(0, "Eigene Anlage", "Rechnung prüfen");
            await sa.Boardsicht.ZeigtKeinenSpaltenfehlerAsync();
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    // Nacharbeit 3: auch die Folgelesung der Anlage zeichnet keine Bahn, solange eine Karte gehalten wird; nach dem Loslassen kommt sie an.
    [Test]
    [CancelAfter(180_000)]
    public async Task W2_Wenn_die_Anlage_waehrend_einer_Ziehgeste_antwortet_dann_zeichnet_keine_Bahn_bis_zum_Loslassen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var lesungen = await mi.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            await LegeEigeneAufgabeAnAsync(mi);
            await lesungen.WarteAufAsync(1);
            await mi.LiveKarte.BeobachteBahnersetzungenAsync();
            await mi.LiveKarte.GreifeKarteAsync(fall.Rechnung);

            await lesungen.GibFreiAsync(0);
            await mi.WarteEinenZeichenschrittAsync();
            Assert.That(await mi.LiveKarte.BahnersetzungenAsync(eZu), Is.Zero, "unter dem Zeiger ändert sich keine Bahn, auch nicht durch die Anlage");

            await mi.LiveKarte.BeendeDenZugAsync("Escape");
            await mi.Boardsicht.ZeigtKartenAsync(0, "Eigene Anlage", "Rechnung prüfen");
            await mi.Boardsicht.ZeigtKeinenSpaltenfehlerAsync();
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    // M2: ein Signal, das eine Lesung nachlädt, ändert die Bahnen anderer Spalten nicht vor dem Ende des gehaltenen Zugs.
    [Test]
    [CancelAfter(180_000)]
    public async Task M2_Wenn_waehrend_eines_gehaltenen_Zugs_ein_Signal_nachgeladen_wird_dann_zeichnet_keine_Bahn_vor_dem_Zugende()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDasSignalAsync("fragen", "Ich habe Fragen", "violet");
        await fall.GegebenDasSignalAnDerAufgabeAsync(fall.Rechnung, "fragen");
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        await mi.LiveKarte.ZeigtSignalAsync(fall.Rechnung, "Ich habe Fragen");
        await mi.LiveKarte.BeobachteBahnersetzungenAsync();
        await mi.LiveKarte.GreifeKarteAsync(fall.Rechnung);

        await fall.WennDasSignalUmbenanntWirdAsync("fragen", "Neu benannt", "violet");
        await fall.GegebenDasSignalAsync("wartet", "Wartet", "grey");
        var signale = mi.LiveKarte.WarteAufSignalantwortAsync();
        await fall.GegebenDasSignalAnDerAufgabeAsync(fall.Login, "wartet");
        await signale;
        await mi.WarteEinenZeichenschrittAsync();
        Assert.That(await mi.LiveKarte.BahnersetzungenAsync(eZu), Is.Zero, "unter dem Zeiger ändert sich nichts, auch nicht durch nachgeladene Signale");
        Assert.That(await mi.LiveKarte.BahnersetzungenAsync(eIn), Is.Zero);

        await mi.LiveKarte.BeendeDenZugAsync("Escape");
        await mi.LiveKarte.ZeigtSignalAsync(fall.Rechnung, "Neu benannt");
        await mi.LiveKarte.ZeigtSignalAsync(fall.Login, "Wartet");
    }

    // M2: die Antwort einer Lesung der alten Sicht trägt ein unbekanntes Signal und kommt an, wenn schon ein anderes Board gezeigt wird:
    // das nachgeladene Signal ändert dort keine Bahn.
    [Test]
    [CancelAfter(180_000)]
    public async Task M2_Wenn_die_Lesung_der_alten_Sicht_nach_dem_Boardwechsel_antwortet_dann_zeichnet_sie_in_der_neuen_Sicht_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDasSignalAsync("fragen", "Ich habe Fragen", "violet");
        await fall.GegebenDasSignalAnDerAufgabeAsync(fall.Rechnung, "fragen");
        await using var sa = await fall.GegebenSuperadminImBrowserAsync();
        await sa.LiveKarte.BeobachteStroemeNachNeuladenAsync();
        await sa.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var lesungen = await sa.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung", TrageEinUnbekanntesSignalEin);
        try
        {
            await sa.LiveKarte.SendeRahmenAsync(0, "aufgabe.bewegt", $$"""{"aufgabe":"{{fall.Login}}","spalte":{{eIn}},"vonSpalte":{{eIn}}}""");
            await lesungen.WarteAufAsync(1);
            await sa.OeffneHashAsync("#/board/personal");
            await sa.Boardsicht.AdresseEndetAufAsync("/board/personal");
            await sa.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen");
            await sa.LiveKarte.ZeigtSignalAsync(fall.Rechnung, "Ich habe Fragen");
            await fall.WennDasSignalUmbenanntWirdAsync("fragen", "Neu benannt", "violet");
            await sa.LiveKarte.BeobachteBahnersetzungenAsync();

            await lesungen.GibFreiAsync(0);
            await sa.WarteEinenZeichenschrittAsync();
            Assert.That(await sa.LiveKarte.BahnersetzungenAsync(fall.SpalteInArbeitVonPersonal), Is.Zero,
                "die Antwort der alten Sicht zeichnet in der neuen nichts");
            await sa.LiveKarte.ZeigtSignalAsync(fall.Rechnung, "Ich habe Fragen");
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    // M3: hat der Mensch den Fokus inzwischen auf eine dritte Liste gesetzt, zieht die spät gezeichnete Zielbahn ihn nicht zurück.
    [Test]
    [CancelAfter(180_000)]
    public async Task M3_Wenn_die_Zielbahn_spaet_zeichnet_dann_bleibt_der_Fokus_auf_der_dritten_Liste()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eErledigt = await fall.SpalteAsync("entwicklung", "Erledigt");
        await jb.LiveKarte.FokussiereAsync(fall.Login);
        var lesungen = await jb.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
            await lesungen.WarteAufAsync(2);
            await lesungen.GibFreiAsync(lesungen.NummerDerLesungVon(eIn));
            await jb.LiveKarte.KartenlisteIstFokussiertAsync(eIn);
            await jb.Boardsicht.FokussiereDieKartenlisteAsync(0);

            await lesungen.GibFreiAsync(lesungen.NummerDerLesungVon(eErledigt));
            await jb.Boardsicht.ZeigtKartenAsync(2, "Login reparieren");
            await jb.WarteEinenZeichenschrittAsync();
            await jb.Boardsicht.KartenlisteIstFokussiertAsync(0);
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    // M4: jede Einzelmeldung löst genau die Lesungen aus, die sie nennt — nichts in unbeteiligten Spalten, nichts auf anderen Boards.
    [TestCase("Zug")]
    [TestCase("Umsortieren")]
    [TestCase("Anlage")]
    [CancelAfter(180_000)]
    public async Task M4_Wenn_ein_Agent_einmal_bewegt_umordnet_oder_anlegt_dann_liest_die_Sicht_genau_die_genannten_Spalten_je_einmal(string art)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        if (art == "Umsortieren")
        {
            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Rechnung, eIn)).Status, Is.EqualTo(200));
            await jb.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen", "Login reparieren");
            await jb.WarteEinenZeichenschrittAsync();
            await Task.Delay(300);
        }

        await using var sa = await fall.GegebenSuperadminImBrowserAsync();
        await sa.OeffneHashAsync("#/board/personal");
        await sa.Boardsicht.AdresseEndetAufAsync("/board/personal");
        await sa.Boardsicht.ZeigtKartenAsync(1, "Rechnung prüfen");
        await sa.Beschreibung.WarteBisDerStromOffenIstAsync();
        // Der Strom von „Personal“ ist offen, wenn eine frische Info live ankommt: das Signal an einer Karte beider Boards erscheint ohne Neuladen.
        await fall.GegebenDasSignalAsync("fragen", "Ich habe Fragen", "violet");
        await fall.GegebenDasSignalAnDerAufgabeAsync(fall.Rechnung, "fragen");
        await sa.LiveKarte.ZeigtSignalAsync(fall.Rechnung, "Ich habe Fragen");
        await jb.LiveKarte.ZeigtSignalAsync(fall.Rechnung, "Ich habe Fragen");
        await jb.WarteEinenZeichenschrittAsync();
        await Task.Delay(300);
        var personalLesungen = sa.LiveKarte.ZaehleLesungen();
        var lesungen = jb.LiveKarte.ZaehleLesungen();
        var erwartet = new Dictionary<string, int>();
        switch (art)
        {
            case "Zug":
                Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Rechnung, eIn)).Status, Is.EqualTo(200));
                await jb.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "2"), ("Erledigt", "0"));
                erwartet[Pfad(eZu)] = 1;
                erwartet[Pfad(eIn)] = 1;
                break;
            case "Umsortieren":
                Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eIn, platz: 1)).Status, Is.EqualTo(200));
                await jb.Boardsicht.ZeigtKartenAsync(1, "Login reparieren", "Rechnung prüfen");
                erwartet[Pfad(eIn)] = 1;
                break;
            default:
                Assert.That((await fall.WennAngelegtWirdAsync(st, "Export prüfen", "entwicklung", eZu)).Status, Is.EqualTo(201));
                await jb.Boardsicht.ZeigtKartenAsync(0, "Export prüfen", "Rechnung prüfen");
                erwartet[Pfad(eZu)] = 1;
                break;
        }

        await jb.WarteEinenZeichenschrittAsync();
        await Task.Delay(300);
        var gelesen = lesungen().GroupBy(pfad => pfad).ToDictionary(gruppe => gruppe.Key, gruppe => gruppe.Count());
        Assert.That(gelesen, Is.EquivalentTo(erwartet), $"{art}: Lesungen je Spalte (unbeteiligte Spalten und „Personal“ je 0)");
        Assert.That(personalLesungen(), Is.Empty, $"{art}: der offene Browser auf „Personal“ liest für die fremde Meldung nichts");
    }

    // M5 (K6): kommen die Antworten der Quell- und der Zielspalte in jeder Reihenfolge an, hat der Fokus nie `body`, und am Ende steht genau eine
    // Kopie der Karte da, fokussiert, im Ziel.
    [TestCase(true)]
    [TestCase(false)]
    [CancelAfter(180_000)]
    public async Task M5_Wenn_die_Antworten_von_Quelle_und_Ziel_in_jeder_Reihenfolge_ankommen_dann_verliert_der_Fokus_nie_die_Karte(bool zielZuerst)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var jb = await fall.GegebenJbImBrowserAsync();
        await jb.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eErledigt = await fall.SpalteAsync("entwicklung", "Erledigt");
        await jb.LiveKarte.FokussiereAsync(fall.Login);
        var lesungen = await jb.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
            await lesungen.WarteAufAsync(2);
            var quelle = lesungen.NummerDerLesungVon(eIn);
            var ziel = lesungen.NummerDerLesungVon(eErledigt);
            var erste = zielZuerst ? ziel : quelle;
            var zweite = zielZuerst ? quelle : ziel;
            await jb.LiveKarte.FokusStehtNichtAufBodyAsync();

            await lesungen.GibFreiAsync(erste);
            await jb.WarteEinenZeichenschrittAsync();
            await jb.LiveKarte.FokusStehtNichtAufBodyAsync();

            await lesungen.GibFreiAsync(zweite);
            await jb.Boardsicht.ZeigtKartenAsync(2, "Login reparieren");
            await jb.LiveKarte.IstGenauEinmalVorhandenUndFokussiertAsync(fall.Login);
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    // UX (WCAG 2.4.7, 2.4.11): folgt der Fokus der fremd bewegten Karte, kommt der Kartenlink im Bild an — waagerecht bei 375 px, senkrecht in der
    // gescrollten Zielspalte —; ist das Ziel schon zu sehen oder liegt der Fokus anderswo, ändert sich keine Scrollposition.
    [TestCase("seitlich")]
    [TestCase("senkrecht")]
    [TestCase("sichtbar")]
    [TestCase("unbeteiligt")]
    [CancelAfter(180_000)]
    public async Task U1_Wenn_ein_Agent_die_fokussierte_Karte_bewegt_dann_ist_ihr_Fokus_im_Ziel_zu_sehen(string lage)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var gescrollt = lage is "senkrecht" or "unbeteiligt";
        if (gescrollt)
        {
            await fall.GegebenFuenfzigNeuereAufgabenAsync();
        }

        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eErledigt = await fall.SpalteAsync("entwicklung", "Erledigt");
        var live = mi.LiveKarte;
        await live.SetzeFenstergroesseAsync(lage == "seitlich" ? 375 : 1280, gescrollt ? 500 : 700);

        switch (lage)
        {
            case "seitlich":
                await live.ScrolleDieBahnenZurKarteAsync(fall.Login);
                await live.FokussiereAsync(fall.Login);
                Assert.That(await live.KartenlinkLageAsync(fall.Login), Does.StartWith("sichtbar"), "vorher: der Fokus wurde in den Ausschnitt geholt");
                Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
                await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "1"), ("In Arbeit", "0"), ("Erledigt", "1"));
                await live.IstGenauEinmalVorhandenUndFokussiertAsync(fall.Login);
                Assert.That(await live.KartenlinkLageAsync(fall.Login), Does.StartWith("sichtbar"), "der Fokusring der Karte im Ziel ist zu sehen");
                break;
            case "senkrecht":
                await live.FokussiereAsync(fall.Rechnung);
                await live.ScrolleDieSpalteAsync(eIn, 440);
                Assert.That(await live.ScrollTopAsync(eIn), Is.GreaterThan(300));
                Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Rechnung, eIn, platz: 1)).Status, Is.EqualTo(200));
                await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "52"), ("Erledigt", "0"));
                await live.IstGenauEinmalVorhandenUndFokussiertAsync(fall.Rechnung);
                Assert.That(await live.KartenlinkLageAsync(fall.Rechnung), Does.StartWith("sichtbar"), "der Fokusring der Karte oben in der gescrollten Zielspalte ist zu sehen");
                break;
            case "sichtbar":
                await live.FokussiereAsync(fall.Login);
                var vorher = await LiesDieScrollpositionenAsync(live, eErledigt);
                Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
                await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "1"), ("In Arbeit", "0"), ("Erledigt", "1"));
                await live.IstGenauEinmalVorhandenUndFokussiertAsync(fall.Login);
                await mi.WarteEinenZeichenschrittAsync();
                Assert.That(await LiesDieScrollpositionenAsync(live, eErledigt), Is.EqualTo(vorher), "ein sichtbares Ziel scrollt nichts");
                break;
            default:
                await live.ScrolleDieSpalteAsync(eIn, 440);
                var karten = await live.KartenDerSpalteAsync(eIn);
                var fokus = karten[Array.IndexOf(karten, await live.ErsteSichtbareKarteAsync(eIn)) + 1];
                await live.FokussiereAsync(fokus);
                await live.ScrolleDieSpalteAsync(eIn, 440);
                var abstand = await live.AbstandZurListeAsync(eIn, fokus);
                var seitlich = await LiesDieScrollpositionenAsync(live, eZu);
                Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Rechnung, eIn, platz: 1)).Status, Is.EqualTo(200));
                await mi.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "52"), ("Erledigt", "0"));
                await mi.WarteEinenZeichenschrittAsync();
                await live.IstFokussiertAsync(fokus);
                Assert.That(await live.AbstandZurListeAsync(eIn, fokus), Is.EqualTo(abstand).Within(1), "die fokussierte Karte bleibt für das Auge am Platz");
                Assert.That(await LiesDieScrollpositionenAsync(live, eZu), Is.EqualTo(seitlich));
                break;
        }
    }

    // UX: kehrt die Karte in die Bahn zurück, aus der sie kam, und zeichnet diese Bahn wieder, holt der Fokus-Nachzug die Spalte nicht ins Bild —
    // wer inzwischen waagerecht weggescrollt hat, bleibt dort (A → B, A zeichnet, B hält, wegscrollen, B → A, A zeichnet).
    [Test]
    [CancelAfter(180_000)]
    public async Task U2_Wenn_die_fokussierte_Karte_in_ihre_alte_Bahn_zurueckkehrt_dann_scrollt_der_Fokus_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var st = await fall.GegebenEinAgentAufEntwicklungAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync();
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eErledigt = await fall.SpalteAsync("entwicklung", "Erledigt");
        var live = mi.LiveKarte;
        await live.SetzeFenstergroesseAsync(375, 700);
        await live.ScrolleDieBahnenZurKarteAsync(fall.Login);
        await live.FokussiereAsync(fall.Login);
        var lesungen = await mi.Boardsicht.HalteSpaltenlesungenAnAsync("entwicklung");
        try
        {
            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eErledigt)).Status, Is.EqualTo(200));
            await lesungen.WarteAufAsync(2);
            await lesungen.GibFreiAsync(lesungen.NummerDerLesungVon(eIn));
            await live.FokusStehtNichtAufBodyAsync();
            await live.ScrolleDieBahnenZurKarteAsync(fall.Rechnung);
            var vorher = await live.ScrollLinksAsync();

            Assert.That((await fall.WennBewegtWirdAsync(st, "entwicklung", fall.Login, eIn)).Status, Is.EqualTo(200));
            await lesungen.WarteAufAsync(3);
            await lesungen.GibFreiAsync(2);
            await mi.Boardsicht.ZeigtKartenAsync(1, "Login reparieren");
            await mi.WarteEinenZeichenschrittAsync();
            await live.IstGenauEinmalVorhandenUndFokussiertAsync(fall.Login);
            Assert.That(await live.ScrollLinksAsync(), Is.EqualTo(vorher), "die Karte kehrt in ihre Bahn zurück: keine Scrollbewegung");
        }
        finally
        {
            lesungen.GibAllesFrei();
        }
    }

    private static string Pfad(int spalte) => $"/api/boards/entwicklung/spalten/{spalte}/karten";

    private static async Task<double[]> LiesDieScrollpositionenAsync(LiveKarte live, int spalte) =>
        [(await live.ScrollLinksAsync()), (await live.ScrollTopAsync(spalte)), .. await live.SeitenscrollAsync()];

    // Die Meldung einer Anlage in „Zu erledigen“, wie der Server sie baut: Kennung und Spalte; mit blockiertem Strom kommt sie nur von hier.
    private static Task SendeDieMeldungDerAnlageAsync(Anmeldeseite sicht, AufgabeLesen fall, int spalte) =>
        sicht.LiveKarte.SendeRahmenAsync(0, "aufgabe.angelegt", $$"""{"aufgabe":"{{fall.Rechnung}}","spalte":{{spalte}}}""");

    private static async Task LegeEigeneAufgabeAnAsync(Anmeldeseite mi, string titel = "Eigene Anlage")
    {
        await mi.Aufgabendialog.OeffneMitNAsync();
        await mi.Aufgabendialog.WennMiAnlegtAsync(titel);
    }

    private static string TrageEinUnbekanntesSignalEin(string antwort)
    {
        var inhalt = JsonNode.Parse(antwort)!;
        inhalt["karten"]![0]!["signale"] = new JsonArray("unbekannt-k");
        return inhalt.ToJsonString();
    }
}

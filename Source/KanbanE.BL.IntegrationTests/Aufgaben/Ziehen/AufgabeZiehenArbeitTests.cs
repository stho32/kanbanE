using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ziehen;

// R00156 (Leistung, Angriffsmatrix I0038 G1, G3, G4, G2, B13): die Arbeit eines Zuges hängt weder von der Zahl der Karten in der Spalte noch von der Zahl der übersprungenen noch von
// der Zahl der eigenen gehaltenen Karten ab. Gemessen wird in Datenbankbefehlen und Aufgabensperren, nie in Sekunden; „übersprungen“ heißt: nie eine Aufgabensperre, nie ein Versuch.
[TestFixture]
public sealed class AufgabeZiehenArbeitTests
{
    private const string Spalte = "Zu erledigen";

    [Test]
    public async Task G1_Die_Zahl_der_Befehle_ist_in_allen_neun_Kombinationen_unziehbarer_und_freier_Karten_gleich_und_keine_uebersprungene_Karte_wird_gesperrt()
    {
        var messungen = new List<Messung>();
        foreach (var unziehbar in new[] { 0, 10, 100 })
        {
            foreach (var frei in new[] { 1, 10, 100 })
            {
                messungen.Add(await MissAsync(unziehbar, frei, welt => welt.LegeKartenAnAsync(Spalte, unziehbar, 1024, zustaendige: 20)));
            }
        }

        Assert.That(messungen, Has.Count.EqualTo(9));
        Assert.That(messungen.Select(messung => messung.Befehle).Distinct().ToList(), Has.Count.EqualTo(1), Beschreibe(messungen));
        Assert.That(messungen.Select(messung => messung.Sperren), Is.All.EqualTo(1), "auf keine übersprungene Karte wurde eine Aufgabensperre genommen: " + Beschreibe(messungen));
        Assert.That(messungen.Select(messung => messung.Kandidaten), Is.All.EqualTo(1), "der Vorfilter liefert sofort die erste ziehbare Karte: " + Beschreibe(messungen));
    }

    [Test]
    public async Task G4_Die_Zahl_der_Befehle_ist_bei_0_10_und_50_fremd_reservierten_Karten_vorn_gleich_und_die_fremden_bleiben_unberuehrt()
    {
        var messungen = new List<Messung>();
        foreach (var fremd in new[] { 0, 10, 50 })
        {
            messungen.Add(await MissAsync(fremd, 3, async welt =>
            {
                var karten = await welt.LegeKartenAnAsync(Spalte, fremd, 1024, fremderHalter: welt.Welt.Rev);
                Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(fremd), "Positivkontrolle: die fremden Karten sind reserviert");
                return karten;
            }));
        }

        Assert.That(messungen.Select(messung => messung.Befehle).Distinct().ToList(), Has.Count.EqualTo(1), Beschreibe(messungen));
        Assert.That(messungen.Select(messung => messung.Sperren), Is.All.EqualTo(1), Beschreibe(messungen));
        Assert.That(messungen.Select(messung => messung.Kandidaten), Is.All.EqualTo(1), Beschreibe(messungen));
    }

    [Test]
    public async Task G3_Die_Arbeit_je_Zug_waechst_nicht_mit_den_Karten_die_die_Instanz_schon_haelt_und_es_gibt_keine_Obergrenze()
    {
        var messungen = new List<Messung>();
        foreach (var gehalten in new[] { 0, 30, 100 })
        {
            await using var welt = await Ziehwelt.AnlegenAsync();
            await welt.LegeKartenAnAsync("In Arbeit", gehalten, 100_000, fremderHalter: welt.Welt.Entw);
            var vorher = await welt.Welt.ZeilenAsync();
            Assert.That(vorher, Is.EqualTo(gehalten), "Positivkontrolle: die Instanz hält die Karten (die Beispielkennungen nennen `fremd-i`, die Zeile gehört entw)");
            var sperren = 0;
            using var befehle = new Befehlszaehler(welt.Welt.Verbindung);
            var stand = befehle.Stand;

            var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7",
                haken: new Zughaken(NachDerAufgabensperre: (_, _) => Task.FromResult(++sperren)));

            messungen.Add(new Messung(gehalten, 3, befehle.Stand - stand, sperren, ergebnis.Kandidaten));
            Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.A));
            Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(gehalten + 1), "die gehaltenen Karten bleiben, die gezogene kommt dazu: keine Obergrenze (bis I0044)");
        }

        Assert.That(messungen.Select(messung => messung.Befehle).Distinct().ToList(), Has.Count.EqualTo(1), Beschreibe(messungen));
    }

    [Test]
    public async Task G2_Die_Zustaendigengrenze_19_wird_20_20_mit_dem_Aufrufer_bleibt_20_ohne_Eintrag_und_20_ohne_ihn_ueberspringt_ohne_Schloss()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.RaeumeDieKartenAbAsync();
        var neunzehn = (await welt.LegeKartenAnAsync(Spalte, 1, 1024, zustaendige: 19))[0];

        var erste = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        Assert.That(erste.Aufgabe, Is.EqualTo(neunzehn));
        Assert.That(await welt.ZustaendigeAsync(neunzehn), Is.EqualTo(20), "19 → der Aufrufer wird der 20.");

        await using var zweite = await Ziehwelt.AnlegenAsync();
        await zweite.RaeumeDieKartenAbAsync();
        var mitAufrufer = (await zweite.LegeKartenAnAsync(Spalte, 1, 1024, zustaendige: 19))[0];
        await Datenbank.FuehreAusAsync(zweite.Welt.Verbindung,
            $"INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId) VALUES ('{mitAufrufer}', {zweite.Welt.Entw.HandelndePersonId});");
        var historieVorher = await zweite.Welt.HistorieAsync("aufgabe.zustaendige");
        var standVorher = await zweite.StandAsync(mitAufrufer);

        var zweites = (Ziehergebnis.Gezogen)await zweite.ZiehtAsync(zweite.Welt.Entw, Spalte, null, "lauf-7");

        Assert.That(zweites.Aufgabe, Is.EqualTo(mitAufrufer), "20 Zuständige, der Aufrufer ist einer: die Karte ist ziehbar");
        Assert.That(await zweite.ZustaendigeAsync(mitAufrufer), Is.EqualTo(20));
        Assert.That(await zweite.Welt.HistorieAsync("aufgabe.zustaendige"), Is.EqualTo(historieVorher), "kein Eintrag „zuständig“");
        Assert.That(await zweite.StandAsync(mitAufrufer), Is.EqualTo(standVorher), "der Stand steigt nicht");

        await using var dritte = await Ziehwelt.AnlegenAsync();
        await dritte.RaeumeDieKartenAbAsync();
        var ohneAufrufer = (await dritte.LegeKartenAnAsync(Spalte, 1, 1024, zustaendige: 20))[0];
        var naechste = (await dritte.LegeKartenAnAsync(Spalte, 1, 2048))[0];

        var drittes = (Ziehergebnis.Gezogen)await dritte.ZiehtAsync(dritte.Welt.Entw, Spalte, null, "lauf-7");

        Assert.That(drittes.Aufgabe, Is.EqualTo(naechste), "20 ohne den Aufrufer: übersprungen, nie 400 oder 500");
        Assert.That(drittes.Kandidaten, Is.EqualTo(1), "die unziehbare Karte ist nie Kandidat: schon der Vorfilter überspringt sie, nicht erst die zweite Linie hinter der Sperre");
        Assert.That(await dritte.ZustaendigeAsync(ohneAufrufer), Is.EqualTo(20), "nie 21 Zuständige");
        Assert.That(await dritte.Welt.ZeilenAsync(), Is.EqualTo(1), "die übersprungene Karte ist nicht reserviert");
    }

    [TestCase(-86_399_999L, false, TestName = "B13_eine_Millisekunde_vor_Ablauf_ist_die_fremde_Reservierung_lebend_und_der_Zug_nimmt_die_naechste_Karte")]
    [TestCase(-86_400_000L, true, TestName = "B13_genau_24_Stunden_ist_abgelaufen_und_die_Karte_wird_uebernommen")]
    [TestCase(-86_400_001L, true, TestName = "B13_eine_Millisekunde_nach_Ablauf_wird_die_Karte_uebernommen")]
    [TestCase(3_600_000L, false, TestName = "B13_ein_Beginn_in_der_Zukunft_nach_einem_Uhrsprung_zurueck_ist_lebend")]
    public async Task B13_Vorfilter_und_Versuch_teilen_ein_Jetzt_und_die_Grenze_des_Ablaufs_gilt_fuer_beide(long beginnInMillisekunden, bool wirdUebernommen)
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.LegeZeileAnAsync(welt.A, welt.Welt.Rev, "lauf-8", Reservierungswelt.Jetzt.AddMilliseconds(beginnInMillisekunden));

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        var erwartet = wirdUebernommen ? welt.A : welt.B;
        Assert.That(ergebnis.Aufgabe, Is.EqualTo(erwartet));
        Assert.That(ergebnis.Kandidaten, Is.EqualTo(1), "Vorfilter und Versuch urteilen gleich: der Vorfilter nennt nie eine Karte, die der Versuch ablehnt, und umgekehrt (kein 204 bei freier Karte)");
        if (wirdUebernommen)
        {
            Assert.That(ergebnis.Art, Is.EqualTo(Reservierungsart.Uebernommen));
        }
    }

    [Test]
    public async Task B13_Eine_abgelaufene_eigene_Reservierung_wird_wie_die_lebende_eigene_verlaengert_und_die_Zeit_kommt_nur_von_der_Uhr()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.LegeZeileAnAsync(welt.A, welt.Welt.Entw, "lauf-7", Reservierungswelt.Jetzt.AddHours(-30));
        var spaeter = Reservierungswelt.Jetzt.AddDays(3);
        welt.Welt.Uhr.Jetzt = spaeter;

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.A));
        Assert.That(ergebnis.Reservierung.Beginn, Is.EqualTo(spaeter), "der Beginn ist der Wert der Uhr dieses Aufrufs, nie eine Systemzeit");
        Assert.That(ergebnis.Reservierung.LaeuftAb, Is.EqualTo(spaeter.AddHours(24)));
    }

    [Test]
    public async Task B1_Zwei_Zuege_desselben_Boards_laufen_nicht_ineinander_die_Boardsperre_haelt_den_zweiten_bis_der_erste_fertig_ist()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var eigene = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, "In Arbeit", "lauf-8");
        Task<Ziehergebnis>? zweiter = null;
        var zweiterWarFertig = true;
        var haken = new Zughaken(NachDemPlatz: async _ =>
        {
            zweiter = Task.Run(() => welt.ZiehtAsync(welt.Welt.Entw, "In Arbeit", "Erledigt", "lauf-8"));
            await Task.Delay(1500);
            zweiterWarFertig = zweiter.IsCompleted;
        });

        var erster = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7", haken: haken);
        var danach = (Ziehergebnis.Gezogen)await zweiter!.WaitAsync(TimeSpan.FromSeconds(20));

        Assert.That(zweiterWarFertig, Is.False, "der zweite Zug wartet an der Boardsperre, solange der erste Platz und Historie schreibt");
        Assert.That(erster.Aufgabe, Is.Not.EqualTo(eigene.Aufgabe));
        Assert.That(danach.Aufgabe, Is.EqualTo(eigene.Aufgabe), "der zweite Zug verlängert seine eigene Karte");
        Assert.That(await welt.SpalteAsync(erster.Aufgabe), Is.EqualTo("In Arbeit"));
        Assert.That(await welt.SpalteAsync(eigene.Aufgabe), Is.EqualTo("Erledigt"));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(2));
    }

    private static async Task<Messung> MissAsync(int davor, int frei, Func<Ziehwelt, Task<Guid[]>> legeDavorAn)
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.RaeumeDieKartenAbAsync();
        if (davor > 0)
        {
            await legeDavorAn(welt);
        }

        var freie = await welt.LegeKartenAnAsync(Spalte, frei, 1024 + (davor + 1) * 16L);
        var standVorher = await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT SUM(Version) FROM dbo.Aufgabe;");
        var zeilenVorher = await welt.Welt.ZeilenAsync();
        var sperren = 0;
        using var befehle = new Befehlszaehler(welt.Welt.Verbindung);
        var stand = befehle.Stand;

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7",
            haken: new Zughaken(NachDerAufgabensperre: (_, _) => Task.FromResult(++sperren)));

        var messung = new Messung(davor, frei, befehle.Stand - stand, sperren, ergebnis.Kandidaten);
        Assert.That(ergebnis.Aufgabe, Is.EqualTo(freie[0]), $"die erste ziehbare Karte (davor {davor}, frei {frei})");
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(zeilenVorher + 1), "nur die gezogene Karte kam dazu");
        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT SUM(Version) FROM dbo.Aufgabe;"), Is.EqualTo(standVorher + 1), "kein Stand einer übersprungenen Karte stieg");
        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, $"""
            SELECT COUNT(*)
              FROM dbo.Platz p
              JOIN dbo.Spalte s ON s.Id = p.SpalteId
             WHERE s.Name = N'In Arbeit' AND p.BoardId = {welt.Welt.Lese.Entwicklung.Id};
            """), Is.EqualTo(1), "nur die gezogene Karte wurde bewegt");
        return messung;
    }

    private static string Beschreibe(IEnumerable<Messung> messungen) =>
        string.Join("; ", messungen.Select(messung => $"davor {messung.Davor}/frei {messung.Frei}: {messung.Befehle} Befehle, {messung.Sperren} Sperren, {messung.Kandidaten} Kandidaten"));

    private sealed record Messung(int Davor, int Frei, long Befehle, int Sperren, int Kandidaten);
}

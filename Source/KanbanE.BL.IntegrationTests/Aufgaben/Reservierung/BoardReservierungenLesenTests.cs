using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// R00165 F0151 (B1764, B1766, B1768, B1770), Angriffsmatrix I0074 A1, A3, A4, A5, A7, A9, B3, B4, B5, B6, C3, C5, H1–H4: das Schloss an der Karte und die Liste der Reservierungen eines Boards.
// Die Uhr ist gestellt (2026-12-14T08:00:00Z); Beginn und Ablauf werden an der Frist von 24 Stunden gerechnet.
[TestFixture]
public sealed class BoardReservierungenLesenTests
{
    private static readonly DateTimeOffset Jetzt = Reservierungswelt.Jetzt;

    [Test]
    public async Task US1_Wenn_Karten_beider_Kartenseiten_reserviert_sind_dann_tragen_genau_die_lebenden_das_Schloss_und_die_Liste_nennt_sie_aelteste_zuerst()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        var zweite = await welt.NeueAufgabeAsync();
        var dritte = await welt.NeueAufgabeAsync();
        var abgelaufen = await welt.NeueAufgabeAsync();
        var frei = await welt.NeueAufgabeAsync();
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Jetzt.AddHours(-2));
        await welt.LegeZeileAnAsync(dritte, welt.Rev, "lauf-8", Jetzt.AddMinutes(-30));
        await welt.LegeZeileAnAsync(abgelaufen, welt.Entw, "lauf-6", Jetzt.AddHours(-24));

        var karten = await leser.AlleKartenAsync(welt.St, seitengroesse: 2);
        var liste = await leser.GefundeneListeAsync(welt.St);

        Assert.That(karten.Keys, Is.SupersetOf(new[] { welt.Login, zweite, dritte, abgelaufen, frei }), "Positivkontrolle: alle Karten über mehrere Seiten gelesen");
        var mitSchloss = karten.Values.Where(karte => karte.Reservierung is not null).Select(karte => karte.Aufgabe).ToList();
        Assert.That(mitSchloss, Is.EquivalentTo(new[] { welt.Login, dritte }));
        var login = karten[welt.Login].Reservierung!;
        Assert.That((login.Person.Kuerzel, login.Person.Name, login.Instanz, login.Beginn, login.LaeuftAb),
            Is.EqualTo(("entw", "Entwickler", "lauf-7", Jetzt.AddHours(-2), Jetzt.AddHours(22))));
        Assert.That(karten[dritte].Reservierung!.Person.Kuerzel, Is.EqualTo("rev"));
        Assert.That(liste.Anzahl, Is.EqualTo(2));
        Assert.That(liste.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(new[] { welt.Login, dritte }), "älteste zuerst, die abgelaufene fehlt");
        Assert.That((liste.Zeilen[0].Titel, liste.Zeilen[0].Reservierung.Instanz), Is.EqualTo(("Login reparieren", "lauf-7")));
        Assert.That(liste.Weiter, Is.Null);
    }

    [Test]
    public async Task A3_A4_Wenn_ein_Eingeladener_oder_ein_Agent_die_Liste_liest_dann_sieht_er_dieselbe_Liste_wie_der_Mensch_und_wer_das_Board_nicht_sieht_bekommt_nicht_gefunden()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Jetzt.AddHours(-2));
        var meldungen = welt.Verteiler.Meldungen.Count;

        var mensch = await leser.GefundeneListeAsync(welt.St);
        var eingeladen = await leser.GefundeneListeAsync(welt.Ei);
        var agent = await leser.GefundeneListeAsync(welt.Entw);
        var superadmin = await leser.GefundeneListeAsync(welt.Sa);

        Assert.That(new[] { eingeladen.Zeilen, agent.Zeilen, superadmin.Zeilen }, Has.All.EqualTo(mensch.Zeilen).Using<IReadOnlyList<Boardreservierung>>((a, b) => a.SequenceEqual(b)));
        Assert.That(eingeladen.Anzahl, Is.EqualTo(1));
        Assert.That(await leser.ListeAsync(welt.Fr), Is.TypeOf<Boardreservierungsergebnis.NichtGefunden>(), "wer das Board nicht sieht, bekommt nicht gefunden");
        Assert.That(await leser.ListeAsync(welt.St, "personal"), Is.TypeOf<Boardreservierungsergebnis.NichtGefunden>());
        Assert.That(await leser.ListeAsync(welt.Ei, "personal"), Is.TypeOf<Boardreservierungsergebnis.NichtGefunden>());
        Assert.That(await leser.ListeAsync(welt.St, "gibtsnicht"), Is.TypeOf<Boardreservierungsergebnis.NichtGefunden>());
        Assert.That(await leser.ListeAsync(welt.St, "PERSONAL"), Is.TypeOf<Boardreservierungsergebnis.NichtGefunden>());
        Assert.That(await leser.ListeAsync(welt.Sa, "personal"), Is.TypeOf<Boardreservierungsergebnis.Gefunden>(), "Positivkontrolle: der Superadmin sieht jedes aktive Board");
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungen), "Lesen schreibt und meldet nichts");
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.Zero);
    }

    [Test]
    public async Task A9_H4_Wenn_eine_Aufgabe_auf_zwei_Boards_liegt_und_eine_nur_auf_dem_unsichtbaren_dann_zaehlt_die_Liste_nur_Plaetze_dieses_Boards()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        var rechnung = await welt.NeueAufgabeAsync();
        await welt.Lese.LegeAuchAufAsync(welt.Lese.Personal, "In Arbeit", rechnung);
        await welt.LegeZeileAnAsync(rechnung, welt.Entw, "lauf-7", Jetzt.AddHours(-3));
        await welt.LegeZeileAnAsync(welt.Gehalt, welt.Entw, "lauf-7", Jetzt.AddHours(-2));

        var entwicklungFuerMi = await leser.GefundeneListeAsync(welt.St);
        var entwicklungFuerEi = await leser.GefundeneListeAsync(welt.Ei);
        var personalFuerSa = await leser.GefundeneListeAsync(welt.Sa, "personal");
        var karten = await leser.AlleKartenAsync(welt.Ei);

        Assert.That(entwicklungFuerMi.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(new[] { rechnung }), "Gehalt (nur Personal) fehlt in den Zeilen");
        Assert.That(entwicklungFuerMi.Anzahl, Is.EqualTo(1), "und in der Anzahl");
        Assert.That(entwicklungFuerEi.Anzahl, Is.EqualTo(1));
        Assert.That(personalFuerSa.Anzahl, Is.EqualTo(2));
        Assert.That(personalFuerSa.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(new[] { rechnung, welt.Gehalt }));
        Assert.That(karten[rechnung].Reservierung, Is.Not.Null, "die Karte der Aufgabe auf zwei Boards trägt das Schloss");
        Assert.That(karten.ContainsKey(welt.Gehalt), Is.False, "die Karte des unsichtbaren Boards bleibt unsichtbar");
        Assert.That(karten.Values.Select(karte => karte.Reservierung), Has.All.Matches<object?>(bild => bild is null || bild is KanbanE.BL.Reservierungen.Reservierungsbild));
    }

    [Test]
    public async Task B3_B4_B6_Wenn_die_Liste_seitenweise_gelesen_wird_dann_kommt_jede_Zeile_einmal_auch_bei_gleichem_Beginn_und_weiter_nur_wenn_mehr_folgt()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        var aufgaben = new List<Guid> { welt.Login, await welt.NeueAufgabeAsync(), await welt.NeueAufgabeAsync() };
        foreach (var aufgabe in aufgaben)
        {
            await welt.LegeZeileAnAsync(aufgabe, welt.Entw, "lauf-7", Jetzt.AddHours(-1));
        }

        var gelesen = new List<Guid>();
        string? nach = null;
        var seiten = 0;
        do
        {
            var seite = await leser.GefundeneListeAsync(welt.St, nach: nach, limit: "1");
            gelesen.AddRange(seite.Zeilen.Select(zeile => zeile.Aufgabe));
            Assert.That(seite.Anzahl, Is.EqualTo(3), "die Anzahl ist die aller lebenden, nie die Seitenlänge");
            Assert.That(seite.Zeilen, Has.Count.EqualTo(1));
            nach = seite.Weiter?.AlsText();
            seiten++;
            Assert.That(seiten, Is.LessThanOrEqualTo(3), $"gelesen bisher {string.Join(',', gelesen)} weiter {seite.Weiter?.AlsText()}");
        }
        while (nach is not null);

        Assert.That(seiten, Is.EqualTo(3), "weiter auf Seite 1 und 2, fehlt auf Seite 3");
        Assert.That(gelesen, Is.EquivalentTo(aufgaben), "jede Zeile genau einmal, keine Lücke, kein Doppel");
        var ersteMitZwei = await leser.GefundeneListeAsync(welt.St, limit: "2");
        var genau = await leser.GefundeneListeAsync(welt.St, limit: "3");
        var einsWeniger = await leser.GefundeneListeAsync(welt.St, limit: "2");
        Assert.That(ersteMitZwei.Weiter, Is.Not.Null, "limit 2 bei 3 Zeilen: es folgt eine");
        Assert.That(genau.Weiter, Is.Null, "limit 3 bei 3 Zeilen: nichts folgt, nie ein leeres „weiter“");
        Assert.That(einsWeniger.Zeilen, Has.Count.EqualTo(2));
        var folge = await leser.GefundeneListeAsync(welt.St, nach: ersteMitZwei.Weiter!.AlsText(), limit: "2");
        Assert.That(folge.Zeilen, Has.Count.EqualTo(1));
        Assert.That(ersteMitZwei.Zeilen.Select(zeile => zeile.Aufgabe).Concat(folge.Zeilen.Select(zeile => zeile.Aufgabe)), Is.EquivalentTo(aufgaben));

        // B4: zwischen den Seiten wird die Zeile der ersten Seite freigegeben und eine neue kommt hinzu: kein Fehler, keine Doppelte.
        var ersteSeite = await leser.GefundeneListeAsync(welt.St, limit: "1");
        await welt.GibtFreiAsync(welt.St, ersteSeite.Zeilen[0].Aufgabe, null);
        var neue = await welt.NeueAufgabeAsync();
        await welt.LegeZeileAnAsync(neue, welt.Entw, "lauf-7", Jetzt.AddHours(-1));
        var nachFreigabe = await leser.GefundeneListeAsync(welt.St, nach: ersteSeite.Weiter!.AlsText(), limit: "5");
        Assert.That(nachFreigabe.Zeilen.Select(zeile => zeile.Aufgabe), Does.Not.Contain(ersteSeite.Zeilen[0].Aufgabe));
        Assert.That(nachFreigabe.Zeilen.Select(zeile => zeile.Aufgabe).Distinct().Count(), Is.EqualTo(nachFreigabe.Zeilen.Count));
    }

    [Test]
    public async Task B3_Wenn_ein_Cursor_aus_der_Liste_eines_anderen_Boards_oder_einer_fremden_Aufgabe_kommt_dann_liefert_er_nur_Zeilen_dieses_Boards_und_dieselbe_Anzahl()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        var zweite = await welt.NeueAufgabeAsync();
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Jetzt.AddHours(-5));
        await welt.LegeZeileAnAsync(zweite, welt.Entw, "lauf-7", Jetzt.AddHours(-1));
        await welt.LegeZeileAnAsync(welt.Gehalt, welt.Entw, "lauf-7", Jetzt.AddHours(-3));
        var ohneCursor = await leser.GefundeneListeAsync(welt.St);
        var mitGehalt = new Reservierungscursor(Jetzt.AddHours(-4).UtcTicks, welt.Gehalt).AlsText();
        var mitUnbekannt = new Reservierungscursor(Jetzt.AddHours(-4).UtcTicks, Guid.NewGuid()).AlsText();

        var fremderCursor = await leser.GefundeneListeAsync(welt.St, nach: new Reservierungscursor(Jetzt.AddHours(-3).UtcTicks, welt.Gehalt).AlsText());
        var gehaltCursor = await leser.GefundeneListeAsync(welt.St, nach: mitGehalt);
        var unbekanntCursor = await leser.GefundeneListeAsync(welt.St, nach: mitUnbekannt);

        Assert.That(ohneCursor.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(new[] { welt.Login, zweite }));
        Assert.That(fremderCursor.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(new[] { zweite }), "nach dieser Position, nur dieses Board");
        Assert.That(gehaltCursor.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(new[] { zweite }));
        Assert.That(unbekanntCursor.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(gehaltCursor.Zeilen.Select(zeile => zeile.Aufgabe)),
            "eine unbekannte Aufgabe im Cursor ergibt dieselbe Antwort wie eine fremde");
        Assert.That(new[] { fremderCursor.Anzahl, gehaltCursor.Anzahl, unbekanntCursor.Anzahl }, Has.All.EqualTo(ohneCursor.Anzahl), "die Anzahl hängt nie vom Cursor ab");
    }

    [Test]
    public async Task H2_Wenn_der_Beginn_genau_24_Stunden_oder_einen_Tick_weniger_zurueckliegt_dann_gilt_er_auf_allen_vier_Lesewegen_gleich_und_der_eine_Tick_ist_lebend()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        var nieReserviert = await welt.NeueAufgabeAsync();
        var vorher = (await leser.AlleKartenAsync(welt.Ei))[nieReserviert];
        var aufgabeGrenze = await welt.NeueAufgabeAsync();
        await welt.LegeZeileAnAsync(aufgabeGrenze, welt.Entw, "lauf-7", Jetzt.AddHours(-24));
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Jetzt.AddHours(-24).AddTicks(1));

        var karten = await leser.AlleKartenAsync(welt.Ei);
        var liste = await leser.GefundeneListeAsync(welt.Ei);
        var lesen = async (Guid aufgabe) => (await welt.LiestAsync(welt.Ei, aufgabe)).Kopf.Reservierung;
        var sicht = Reservierungsleser.KartenDerSicht(await leser.BoardAsync(welt.Ei, kartenProSpalte: "50")).ToDictionary(karte => karte.Aufgabe);

        Assert.That(await lesen(welt.Login), Is.Not.Null, "Aufgaben-Lesen: lebend");
        Assert.That(sicht[welt.Login].Reservierung, Is.Not.Null, "Boardsicht: lebend");
        Assert.That(karten[welt.Login].Reservierung, Is.Not.Null, "Kartenseiten: lebend");
        Assert.That(liste.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(new[] { welt.Login }), "Liste: lebend, die Grenze fehlt");
        Assert.That(await lesen(aufgabeGrenze), Is.Null, "Aufgaben-Lesen: genau 24 Stunden sind frei");
        Assert.That(sicht[aufgabeGrenze].Reservierung, Is.Null);
        Assert.That(karten[aufgabeGrenze].Reservierung, Is.Null);
        Assert.That(karten[aufgabeGrenze].Reservierung, Is.EqualTo(vorher.Reservierung), "abgelaufen liest sich wie nie reserviert, ohne Spur");
    }

    [Test]
    public async Task H3_Wenn_die_Person_umbenannt_wird_dann_zeigen_Karte_Liste_und_Aufgabe_das_heutige_Kuerzel()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Jetzt.AddHours(-1));

        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Person SET Kuerzel = N'entw2' WHERE Id = {welt.Entw.HandelndePersonId};");

        Assert.That((await leser.AlleKartenAsync(welt.Ei))[welt.Login].Reservierung!.Person.Kuerzel, Is.EqualTo("entw2"));
        Assert.That((await leser.GefundeneListeAsync(welt.Ei)).Zeilen[0].Reservierung.Person.Kuerzel, Is.EqualTo("entw2"));
        Assert.That((await welt.LiestAsync(welt.Ei, welt.Login)).Kopf.Reservierung!.Person.Kuerzel, Is.EqualTo("entw2"));
    }

    [Test]
    public async Task H1_Die_Antwortformen_tragen_genau_die_erlaubten_Felder_und_kein_internes()
    {
        await Task.CompletedTask;

        Assert.That(typeof(KanbanE.BL.Reservierungen.Reservierungsbild).GetProperties().Select(eigenschaft => eigenschaft.Name), Is.EquivalentTo(new[] { "Person", "Instanz", "Beginn", "LaeuftAb" }));
        Assert.That(typeof(KanbanE.BL.Reservierungen.Reservierungsperson).GetProperties().Select(eigenschaft => eigenschaft.Name), Is.EquivalentTo(new[] { "Kuerzel", "Name" }));
        Assert.That(typeof(Boardreservierung).GetProperties().Select(eigenschaft => eigenschaft.Name), Is.EquivalentTo(new[] { "Aufgabe", "Nummer", "Titel", "Reservierung" }));
    }

    [Test]
    public async Task C3_Wenn_eine_Spalte_mit_0_und_mit_3_reservierten_Karten_gelesen_wird_dann_braucht_sie_gleich_viele_Datenbankaufrufe()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        var weitere = new List<Guid> { await welt.NeueAufgabeAsync(), await welt.NeueAufgabeAsync() };
        var ohne = await leser.BoardAsync(welt.St, kartenProSpalte: "50");

        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Jetzt.AddHours(-1));
        foreach (var aufgabe in weitere)
        {
            await welt.LegeZeileAnAsync(aufgabe, welt.Entw, "lauf-7", Jetzt.AddHours(-1));
        }

        var mit = await leser.BoardAsync(welt.St, kartenProSpalte: "50");

        Assert.That(Reservierungsleser.KartenDerSicht(mit).Count(karte => karte.Reservierung is not null), Is.EqualTo(3), "Positivkontrolle: drei Schlösser");
        Assert.That(mit.Abfragen, Is.EqualTo(ohne.Abfragen), "kein zweiter Aufruf je Karte");
        Assert.That(mit.GelieferteZeilen, Is.EqualTo(ohne.GelieferteZeilen));
    }

    [TestCase("gesperrt")]
    [TestCase("vor-commit")]
    public async Task C5_Wenn_ein_Freigeben_die_Zeile_gesperrt_oder_schon_geloescht_haelt_dann_antworten_Boardsicht_Kartenseite_Liste_und_Aufgabe_ohne_zu_warten(string stelle)
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var gesehen = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;
        Task? lesen = null;
        Boardreservierungsergebnis.Gefunden? mittendrin = null;
        Func<CancellationToken, Task> lesenWaehrendDerSperre = async _ =>
        {
            lesen = Task.WhenAll(leser.AlleKartenAsync(welt.Ei), leser.GefundeneListeAsync(welt.Ei).ContinueWith(liste => mittendrin = liste.Result), welt.LiestAsync(welt.Ei, welt.Login), leser.BoardAsync(welt.Ei));
            await lesen.WaitAsync(TimeSpan.FromSeconds(20));
        };
        var haken = stelle == "gesperrt" ? new Reservierungshaken(NachDemGesperrtenLesen: lesenWaehrendDerSperre) : new Reservierungshaken(VorDemCommit: lesenWaehrendDerSperre);

        var freigabe = await welt.GibtFreiAsync(welt.St, welt.Login, null, haken, gesehen);

        Assert.That(freigabe, Is.TypeOf<Freigabeergebnis.Freigegeben>());
        Assert.That(lesen!.IsCompletedSuccessfully, Is.True, "alle vier Lesewege antworten, bevor das Freigeben weiterläuft (ADR-0031)");
        Assert.That(mittendrin!.Zeilen.Select(zeile => zeile.Aufgabe), Is.EqualTo(new[] { welt.Login }), "die Lesung sieht den Stand vor dem Commit, ohne zu warten");
    }

    [TestCase(null, "0")]
    [TestCase(null, "101")]
    [TestCase(null, "200")]
    [TestCase(null, "-1")]
    [TestCase(null, "+5")]
    [TestCase(null, "05")]
    [TestCase(null, "1e3")]
    [TestCase(null, "")]
    [TestCase(null, "x")]
    [TestCase(null, "9999999999999999999")]
    [TestCase("", null)]
    [TestCase("!!", null)]
    [TestCase("MS5hYmM", null)]
    [TestCase("zqx7cursor", null)]
    public async Task B1_B2_B5_Wenn_limit_oder_Cursor_nicht_der_Form_entsprechen_dann_ist_es_dieselbe_Leseform_Abweisung_fuer_jedes_Board_vor_der_Sicht(string? nach, string? limit)
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var leser = new Reservierungsleser(welt);

        var fuerEntwicklung = await leser.ListeAsync(welt.St, "entwicklung", nach, limit);
        var fuerPersonal = await leser.ListeAsync(welt.St, "personal", nach, limit);
        var fuerUnbekannt = await leser.ListeAsync(welt.St, "gibtsnicht", nach, limit);

        Assert.That(fuerEntwicklung, Is.TypeOf<Boardreservierungsergebnis.FalscheLeseform>());
        Assert.That(fuerPersonal, Is.EqualTo(fuerEntwicklung), "die Form hängt nie von Sicht oder Recht ab");
        Assert.That(fuerUnbekannt, Is.EqualTo(fuerEntwicklung));
    }

    [TestCase("1")]
    [TestCase("50")]
    [TestCase("100")]
    [TestCase(null)]
    public async Task B1_Wenn_limit_in_der_Spanne_liegt_oder_fehlt_dann_ist_die_Liste_gueltig(string? limit)
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();

        Assert.That(await new Reservierungsleser(welt).ListeAsync(welt.St, limit: limit), Is.TypeOf<Boardreservierungsergebnis.Gefunden>());
    }
}

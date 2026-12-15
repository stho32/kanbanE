using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ziehen;

// R00156, Angriffsmatrix I0038 (L1: der Interactor, Haken statt Threads): Besitz und Person (C3, C4, C6, C7), Spalten (D3, D5, D6, D10), Karte auf zwei Boards (H1, H3, H4),
// Wettlauf und Sperrfolge (B2–B6, B8, B12), Teilzustand (B10, B11). Jede Zeile prüft den Zustand der Datenbank vorher und nachher.
[TestFixture]
public sealed class AufgabeZiehenMatrixTests
{
    private const string Spalte = "Zu erledigen";

    [Test]
    public async Task C3_Dieselbe_Kennung_mit_anderer_Person_verlaengert_ohne_neue_Reservierungshistorie_und_die_Zustaendigen_wachsen_nur()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Reviewer, "In Arbeit", "Erledigt", "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.A));
        Assert.That(ergebnis.Art, Is.EqualTo(Reservierungsart.Verlaengert));
        Assert.That(ergebnis.Reservierung.Person.Kuerzel, Is.EqualTo("reviewer"), "die Person des Schlosses ist die zuletzt handelnde");
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1), "kein weiterer Eintrag „reserviert“");
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.zustaendige"), Is.EqualTo(2), "entw einmal, reviewer einmal");
        var zustaendige = await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"""
            SELECT STRING_AGG(p.Kuerzel, N',') WITHIN GROUP (ORDER BY p.Kuerzel)
              FROM dbo.AufgabeZustaendige z
              JOIN dbo.Person p ON p.Id = z.PersonId
             WHERE z.AufgabeId = '{welt.A}';
            """);
        Assert.That(zustaendige, Is.EqualTo("entw,reviewer"), "nichts früher Gesetztes wird überschrieben");
        Assert.That(await welt.ObersteAsync("Erledigt"), Is.EqualTo("A"));
    }

    [Test]
    public async Task C4_Ein_fremder_Agent_als_handelnde_Person_aendert_weder_Sicht_noch_Recht_und_die_Historie_nennt_den_Key_Eigentuemer()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var personal = welt.Welt.Lese.Personal;
        await welt.Welt.Lese.Welt.GewaehreAsync(personal, welt.Welt.Tk, 2);
        var fremdeKarte = await welt.Welt.Lese.LegeAnAsync(personal, "Nur Personal", Spalte);
        var stMitFremdemAgenten = welt.Welt.Entw with { Handelnde = welt.Welt.Rev.Handelnde };

        var aufPersonal = await welt.ZiehtAsync(stMitFremdemAgenten, Spalte, null, "lauf-7", personal.Slug);
        var aufEntwicklung = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(stMitFremdemAgenten, Spalte, null, "lauf-7");

        Assert.That(aufPersonal, Is.TypeOf<Ziehergebnis.OhneSichtbaresBoard>(), "Sicht und Recht sind die des Key-Eigentümers (st), nie die des Agenten (rev gehört tk)");
        Assert.That(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"""
            SELECT s.Name FROM dbo.Platz p JOIN dbo.Spalte s ON s.Id = p.SpalteId WHERE p.AufgabeId = '{fremdeKarte}' AND p.BoardId = {personal.Id};
            """), Is.EqualTo(Spalte));
        Assert.That(aufEntwicklung.Reservierung.Person.Kuerzel, Is.EqualTo("rev"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, $"""
            SELECT COUNT(*)
              FROM dbo.AufgabeEreignis e
              JOIN dbo.Person p ON p.Id = e.PersonId
             WHERE e.AufgabeId = '{welt.A}' AND e.BenutzerId = {welt.Welt.St.Id} AND p.Kuerzel = N'rev' AND e.Art IN (N'aufgabe.reserviert', N'aufgabe.zustaendige');
            """), Is.EqualTo(2), "die Historie trägt st als Benutzer und rev als Person (reserviert, zuständig)");
        Assert.That(await welt.ZustaendigeAsync(welt.A), Is.EqualTo(1));
    }

    [Test]
    public async Task C6_C7_Der_Besitz_ist_das_Paar_aus_Benutzer_und_Kennung_ein_Mensch_mit_Sitzung_und_ein_Key_mit_gleicher_Kennung_uebernehmen_nicht()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var vomMenschen = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Hu, Spalte, null, "lauf-7");
        Assert.That(vomMenschen.Reservierung.Person.Kuerzel, Is.EqualTo("hu"), "der Mensch ist selbst zuständig (Person des Benutzers)");
        var zeile = await welt.Welt.ZeileAsync();

        var keyVonSt = await welt.ZiehtAsync(welt.Welt.Entw, "In Arbeit", null, "lauf-7");
        var superadmin = await welt.ZiehtAsync(welt.Welt.Sa, "In Arbeit", null, "lauf-7");

        Assert.That(keyVonSt, Is.TypeOf<Ziehergebnis.NichtsFrei>(), "die Karte in „In Arbeit“ trägt das Schloss von hu: (st, lauf-7) ist ein anderes Paar");
        Assert.That(superadmin, Is.TypeOf<Ziehergebnis.NichtsFrei>(), "der Durchgriff gilt für Sicht und Recht, nie für den Besitz");
        Assert.That(((Ziehergebnis.NichtsFrei)keyVonSt).Kandidaten, Is.Zero, "der Vorfilter vergleicht das Paar wie der Versuch: die fremde Karte ist nie ein Kandidat");
        var ausErsterSpalte = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");
        Assert.That(ausErsterSpalte.Aufgabe, Is.EqualTo(welt.B), "die Karte A übernimmt keiner, auch wenn die Kennung gleich ist");
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(2));
        var aenderungA = await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"""
            SELECT CONCAT(BenutzerId, '|', PersonId, '|', Instanz)
              FROM dbo.AufgabeReservierung
             WHERE AufgabeId = '{welt.A}';
            """);
        Assert.That(aenderungA, Is.EqualTo($"{welt.Welt.Hu.Id}|{welt.Welt.Hu.HandelndePersonId}|lauf-7"));
        Assert.That(zeile, Does.StartWith($"{welt.Welt.Hu.Id}|"));

        var amSchluss = await welt.ZiehtAsync(welt.Welt.Sa, Spalte, null, "lauf-7");
        Assert.That(amSchluss, Is.TypeOf<Ziehergebnis.Gezogen>(), "der Superadmin hat Sicht und Recht per Durchgriff und zieht die übrige Karte");
        Assert.That(((Ziehergebnis.Gezogen)amSchluss).Aufgabe, Is.EqualTo(welt.C), "nie die Karte eines anderen Paares");
    }

    [Test]
    public async Task D3_Eine_gleichnamige_Spalte_eines_anderen_Boards_wird_nie_aufgeloest_und_ihre_Karten_bleiben_unberuehrt()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.RaeumeDieKartenAbAsync();
        var gehalt = welt.Welt.Gehalt;
        var vorher = await welt.Welt.AufgabenstandAsync(gehalt);

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.NichtsFrei>().And.Property("Kandidaten").EqualTo(0), "nur Karten der Spalte dieses Boards zählen");
        Assert.That(await welt.Welt.AufgabenstandAsync(gehalt), Is.EqualTo(vorher));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(0));
        Assert.That(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"""
            SELECT s.Name FROM dbo.Platz p JOIN dbo.Spalte s ON s.Id = p.SpalteId WHERE p.AufgabeId = '{gehalt}';
            """), Is.EqualTo(Spalte));
    }

    [Test]
    public async Task D5_Eine_entfernte_Spalte_ist_ungueltig_und_die_Folgespalte_ueberspringt_sie()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.Lese.Welt.EntferneSpalteAsync(welt.Welt.Lese.Entwicklung, "In Arbeit");

        var alsVon = await welt.ZiehtAsync(welt.Welt.Entw, "In Arbeit", null, "lauf-7");
        var alsNach = await welt.ZiehtAsync(welt.Welt.Entw, Spalte, "In Arbeit", "lauf-7");
        var ohneNach = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        Assert.That(alsVon, Is.TypeOf<Ziehergebnis.UngueltigeSpalte>());
        Assert.That(alsNach, Is.TypeOf<Ziehergebnis.UngueltigeSpalte>());
        Assert.That(ohneNach.Nach.Name, Is.EqualTo("Erledigt"), "ist „In Arbeit“ entfernt, landet die Karte ohne nach in „Erledigt“");
        Assert.That(await welt.SpalteAsync(welt.A), Is.EqualTo("Erledigt"));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(1), "die beiden Abweisungen schrieben nichts");
    }

    [Test]
    public async Task D6_nach_Erledigt_legt_die_Karte_zuoberst_dorthin_und_rueckwaerts_ist_erlaubt()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();

        var vorwaerts = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, "Erledigt", "lauf-7");
        var rueckwaerts = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, "Erledigt", Spalte, "lauf-7");

        Assert.That(vorwaerts.Aufgabe, Is.EqualTo(welt.A));
        Assert.That(vorwaerts.Nach.Name, Is.EqualTo("Erledigt"));
        Assert.That(rueckwaerts.Aufgabe, Is.EqualTo(welt.A), "die eigene Karte: verlängert, nicht übersprungen");
        Assert.That(await welt.ObersteAsync(Spalte), Is.EqualTo("A"), "zuoberst in der Zielspalte");
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task D10_Die_Spalten_werden_unter_Sperre_gelesen_ein_gleichzeitiges_Entfernen_der_Zielspalte_wartet_bis_der_Zug_fertig_ist()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        Task? entfernen = null;
        var warBeimAbschlussFertig = true;
        var haken = new Zughaken(NachDemPlatz: async _ =>
        {
            entfernen = welt.Welt.Lese.Welt.EntferneSpalteAsync(welt.Welt.Lese.Entwicklung, "In Arbeit");
            await Task.Delay(750);
            warBeimAbschlussFertig = entfernen.IsCompleted;
        });

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7", haken: haken);

        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.Gezogen>());
        Assert.That(warBeimAbschlussFertig, Is.False, "das Entfernen wartet auf die Sperre der Spalte, solange der Zug läuft (HOLDLOCK)");
        await entfernen!.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.That(await welt.SpalteAsync(welt.A), Is.EqualTo("In Arbeit"), "die Karte kam in die Spalte, die zur Zeit des Zuges aktiv war");
    }

    [Test]
    public async Task B12_Wird_das_Board_zwischen_Anfrage_und_Sperre_geloescht_oder_archiviert_oder_die_Zielspalte_entfernt_dann_404_bzw_nie_eine_entfernte_Spalte()
    {
        await using var geloescht = await Ziehwelt.AnlegenAsync();
        var gleichzeitigGeloescht = new Zughaken(VorDerBoardsperre: _ => geloescht.Welt.Lese.Welt.LoescheBoardAsync(geloescht.Welt.Lese.Entwicklung));
        var ergebnisGeloescht = await geloescht.ZiehtAsync(geloescht.Welt.Entw, Spalte, null, "lauf-7", haken: gleichzeitigGeloescht);

        await using var archiviert = await Ziehwelt.AnlegenAsync();
        var gleichzeitigArchiviert = new Zughaken(VorDerBoardsperre: _ => Datenbank.FuehreAusAsync(archiviert.Welt.Verbindung, $"""
            UPDATE dbo.Board
               SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {archiviert.Welt.St.Id}
             WHERE Id = {archiviert.Welt.Lese.Entwicklung.Id};
            """));
        var ergebnisArchiviert = await archiviert.ZiehtAsync(archiviert.Welt.Entw, Spalte, null, "lauf-7", haken: gleichzeitigArchiviert);

        await using var spalte = await Ziehwelt.AnlegenAsync();
        var gleichzeitigEntfernt = new Zughaken(VorDerBoardsperre: _ => spalte.Welt.Lese.Welt.EntferneSpalteAsync(spalte.Welt.Lese.Entwicklung, "In Arbeit"));
        var ergebnisSpalte = (Ziehergebnis.Gezogen)await spalte.ZiehtAsync(spalte.Welt.Entw, Spalte, null, "lauf-7", haken: gleichzeitigEntfernt);

        Assert.That(ergebnisGeloescht, Is.TypeOf<Ziehergebnis.OhneSichtbaresBoard>());
        Assert.That(ergebnisArchiviert, Is.TypeOf<Ziehergebnis.OhneSichtbaresBoard>());
        Assert.That(await geloescht.Welt.ZeilenAsync() + await archiviert.Welt.ZeilenAsync(), Is.Zero, "nichts reserviert");
        Assert.That(await geloescht.SpalteAsync(geloescht.A), Is.EqualTo(Spalte));
        Assert.That(await archiviert.SpalteAsync(archiviert.A), Is.EqualTo(Spalte));
        Assert.That(ergebnisSpalte.Nach.Name, Is.EqualTo("Erledigt"), "die Spalten werden nach der Sperre gelesen: nie in eine entfernte Spalte");
    }

    [Test]
    public async Task H1_Eine_Karte_auf_zwei_Boards_wechselt_nur_auf_dem_Zugboard_und_das_Schloss_gilt_fuer_beide()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var personal = welt.Welt.Lese.Personal;
        await welt.Welt.Lese.LegeAuchAufAsync(personal, Spalte, welt.A);
        var platzVorher = await PlatzAufAsync(welt, personal.Id, welt.A);
        var stand = await welt.StandAsync(welt.A);

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.A));
        Assert.That(ergebnis.Von.Name + ergebnis.Nach.Name, Is.EqualTo(Spalte + "In Arbeit"), "die Antwort nennt nur Spalten des Zugboards");
        Assert.That(await PlatzAufAsync(welt, personal.Id, welt.A), Is.EqualTo(platzVorher), "der Platz auf dem anderen Board ist unverändert");
        Assert.That(await welt.StandAsync(welt.A), Is.EqualTo(stand + 1));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(1), "Reservierung und Zuständige sind global");
    }

    [Test]
    public async Task H3_Eine_Karte_nur_auf_einem_anderen_Board_wird_nie_gewaehlt()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.RaeumeDieKartenAbAsync();
        var platzVorher = await PlatzAufAsync(welt, welt.Welt.Lese.Personal.Id, welt.Welt.Gehalt);

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.NichtsFrei>());
        Assert.That(await PlatzAufAsync(welt, welt.Welt.Lese.Personal.Id, welt.Welt.Gehalt), Is.EqualTo(platzVorher));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task H4_Das_Recht_bearbeiten_gilt_fuer_das_Board_des_Slugs_nicht_fuer_irgendein_Board_der_Karte()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var personal = welt.Welt.Lese.Personal;
        await welt.Welt.Lese.Welt.GewaehreAsync(personal, welt.Welt.Ei, 2);
        await welt.Welt.Lese.LegeAuchAufAsync(personal, Spalte, welt.A);
        var stand = await welt.Welt.AufgabenstandAsync(welt.A);

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Ei, Spalte, null, "lauf-7");

        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.OhneBearbeitungsrecht>());
        Assert.That(await welt.SpalteAsync(welt.A), Is.EqualTo(Spalte));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.Welt.AufgabenstandAsync(welt.A), Is.EqualTo(stand));
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task B2_Zwei_gleichzeitige_Zuege_um_zwei_freie_Karten_bekommen_verschiedene_Karten()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{welt.C}';");

        var ergebnisse = await Task.WhenAll(
            welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7"),
            welt.ZiehtAsync(welt.Welt.Rev, Spalte, null, "lauf-8"));

        var karten = ergebnisse.OfType<Ziehergebnis.Gezogen>().Select(gezogen => gezogen.Aufgabe).ToList();
        Assert.That(karten, Is.EquivalentTo(new[] { welt.A, welt.B }), "beide 200 mit verschiedenen Karten, keine doppelt");
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(2));
    }

    [Test]
    public async Task B3_B4_Dieselbe_Instanz_zweimal_gleichzeitig_und_nacheinander_bekommt_nie_dieselbe_Karte_zweimal()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();

        var gleichzeitig = await Task.WhenAll(
            welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7"),
            welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7"));
        var nacheinander = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");

        var karten = gleichzeitig.OfType<Ziehergebnis.Gezogen>().Select(gezogen => gezogen.Aufgabe).Append(nacheinander.Aufgabe).ToList();
        Assert.That(karten, Is.EquivalentTo(new[] { welt.A, welt.B, welt.C }), "drei Züge, drei verschiedene Karten, nie die Karte aus „In Arbeit“ ein zweites Mal");
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(3));
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(3), "je Karte genau ein Eintrag");
    }

    [Test]
    public async Task B5_Fuegt_eine_zweite_Instanz_die_Zeile_zwischen_Aenderung_und_Einfuegen_ein_dann_ist_das_Rennen_verloren_und_nie_ein_Fehler()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId IN ('{welt.B}', '{welt.C}');");
        var einmal = false;
        var haken = new Reservierungshaken(NachDemUpdate: async _ =>
        {
            if (!einmal)
            {
                einmal = true;
                await welt.Welt.LegeZeileAnAsync(welt.A, welt.Welt.Rev, "lauf-8", Reservierungswelt.Jetzt);
            }
        });

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7", reservierungen: new ReservierungRepository(haken));

        Assert.That(einmal, Is.True, "Positivkontrolle: der Haken lief");
        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.NichtsFrei>());
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.Welt.ZeileAsync(), Does.StartWith($"{welt.Welt.Tk.Id}|"), "die Reservierung gehört dem Gewinner");
        Assert.That(await welt.SpalteAsync(welt.A), Is.EqualTo(Spalte));
        Assert.That(await welt.ZustaendigeAsync(welt.A), Is.Zero);
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task B6_Waehlt_ein_zweiter_Zieher_dieselbe_Karte_auf_einem_anderen_Board_und_verliert_dann_nimmt_er_die_naechste_und_der_Platz_bleibt()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var personal = welt.Welt.Lese.Personal;
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{welt.Welt.Gehalt}';");
        await welt.Welt.Lese.LegeAuchAufAsync(personal, Spalte, welt.A);
        var platzVorher = await PlatzAufAsync(welt, personal.Id, welt.A);
        var erster = default(Ziehergebnis);
        var einmal = false;
        var haken = new Zughaken(NachDemVorfilter: async _ =>
        {
            if (!einmal)
            {
                einmal = true;
                erster = await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7");
            }
        });

        var zweiter = await welt.ZiehtAsync(welt.Welt.Sa, Spalte, null, "lauf-9", personal.Slug, haken);

        Assert.That(erster, Is.TypeOf<Ziehergebnis.Gezogen>().And.Property("Aufgabe").EqualTo(welt.A));
        Assert.That(zweiter, Is.TypeOf<Ziehergebnis.NichtsFrei>(), "die Karte gehört dem Gewinner; auf Personal gibt es keine zweite");
        Assert.That(await PlatzAufAsync(welt, personal.Id, welt.A), Is.EqualTo(platzVorher), "der Platz des Verlierers auf seinem Board ist unverändert");
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task B8_Haelt_ein_Sammelaufruf_die_naechste_Karte_und_wartet_auf_die_gehaltene_dann_ueberspringt_der_Zug_sie_sofort_und_beide_enden_ohne_Verklemmung()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var (oben, zweite) = await OrdneNachSqlIdAsync(welt);
        Task<Sammelaenderungsergebnis>? sammeln = null;
        var versuche = 0;
        var haken = new Zughaken(
            NachDemVorfilter: async _ =>
            {
                versuche++;
                if (versuche == 1)
                {
                    await welt.Welt.LegeZeileAnAsync(oben, welt.Welt.Rev, "lauf-8", Reservierungswelt.Jetzt);
                }
            },
            NachDerAufgabensperre: async (nummer, _) =>
            {
                if (nummer != 1)
                {
                    return;
                }

                var koerper = Sammelwelt.Koerper((oben, Sammelwelt.Titel("Sammelt")), (zweite, Sammelwelt.Titel("Sammelt auch")));
                var aufruf = new AufgabenGesammeltAendern(welt.Welt.Verbindung, welt.Welt.Uhr, welt.Welt.Verteiler);
                sammeln = Task.Run(() => aufruf.AusfuehrenAsync(welt.Welt.St, System.Text.Encoding.UTF8.GetBytes(koerper)));
                await WarteBisJemandWartetAsync(welt.Welt.Verbindung);
            });
        var zeit = System.Diagnostics.Stopwatch.StartNew();

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7", haken: haken);

        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.Gezogen>().And.Property("Aufgabe").EqualTo(welt.C), "die gehaltene Karte wird wie eine fremd reservierte übersprungen: der Zug bekommt die nächste");
        Assert.That(zeit.Elapsed, Is.LessThan(TimeSpan.FromSeconds(4)), "der Zug wartete nicht auf die gehaltene Zeile (eine Verklemmung würde erst nach Sekunden aufgelöst)");
        var gesammelt = await sammeln!.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.That(gesammelt, Is.TypeOf<Sammelaenderungsergebnis.Geaendert>(), "der Sammelaufruf endet nach dem Zug mit 200, nie mit Konflikt oder Verklemmung");
        Assert.That(await Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"SELECT Titel FROM dbo.Aufgabe WHERE Id = '{zweite}';"), Is.EqualTo("Sammelt auch"));
    }

    [Test]
    public async Task B8_Haelt_nur_ein_kurzer_Schreiber_die_erste_Karte_dann_wartet_der_Zug_und_bekommt_sie()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await using var schreiber = new SqlConnection(welt.Welt.Verbindung);
        await schreiber.OpenAsync();
        await using var transaktion = schreiber.BeginTransaction();
        await using (var sperre = schreiber.CreateCommand())
        {
            sperre.Transaction = transaktion;
            sperre.CommandText = $"SELECT Version FROM dbo.Aufgabe WITH (UPDLOCK, ROWLOCK) WHERE Id = '{welt.A}';";
            await sperre.ExecuteScalarAsync();
        }

        var zug = Task.Run(() => welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7"));
        await Task.Delay(1500);
        var warFertig = zug.IsCompleted;
        await transaktion.CommitAsync();

        var ergebnis = await zug.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.That(warFertig, Is.False, "die erste Aufgabensperre wartet");
        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.Gezogen>().And.Property("Aufgabe").EqualTo(welt.A), "nach der Freigabe bekommt der Zug die erste Karte, nicht die zweite");
    }

    [TestCase("NachDenZustaendigen")]
    [TestCase("NachDerHistorie")]
    [TestCase("VorDemCommit")]
    public async Task B10_B11_Bricht_der_Zug_an_irgendeiner_Stelle_ab_dann_ist_alles_unveraendert_und_nichts_wurde_gemeldet(string stelle)
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        Func<CancellationToken, Task> wirft = _ => throw new InvalidOperationException("Absturz");
        var haken = stelle switch
        {
            "NachDenZustaendigen" => new Zughaken(NachDenZustaendigen: wirft),
            "NachDerHistorie" => new Zughaken(NachDerHistorie: wirft),
            _ => new Zughaken(VorDemCommit: wirft)
        };
        var stand = await welt.StandAsync(welt.A);
        var wechsel = await welt.WechselAsync();

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.ZiehtAsync(welt.Welt.Entw, Spalte, null, "lauf-7", haken: haken));

        Assert.That(await welt.SpalteAsync(welt.A), Is.EqualTo(Spalte));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.Zero, "kein Schloss ohne Platzwechsel");
        Assert.That(await welt.ZustaendigeAsync(welt.A), Is.Zero);
        Assert.That(await welt.StandAsync(welt.A), Is.EqualTo(stand));
        Assert.That(await welt.WechselAsync(), Is.EqualTo(wechsel));
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.reserviert") + await welt.Welt.HistorieAsync("aufgabe.zustaendige"), Is.Zero);
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
    }

    // Die Karte mit der größeren SQL-Id liegt oben, die mit der kleineren darunter: der Sammelaufruf sperrt aufsteigend nach der SQL-Id, also zuerst die untere.
    private static async Task<(Guid Oben, Guid Zweite)> OrdneNachSqlIdAsync(Ziehwelt welt)
    {
        var a = new System.Data.SqlTypes.SqlGuid(welt.A);
        var b = new System.Data.SqlTypes.SqlGuid(welt.B);
        var obenIstA = a.CompareTo(b) > 0;
        var oben = obenIstA ? welt.A : welt.B;
        var zweite = obenIstA ? welt.B : welt.A;
        await welt.OrdneAsync(oben, zweite, welt.C);
        return (oben, zweite);
    }

    // Wartet, bis eine zweite Verbindung dieser Datenbank auf eine Sperre wartet (der Sammelaufruf hält die untere Karte und wartet auf die obere des Zuges).
    private static async Task WarteBisJemandWartetAsync(string verbindung)
    {
        var ende = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < ende)
        {
            var wartende = await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id > 0 AND database_id = DB_ID();");
            if (wartende > 0)
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("Der Sammelaufruf wartete nie auf die Sperre des Zuges: der Aufbau der Probe stimmt nicht.");
    }

    private static Task<string> PlatzAufAsync(Ziehwelt welt, int boardId, Guid aufgabe) =>
        Datenbank.LiesWertAsync(welt.Welt.Verbindung, $"SELECT CONCAT(SpalteId, '|', Position) FROM dbo.Platz WHERE BoardId = {boardId} AND AufgabeId = '{aufgabe}';")
            .ContinueWith(aufgabeText => (string)aufgabeText.Result!);
}

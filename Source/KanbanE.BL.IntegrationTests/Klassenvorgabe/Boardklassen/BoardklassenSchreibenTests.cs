using System.Text.Json;
using KanbanE.BL.Boards;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Boardklassen;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe.Boardklassen;

// B1258, B1260, B1261 (ADR-0082 Entscheidung 4, N1, N2): Anlegen, Ändern und Entfernen eigener Klassen — die Zeile, die Identität, das Ereignis, der Weckruf und was bei
// jeder Abweisung nicht geschrieben wird.
[TestFixture]
public sealed class BoardklassenSchreibenTests
{
    [Test]
    public async Task Wenn_eine_neue_Klasse_angelegt_wird_dann_steht_sie_am_Ende_die_Identitaet_nennt_den_Einfuehrenden_und_ein_Ereignis_mit_Weckruf_folgt_dem_Commit()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.LegeAnAsync("entwicklung", "risiko", "Risiko", "orange");

        Assert.That(ergebnis, Is.EqualTo(new Boardklassenergebnis.Angelegt(board.Id, Klassenwelt.Risiko)));
        Assert.That((Klasse[])[.. await welt.LiesAsync(board.Id)], Is.EqualTo(new[] { Bug, Feature, Klassenwelt.Risiko }), "ans Ende");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Klasse WHERE Schluessel = N'risiko' AND ErstmalsVonBenutzerId = {welt.Mi.Id};"), Is.EqualTo(1));
        var ereignisse = await EreignisseAsync(welt, board.Id, EreignisRepository.KlasseAngelegt);
        Assert.That(ereignisse, Has.Count.EqualTo(1));
        Assert.That(ereignisse[0].Neu, Does.Contain("\"klasseId\"").And.Contain("Risiko"), "im Verlauf stehen die Werte, per klasseId");
        var weckruf = welt.Verteiler.Meldungen.Single();
        Assert.That((weckruf.WarSichtbar, weckruf.Ereignis.Art), Is.EqualTo((true, EreignisRepository.KlasseAngelegt)), "nach dem Commit");
    }

    [Test]
    public async Task Wenn_der_Schluessel_schon_bekannt_ist_dann_bekommt_die_Klasse_dieselbe_Identitaet_und_der_Einfuehrende_bleibt()
    {
        await using var welt = await EigeneAsync();
        await welt.BoardAsync("Entwicklung");
        var betrieb = await welt.BoardAsync("Betrieb");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        await welt.SetzeQuelleAsync("betrieb", "eigene");
        await welt.LegeAnAsync("entwicklung", "risiko", "Risiko", "orange");
        await welt.Welt.GewaehreAsync(betrieb, welt.Welt.Jb, 3);

        await welt.LegeAnAsync("betrieb", "risiko", "Risiko im Betrieb", "red", await WerAsync(welt, "jb"));

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Klasse WHERE Schluessel = N'risiko';"), Is.EqualTo(1), "eine Identität");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Klasse WHERE Schluessel = N'risiko' AND ErstmalsVonBenutzerId = {welt.Mi.Id};"), Is.EqualTo(1),
            "der erste Einführende bleibt");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(DISTINCT KlasseId) FROM dbo.BoardKlasse WHERE KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = N'risiko');"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardKlasse WHERE BoardId = {betrieb.Id};"), Is.EqualTo(3));
        Assert.That(welt.Welt.Jb.Id, Is.Not.EqualTo(welt.Mi.Id));
    }

    [Test]
    public async Task Wenn_unter_keine_angelegt_wird_dann_wird_die_Quelle_eigene_mit_genau_dieser_Klasse_und_unter_vorgabe_wird_nichts_geschrieben()
    {
        await using var welt = await EigeneAsync();
        var keine = await welt.BoardAsync("Keine");
        var folgt = await welt.BoardAsync("Folgt");
        await welt.WaehleDirektAsync(keine.Id, Klassenquelle.Keine);
        var vorher = await welt.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        var unterVorgabe = await welt.LegeAnAsync("folgt", "risiko", "Risiko", "orange");

        Assert.That(unterVorgabe, Is.EqualTo(new Boardklassenergebnis.VorgabeGilt(folgt.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher), "die Abweisung schreibt nichts");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);

        var unterKeine = await welt.LegeAnAsync("keine", "risiko", "Risiko", "orange");

        Assert.That(unterKeine, Is.InstanceOf<Boardklassenergebnis.Angelegt>());
        var liste = await welt.LiesAsync(keine.Id);
        Assert.That((liste.Quelle, (Klasse[])[.. liste]), Is.EqualTo((Klassenquelle.Eigene, new[] { Klassenwelt.Risiko })));
    }

    [TestCase(1)]
    [TestCase(10)]
    [TestCase(49)]
    public async Task Wenn_ein_Board_n_eigene_Klassen_hat_dann_gelingt_das_Anlegen_bis_zur_50_und_die_51_ist_zu_viele(int vorhanden)
    {
        await using var welt = await Klassenwelt.MitVorgabeAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.WaehleDirektAsync(board.Id, Klassenquelle.Eigene);
        await welt.FuehreSchluesselDirektEinAsync("k", vorhanden, null);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT {board.Id}, Id, CONCAT(N'Klasse ', Id), 'red', ROW_NUMBER() OVER (ORDER BY Id), SYSDATETIMEOFFSET(), {welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Mi.Id}
                   FROM dbo.Klasse;
            """);
        var rest = 50 - vorhanden;
        for (var nr = 0; nr < rest; nr++)
        {
            Assert.That(await welt.LegeAnAsync("entwicklung", $"n{nr}", $"Neu {nr}", "green"), Is.InstanceOf<Boardklassenergebnis.Angelegt>(), $"Nr. {vorhanden + nr + 1}");
        }

        var vorher = await welt.ZeilenallerTabellenAsync();
        var einundfuenfzigste = await welt.LegeAnAsync("entwicklung", "zuviel", "Zu viel", "green");

        Assert.That(einundfuenfzigste, Is.EqualTo(new Boardklassenergebnis.ZuViele(board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_Schluessel_oder_Bezeichnung_vergeben_sind_dann_wird_abgewiesen_und_die_Bezeichnung_gilt_ohne_Gross_und_Klein()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        var vorher = await welt.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        var gleicherSchluessel = await welt.LegeAnAsync("entwicklung", "bug", "Anders", "green");
        var gleicheBezeichnung = await welt.LegeAnAsync("entwicklung", "neu", "FEHLER", "green");

        Assert.That((gleicherSchluessel, gleicheBezeichnung), Is.EqualTo((new Boardklassenergebnis.SchluesselVergeben(board.Id), new Boardklassenergebnis.BezeichnungVergeben(board.Id))));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty, "kein Weckruf");
    }

    [Test]
    public async Task Wenn_die_Werte_ungueltig_sind_dann_wird_je_Feld_abgewiesen_bevor_etwas_gesperrt_oder_geschrieben_wird()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        var vorher = await welt.ZeilenallerTabellenAsync();

        var ergebnisse = new[]
        {
            await welt.LegeAnAsync("entwicklung", "BUG", "X", "red"),
            await welt.LegeAnAsync("entwicklung", "none", "X", "red"),
            await welt.LegeAnAsync("entwicklung", new string('a', 25), "X", "red"),
            await welt.LegeAnAsync("entwicklung", "ok", "", "red"),
            await welt.LegeAnAsync("entwicklung", "ok", "Zwei\nZeilen", "red"),
            await welt.LegeAnAsync("entwicklung", "ok", new string('x', 61), "red"),
            await welt.LegeAnAsync("entwicklung", "ok", "X", "lila"),
            await welt.LegeAnMitThemenAsync("entwicklung", "ok", "X", "#808080", Klassenwelt.StrengeThemen),
            await welt.LegeAnAsync("entwicklung", null, "X", "red")
        };

        Assert.That(ergebnisse, Is.EqualTo(new Boardklassenergebnis[]
        {
            new Boardklassenergebnis.SchluesselAbgewiesen(board.Id, "klasse.schluessel-ungueltig"),
            new Boardklassenergebnis.SchluesselAbgewiesen(board.Id, "klasse.schluessel-reserviert"),
            new Boardklassenergebnis.SchluesselAbgewiesen(board.Id, "klasse.schluessel-ungueltig"),
            new Boardklassenergebnis.BezeichnungAbgewiesen(board.Id),
            new Boardklassenergebnis.BezeichnungAbgewiesen(board.Id),
            new Boardklassenergebnis.BezeichnungAbgewiesen(board.Id),
            new Boardklassenergebnis.FarbeAbgewiesen(board.Id, "klasse.farbe-ungueltig"),
            new Boardklassenergebnis.FarbeAbgewiesen(board.Id, "klasse.farbe-kontrast"),
            new Boardklassenergebnis.AngabeFehlt(board.Id)
        }));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_ein_Benutzer_100_Schluessel_eingefuehrt_hat_dann_scheitert_ein_neuer_Schluessel_ein_bekannter_gelingt_und_die_Zaehlung_ueberlebt_das_Loeschen_des_Boards()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        await welt.FuehreSchluesselDirektEinAsync("e", 100, welt.Mi.Id);

        var neuerSchluessel = await welt.LegeAnAsync("entwicklung", "ganz-neu", "Ganz neu", "green");
        var bekannt = await welt.LegeAnAsync("entwicklung", "e1", "Bekannt", "green");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardKlasse WHERE BoardId = {board.Id}; UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {board.Id};");
        var anderesBoard = await welt.BoardAsync("Zweites");
        await welt.SetzeQuelleAsync("zweites", "eigene");
        var nachDemLoeschen = await welt.LegeAnAsync("zweites", "wieder-neu", "Wieder neu", "green");

        Assert.That((neuerSchluessel, bekannt.GetType(), nachDemLoeschen), Is.EqualTo((new Boardklassenergebnis.Erschoepft(board.Id), typeof(Boardklassenergebnis.Angelegt), new Boardklassenergebnis.Erschoepft(anderesBoard.Id))));
    }

    [Test]
    public async Task Wenn_dieselbe_Klasse_gleichzeitig_auf_zwei_Boards_angelegt_wird_dann_gelingen_beide_mit_einer_Identitaet_und_auf_einem_Board_nur_eine()
    {
        await using var welt = await EigeneAsync();
        await welt.BoardAsync("Alpha");
        await welt.BoardAsync("Beta");
        await welt.SetzeQuelleAsync("alpha", "eigene");
        await welt.SetzeQuelleAsync("beta", "eigene");

        var zweiBoards = await Task.WhenAll(welt.LegeAnAsync("alpha", "qa", "QA", "green"), welt.LegeAnAsync("beta", "qa", "QA", "green"));
        var einBoard = await Task.WhenAll(welt.LegeAnAsync("alpha", "qb", "QB", "green"), welt.LegeAnAsync("alpha", "qb", "QB zwei", "green"));

        Assert.That(zweiBoards, Has.All.InstanceOf<Boardklassenergebnis.Angelegt>());
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Klasse WHERE Schluessel = N'qa';"), Is.EqualTo(1), "eine Identität");
        Assert.That(einBoard.Count(e => e is Boardklassenergebnis.Angelegt), Is.EqualTo(1));
        Assert.That(einBoard.Count(e => e is Boardklassenergebnis.SchluesselVergeben), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_eine_Klasse_geaendert_wird_dann_aendert_sich_nur_diese_Zeile_in_Bezeichnung_Farbe_und_Audit_und_der_Verlauf_haelt_alt_und_neu()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        var zeilenVorher = await ZeilenOhneAuditAsync(welt, board.Id);
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.AendereAsync("entwicklung", "bug", "Defekt", "teal");

        Assert.That(ergebnis, Is.EqualTo(new Boardklassenergebnis.Geaendert(board.Id, new Klasse("bug", "Defekt", "teal"))));
        Assert.That((Klasse[])[.. await welt.LiesAsync(board.Id)], Is.EqualTo(new[] { new Klasse("bug", "Defekt", "teal"), Feature }));
        Assert.That(await ZeilenOhneAuditAsync(welt, board.Id), Is.EqualTo(zeilenVorher.Replace("Fehler:red", "Defekt:teal")), "Position und Identität bleiben");
        var verlauf = await EreignisseAsync(welt, board.Id, EreignisRepository.KlasseGeaendert);
        var (alt, neu) = verlauf.Single();
        Assert.That(alt, Does.Contain("Fehler"));
        Assert.That(neu, Does.Contain("Defekt"));
        Assert.That(welt.Verteiler.Meldungen.Single().Ereignis.Art, Is.EqualTo(EreignisRepository.KlasseGeaendert));
    }

    [Test]
    public async Task Wenn_eine_Klasse_mit_denselben_Werten_geaendert_wird_dann_antwortet_es_ohne_Schreiben_ohne_Ereignis_und_ohne_Weckruf()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        var vorher = await welt.ZustandAsync(board.Id);
        var tabellen = await welt.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.AendereAsync("entwicklung", "bug", "Fehler", "red");

        Assert.That(ergebnis, Is.EqualTo(new Boardklassenergebnis.Unveraendert(board.Id, Bug)));
        Assert.That((await welt.ZustandAsync(board.Id), await welt.ZeilenallerTabellenAsync()), Is.EqualTo((vorher, tabellen)));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_Mensch_nur_ein_Feld_aendert_dann_bleibt_das_andere_wie_eine_andere_Sitzung_es_gespeichert_hat_und_dasselbe_Feld_zweimal_ist_ein_Konflikt()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        await welt.AendereAsync("entwicklung", "bug", "Fehler", "teal");
        var gesehen = new Klassenerwartung("Fehler", "red");

        var nurName = await welt.AendereAsync("entwicklung", "bug", "Defekt", "red", gesehen: gesehen);
        var nurFarbe = await welt.AendereAsync("entwicklung", "feature", "Funktion", "blue", gesehen: new Klassenerwartung("Funktion", "#b04a8c"));
        var vorKonflikt = await welt.ZeilenallerTabellenAsync();
        var nameKonflikt = await welt.AendereAsync("entwicklung", "bug", "Mangel", "red", gesehen: gesehen);
        var farbeKonflikt = await welt.AendereAsync("entwicklung", "bug", "Fehler", "orange", gesehen: gesehen);
        var nachKonflikt = await welt.ZeilenallerTabellenAsync();
        var nichtsAngefasst = await welt.AendereAsync("entwicklung", "bug", "Fehler", "red", gesehen: gesehen);
        var ohneErwartung = await welt.AendereAsync("entwicklung", "bug", "Mangel", "red");

        Assert.That(nurName, Is.EqualTo(new Boardklassenergebnis.Geaendert(board.Id, new Klasse("bug", "Defekt", "teal"))), "die Farbe der anderen Sitzung bleibt");
        Assert.That(nurFarbe, Is.EqualTo(new Boardklassenergebnis.Geaendert(board.Id, new Klasse("feature", "Funktion", "blue"))));
        Assert.That((nameKonflikt, farbeKonflikt), Is.EqualTo((new Boardklassenergebnis.KlasseGeaendert(board.Id), new Boardklassenergebnis.KlasseGeaendert(board.Id))),
            "ein Feld, das beide geändert haben, überschreibt keiner blind");
        Assert.That(nachKonflikt, Is.EqualTo(vorKonflikt), "ein Konflikt schreibt nichts");
        Assert.That(nichtsAngefasst, Is.EqualTo(new Boardklassenergebnis.Unveraendert(board.Id, new Klasse("bug", "Defekt", "teal"))), "nichts angefasst: es gilt, was gespeichert ist");
        Assert.That(ohneErwartung, Is.EqualTo(new Boardklassenergebnis.Geaendert(board.Id, new Klasse("bug", "Mangel", "red"))), "ohne Erwartung bindet sich der Aufrufer nicht");
    }

    [Test]
    public async Task Wenn_die_Klasse_nicht_mehr_so_ist_wie_gesehen_dann_bleibt_sie_beim_Entfernen_und_nichts_wird_geschrieben()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        var vorher = await welt.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        var andererName = await welt.EntferneAsync("entwicklung", "bug", gesehen: new Klassenerwartung("Anders", null));
        var andereFarbe = await welt.EntferneAsync("entwicklung", "bug", gesehen: new Klassenerwartung("Fehler", "blue"));
        var andereSchreibweise = await welt.EntferneAsync("entwicklung", "bug", gesehen: new Klassenerwartung("FEHLER", "red"));

        Assert.That((andererName, andereFarbe, andereSchreibweise), Is.EqualTo((
            new Boardklassenergebnis.KlasseGeaendert(board.Id), new Boardklassenergebnis.KlasseGeaendert(board.Id), new Boardklassenergebnis.KlasseGeaendert(board.Id))));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);

        var wieGesehen = await welt.EntferneAsync("entwicklung", "bug", gesehen: new Klassenerwartung("Fehler", "RED"));
        Assert.That(wieGesehen, Is.EqualTo(new Boardklassenergebnis.Entfernt(board.Id, "bug")));
    }

    [Test]
    public async Task Wenn_die_Bezeichnung_einer_anderen_Klasse_gewaehlt_wird_dann_409_aber_die_eigene_darf_ihre_Schreibweise_aendern()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");

        var fremde = await welt.AendereAsync("entwicklung", "bug", "funktion", "red");
        var eigene = await welt.AendereAsync("entwicklung", "bug", "fehler", "red");

        Assert.That((fremde, eigene.GetType()), Is.EqualTo((new Boardklassenergebnis.BezeichnungVergeben(board.Id), typeof(Boardklassenergebnis.Geaendert))));
    }

    [Test]
    public async Task Wenn_eine_Klasse_entfernt_wird_dann_geht_nur_die_Zeile_die_Karte_behaelt_den_Schluessel_und_die_letzte_laesst_eigene_leer_stehen()
    {
        await using var welt = await EigeneAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        var karte = Guid.NewGuid();
        await welt.Welt.PlatziereAsync(board, "Zu erledigen", 1024, karte);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Aufgabe SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = N'feature') WHERE Id = '{karte}';");
        var aufgabenVorher = await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CONCAT(Id, KlasseId, GeaendertAm, Version), ',') FROM dbo.Aufgabe;");
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.EntferneAsync("entwicklung", "feature");

        Assert.That(ergebnis, Is.EqualTo(new Boardklassenergebnis.Entfernt(board.Id, "feature")));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CONCAT(Id, KlasseId, GeaendertAm, Version), ',') FROM dbo.Aufgabe;"), Is.EqualTo(aufgabenVorher), "Karten ändern sich nie");
        Assert.That(welt.Verteiler.Meldungen.Single().Ereignis.Art, Is.EqualTo(EreignisRepository.KlasseEntfernt));
        Assert.That(await welt.EntferneAsync("entwicklung", "feature"), Is.EqualTo(new Boardklassenergebnis.KlasseUnbekannt(board.Id)), "ein zweites Entfernen");

        await welt.EntferneAsync("entwicklung", "bug");

        var liste = await welt.LiesAsync(board.Id);
        Assert.That((liste.Quelle, liste.Anzahl), Is.EqualTo((Klassenquelle.Eigene, 0)), "nie still `keine`");
    }

    [Test]
    public async Task Wenn_die_Quelle_vorgabe_gilt_oder_keine_ist_dann_gelten_Aendern_und_Entfernen_als_vorgabe_gilt_bzw_unbekannt_und_schreiben_nichts()
    {
        await using var welt = await EigeneAsync();
        var folgt = await welt.BoardAsync("Folgt");
        var keine = await welt.BoardAsync("Keine");
        await welt.WaehleDirektAsync(keine.Id, Klassenquelle.Keine);
        var vorher = await welt.ZeilenallerTabellenAsync();

        var ergebnisse = new[]
        {
            await welt.AendereAsync("folgt", "bug", "Defekt", "teal"),
            await welt.EntferneAsync("folgt", "bug"),
            await welt.AendereAsync("keine", "bug", "Defekt", "teal"),
            await welt.EntferneAsync("keine", "bug")
        };

        Assert.That(ergebnisse, Is.EqualTo(new Boardklassenergebnis[]
        {
            new Boardklassenergebnis.VorgabeGilt(folgt.Id), new Boardklassenergebnis.VorgabeGilt(folgt.Id),
            new Boardklassenergebnis.KlasseUnbekannt(keine.Id), new Boardklassenergebnis.KlasseUnbekannt(keine.Id)
        }));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_ein_Benutzer_20_Runden_50_anlegt_und_50_entfernt_dann_fuehrt_er_hoechstens_100_Identitaeten_ein()
    {
        await using var welt = await EigeneAsync();
        await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "DELETE FROM dbo.BoardKlasse;");

        for (var runde = 0; runde < 20; runde++)
        {
            var angelegt = new List<string>();
            for (var nr = 0; nr < 50; nr++)
            {
                var schluessel = $"r{runde}-{nr}";
                var ergebnis = await welt.LegeAnAsync("entwicklung", schluessel, $"Klasse {runde}-{nr}", "green");
                if (ergebnis is Boardklassenergebnis.Angelegt)
                {
                    angelegt.Add(schluessel);
                }
            }

            foreach (var schluessel in angelegt)
            {
                await welt.EntferneAsync("entwicklung", schluessel);
            }
        }

        Assert.That(await welt.EingefuehrtVonAsync(welt.Mi.Id), Is.EqualTo(100), "die Identitäten bleiben gezählt, auch nach dem Entfernen; nie mehr als 100");
    }

    private static async Task<Klassenwelt> EigeneAsync() => await Klassenwelt.MitBugUndFeatureAsync();

    private static async Task<KanbanE.BL.Benutzer.AngemeldeterBenutzer> WerAsync(Klassenwelt welt, string wer) => await Task.FromResult(wer == "jb" ? welt.Welt.Jb : welt.Mi);

    private static async Task<string> ZeilenOhneAuditAsync(Klassenwelt welt, int boardId) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(bk.KlasseId, ':', bk.Position, ':', bk.Bezeichnung COLLATE DATABASE_DEFAULT, ':', bk.Farbe) , ';') WITHIN GROUP (ORDER BY bk.Position)
              FROM dbo.BoardKlasse bk
             WHERE bk.BoardId = {boardId};
            """))!;

    private static async Task<List<(string Alt, string Neu)>> EreignisseAsync(Klassenwelt welt, int boardId, string art)
    {
        var zeilen = new List<(string, string)>();
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"SELECT ISNULL(AlterWert, N''), ISNULL(NeuerWert, N'') FROM dbo.BoardEreignis WHERE BoardId = {boardId} AND Art = '{art}' ORDER BY Nr;";
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            zeilen.Add((leser.GetString(0), leser.GetString(1)));
        }

        return zeilen;
    }
}

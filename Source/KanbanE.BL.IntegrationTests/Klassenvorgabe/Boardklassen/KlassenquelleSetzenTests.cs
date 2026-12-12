using System.Text.Json;
using KanbanE.BL.Boards;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.BL.Boardklassen;
using KanbanE.BL.Klassenvorgabe.Boardklassen;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe.Boardklassen;

// B1252 (ADR-0082 Entscheidung 2, N1): die Quelle der Klassen wählen — alle neun Paare aus {vorgabe, eigene, keine} als Tabelle, nicht als Beispiele.
[TestFixture]
public sealed class KlassenquelleSetzenTests
{
    private static readonly Klasse Defekt = Bug with { Bezeichnung = "Defekt" };

    public static IEnumerable<TestCaseData> AllePaare()
    {
        foreach (var von in Enum.GetValues<Klassenquelle>())
        {
            foreach (var nach in Enum.GetValues<Klassenquelle>())
            {
                yield return new TestCaseData(von, nach).SetName($"Wechsel_{von}_nach_{nach}");
            }
        }
    }

    [TestCase(Klassenquelle.Keine)]
    [TestCase(Klassenquelle.Vorgabe)]
    public async Task Wenn_die_Liste_nicht_mehr_die_gesehene_ist_dann_loescht_der_Wechsel_nichts_und_mit_dem_gesehenen_Stand_gelingt_er(Klassenquelle nach)
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        await welt.LegeAnAsync("entwicklung", "risiko", "Risiko", "orange");
        var vorher = await welt.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        var ohneRisiko = await welt.SetzeQuelleAsync("entwicklung", Klassenquellen.Wort(nach), gesehen: ["bug", "feature"]);
        var andereMenge = await welt.SetzeQuelleAsync("entwicklung", Klassenquellen.Wort(nach), gesehen: ["bug", "feature", "zzz"]);
        var leer = await welt.SetzeQuelleAsync("entwicklung", Klassenquellen.Wort(nach), gesehen: []);

        var veraltet = new Boardklassenergebnis.ListeGeaendert(board.Id);
        Assert.That((ohneRisiko, andereMenge, leer), Is.EqualTo((veraltet, veraltet, veraltet)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher), "nichts geschrieben");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty, "kein Weckruf");

        var gesehen = await welt.SetzeQuelleAsync("entwicklung", Klassenquellen.Wort(nach), gesehen: ["risiko", "feature", "bug", "bug"]);
        Assert.That(gesehen, Is.InstanceOf<Boardklassenergebnis.QuelleGesetzt>());
    }

    [TestCase(Klassenquelle.Keine)]
    [TestCase(Klassenquelle.Vorgabe)]
    public async Task Wenn_die_leere_eigene_Liste_gesehen_wurde_und_inzwischen_eine_Klasse_dazukam_dann_ist_die_leere_Erwartung_veraltet_und_sonst_gilt_sie(Klassenquelle nach)
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.WaehleDirektAsync(board.Id, Klassenquelle.Eigene);
        await welt.LegeAnAsync("entwicklung", "neu", "Neu", "blue");
        var vorher = await welt.ZeilenallerTabellenAsync();

        var veraltet = await welt.SetzeQuelleAsync("entwicklung", Klassenquellen.Wort(nach), gesehen: []);

        Assert.That(veraltet, Is.EqualTo(new Boardklassenergebnis.ListeGeaendert(board.Id)), "leer gesehen, jetzt nicht mehr leer");
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher), "nichts geschrieben");

        await welt.EntferneAsync("entwicklung", "neu");
        var gleich = await welt.SetzeQuelleAsync("entwicklung", Klassenquellen.Wort(nach), gesehen: []);
        Assert.That(gleich, Is.InstanceOf<Boardklassenergebnis.QuelleGesetzt>(), "leer gesehen, noch leer: der Wechsel gelingt");
    }

    [TestCaseSource(nameof(AllePaare))]
    public async Task Jedes_Paar_der_neun_endet_im_Zustand_der_Tabelle_mit_dem_Ereignis_dem_Weckruf_und_unveraenderten_Karten(Klassenquelle von, Klassenquelle nach)
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await HerstelleAsync(welt, board.Id, von);
        var karte = await LegeKarteMitRisikoAsync(welt, board);
        var kartenVorher = await KartenAsync(welt);
        var eigeneVorher = von == Klassenquelle.Eigene ? await welt.ZustandAsync(board.Id) : null;
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.SetzeQuelleAsync("entwicklung", Klassenquellen.Wort(nach));

        var istGleich = von == nach;
        Assert.That(ergebnis, istGleich ? Is.InstanceOf<Boardklassenergebnis.QuelleUnveraendert>() : Is.InstanceOf<Boardklassenergebnis.QuelleGesetzt>());
        var liste = await welt.LiesAsync(board.Id);
        Assert.That(liste.Quelle, Is.EqualTo(nach), "die Lesestelle nennt die Quelle nach dem Wechsel");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};"),
            nach == Klassenquelle.Vorgabe ? Is.Zero : Is.EqualTo(1), "Wahlzeile nur, wenn das Board nicht der Vorgabe folgt");
        var erwartet = ErwarteteListe(von, nach);
        Assert.That((Klasse[])[.. liste], Is.EqualTo(erwartet));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardKlasse WHERE BoardId = {board.Id};"),
            nach == Klassenquelle.Eigene ? Is.EqualTo(erwartet.Length) : Is.Zero, "Zeilen gibt es nur unter `eigene`");
        if (istGleich && von == Klassenquelle.Eigene)
        {
            Assert.That(await welt.ZustandAsync(board.Id), Is.EqualTo(eigeneVorher), "eine eigene Liste wird nie überschrieben, auch GesetztAm bleibt");
        }

        Assert.That(await KartenAsync(welt), Is.EqualTo(kartenVorher), "Karten ändern sich nie");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Aufgabe WHERE Id = '{karte}' AND KlasseId IS NOT NULL;"), Is.EqualTo(1));
        await PruefeEreignisUndWeckrufAsync(welt, board.Id, von, nach);
    }

    [Test]
    public async Task Wenn_die_Vorgabe_leer_ist_dann_wird_eigene_zur_leeren_eigenen_Liste_und_nicht_zu_keine()
    {
        await using var welt = await Klassenwelt.MitVorgabeAsync();
        var board = await welt.BoardAsync("Entwicklung");

        var ergebnis = await welt.SetzeQuelleAsync("entwicklung", "eigene");

        var gesetzt = (Boardklassenergebnis.QuelleGesetzt)ergebnis;
        Assert.That((gesetzt.BoardId, gesetzt.Quelle, gesetzt.Klassen.Count), Is.EqualTo((board.Id, Klassenquelle.Eigene, 0)));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Quelle FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};"), Is.EqualTo("eigene"));
        Assert.That(await welt.ZeilenAsync("dbo.BoardKlasse"), Is.Zero);
    }

    [Test]
    public async Task Wenn_eine_leere_eigene_Liste_noch_einmal_eigene_gewaehlt_wird_dann_kopiert_sie_nicht_erneut_auch_wenn_die_Vorgabe_inzwischen_Klassen_hat()
    {
        await using var welt = await Klassenwelt.MitVorgabeAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        await welt.Repository.AnlegenAsync(Bug, welt.Welt.Superadmin.Id, Boardwelt.Zehn);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.ZustandAsync(board.Id);

        var ergebnis = await welt.SetzeQuelleAsync("entwicklung", "eigene");

        var unveraendert = (Boardklassenergebnis.QuelleUnveraendert)ergebnis;
        Assert.That((unveraendert.BoardId, unveraendert.Quelle, unveraendert.Klassen.Count), Is.EqualTo((board.Id, Klassenquelle.Eigene, 0)));
        Assert.That(await welt.ZustandAsync(board.Id), Is.EqualTo(vorher), "nichts geschrieben, nichts kopiert");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_eine_leere_eigene_Liste_auf_keine_wechselt_dann_meldet_das_Ereignis_von_eigene_aus_der_Spalte_und_die_Quelle_steht_auf_keine()
    {
        await using var welt = await Klassenwelt.MitVorgabeAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        welt.Verteiler.Meldungen.Clear();

        await welt.SetzeQuelleAsync("entwicklung", "keine");

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Quelle FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};"), Is.EqualTo("keine"),
            "die Spalte wird gesetzt (Mutant: Zeilen gelöscht, Quelle bleibt `eigene`)");
        var werte = await EreignisseAsync(welt, board.Id);
        Assert.That(werte, Is.EqualTo(new[] { ("vorgabe", "eigene"), ("eigene", "keine") }), "eigene (leer) → keine meldet `von: eigene`");
    }

    [Test]
    public async Task Wenn_die_Vorgabe_nach_dem_Waehlen_geaendert_wird_dann_bleibt_die_eigene_Liste_byte_gleich()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Entwicklung");
        await welt.SetzeQuelleAsync("entwicklung", "eigene");
        var vorher = await welt.ZustandAsync(board.Id);

        await welt.Repository.AendernAsync(Bug with { Bezeichnung = "Defekt" }, welt.Welt.Superadmin.Id, Boardwelt.Zehn.AddHours(1));
        await welt.Repository.EntfernenAsync("feature");
        await welt.Repository.AnlegenAsync(Klassenwelt.Risiko, welt.Welt.Superadmin.Id, Boardwelt.Zehn.AddHours(1));

        Assert.That(await welt.ZustandAsync(board.Id), Is.EqualTo(vorher));
        Assert.That((Klasse[])[.. await welt.LiesAsync(board.Id)], Is.EqualTo(new[] { Bug, Feature }), "die Kopie trägt die Vorgabe von damals");
        await welt.SetzeQuelleAsync("entwicklung", "vorgabe");
        Assert.That((Klasse[])[.. await welt.LiesAsync(board.Id)], Is.EqualTo(new[] { Bug with { Bezeichnung = "Defekt" }, Klassenwelt.Risiko }), "zurück zur Vorgabe gilt sie sofort");
    }

    [TestCase("Eigene")]
    [TestCase("EIGENE")]
    [TestCase(" eigene")]
    [TestCase("eigene ")]
    [TestCase("x")]
    [TestCase("")]
    [TestCase(null)]
    public async Task Wenn_die_Quelle_keines_der_drei_Woerter_exakt_ist_dann_wird_sie_abgewiesen_und_nichts_geschrieben(string? quelle)
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Entwicklung");
        var vorher = await welt.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.SetzeQuelleAsync("entwicklung", quelle);

        Assert.That(ergebnis, Is.EqualTo(new Boardklassenergebnis.QuelleAbgewiesen(board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    private static Klasse[] ErwarteteListe(Klassenquelle von, Klassenquelle nach) => nach switch
    {
        Klassenquelle.Vorgabe => [Bug, Feature],
        Klassenquelle.Keine => [],
        _ => von == Klassenquelle.Eigene ? [Klassenwelt.Risiko, Defekt] : [Bug, Feature]
    };

    private static async Task HerstelleAsync(Klassenwelt welt, int boardId, Klassenquelle von)
    {
        if (von == Klassenquelle.Eigene)
        {
            await welt.WaehleDirektAsync(boardId, Klassenquelle.Eigene, Klassenwelt.Risiko, Defekt);
        }

        if (von == Klassenquelle.Keine)
        {
            await welt.WaehleDirektAsync(boardId, Klassenquelle.Keine);
        }
    }

    private static async Task<Guid> LegeKarteMitRisikoAsync(Klassenwelt welt, Board board)
    {
        var karte = Guid.NewGuid();
        await welt.Welt.PlatziereAsync(board, "Zu erledigen", 1024, karte);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.Klasse WHERE Schluessel = N'risiko')
                INSERT INTO dbo.Klasse (Schluessel) VALUES (N'risiko');

            UPDATE dbo.Aufgabe
               SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = N'risiko')
             WHERE Id = '{karte}';
            """);
        return karte;
    }

    private static async Task<string> KartenAsync(Klassenwelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(Id, ',', ISNULL(KlasseId, 0), ',', GeaendertAm), ';') WITHIN GROUP (ORDER BY Id)
              FROM dbo.Aufgabe;
            """))!;

    private static async Task PruefeEreignisUndWeckrufAsync(Klassenwelt welt, int boardId, Klassenquelle von, Klassenquelle nach)
    {
        var werte = await EreignisseAsync(welt, boardId);
        if (von == nach)
        {
            Assert.That(werte, Is.Empty, "die gleiche Quelle schreibt kein Ereignis");
            Assert.That(welt.Verteiler.Meldungen, Is.Empty, "und weckt niemanden");
            return;
        }

        Assert.That(werte, Is.EqualTo(new[] { (Klassenquellen.Wort(von), Klassenquellen.Wort(nach)) }), "genau ein Ereignis mit von aus der Spalte");
        var weckruf = welt.Verteiler.Meldungen.Single();
        Assert.That(weckruf.WarSichtbar, Is.True, "der Weckruf kommt erst nach dem Commit");
        Assert.That(weckruf.Ereignis.Art, Is.EqualTo(EreignisRepository.KlassenQuelleGesetzt));
        Assert.That(weckruf.Ereignis.BoardId, Is.EqualTo(boardId));
    }

    private static async Task<(string von, string nach)[]> EreignisseAsync(Klassenwelt welt, int boardId)
    {
        var zeilen = new List<(string, string)>();
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"SELECT AlterWert, NeuerWert FROM dbo.BoardEreignis WHERE BoardId = {boardId} AND Art = 'klassen.quelle-gesetzt' ORDER BY Nr;";
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            using var alt = JsonDocument.Parse(leser.GetString(0));
            using var neu = JsonDocument.Parse(leser.GetString(1));
            zeilen.Add((alt.RootElement.GetProperty("quelle").GetString()!, neu.RootElement.GetProperty("quelle").GetString()!));
        }

        return [.. zeilen];
    }
}

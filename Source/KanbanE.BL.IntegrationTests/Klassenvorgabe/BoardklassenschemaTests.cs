using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe;

// B1249 (R00123, ADR-0082 N1/N2): die zwei Tabellen der Klassen eines Boards und die Zählspalte an dbo.Klasse. Jede Invariante ist ein Versuch, der abgewiesen werden muss.
[TestFixture]
public sealed class BoardklassenschemaTests
{
    private const int Verletzung = 547;
    private const int Eindeutigkeit = 2627;

    [Test]
    public async Task Wenn_die_Datenbank_migriert_ist_dann_tragen_beide_Tabellen_ihre_Schluessel_und_Verweise_und_die_Zaehlspalte_ist_leer()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        Assert.That(await Namen(welt, "SELECT name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.BoardKlassenwahl')"),
            Is.EquivalentTo(new[] { "PK_BoardKlassenwahl", "UX_BoardKlassenwahl_Quelle" }));
        Assert.That(await Namen(welt, "SELECT name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.BoardKlasse')"),
            Is.EquivalentTo(new[] { "PK_BoardKlasse", "UX_BoardKlasse_Bezeichnung", "UX_BoardKlasse_Position" }));
        Assert.That(await Namen(welt, "SELECT name FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.BoardKlasse')"),
            Is.SupersetOf(new[] { "FK_BoardKlasse_Wahl", "FK_BoardKlasse_Klasse" }));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(c.name, N',') WITHIN GROUP (ORDER BY ic.key_ordinal)
              FROM sys.indexes i
              JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
              JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
             WHERE i.name = N'UX_BoardKlasse_Bezeichnung';
            """), Is.EqualTo("BoardId,Bezeichnung"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung,
            "SELECT is_persisted FROM sys.computed_columns WHERE object_id = OBJECT_ID(N'dbo.BoardKlasse') AND name = N'Quelle';"), Is.EqualTo(true),
            "die Konstante `eigene` ist eine persistierte Spalte");
        Assert.That(await Namen(welt, "SELECT name FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Klasse') AND name = N'IX_Klasse_ErstmalsVon'"),
            Is.EqualTo(new[] { "IX_Klasse_ErstmalsVon" }));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung,
            "SELECT is_nullable FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Klasse') AND name = N'ErstmalsVonBenutzerId';"), Is.EqualTo(true));
        await Datenbank.FuehreAusAsync(welt.Verbindung, "INSERT INTO dbo.Klasse (Schluessel) VALUES (N'bestand');");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Klasse WHERE ErstmalsVonBenutzerId IS NOT NULL;"), Is.Zero,
            "Bestand und Vorgabe zählen auf keinen Benutzer");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};"), Is.Zero,
            "ein bestehendes Board hat keine Wahlzeile und folgt der Vorgabe (kein Rückfüllen)");
    }

    [Test]
    public async Task Wenn_eine_Zeile_ohne_Wahl_oder_unter_keine_eingefuegt_wird_dann_weist_die_Datenbank_sie_ab()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var klasse = await LegeKlasseAnAsync(welt, "bug");

        await ErwarteAsync(Verletzung, welt, ZeileSql(board.Id, klasse, "Fehler", 1), "eine Zeile ohne Wahl scheitert am Fremdschlüssel");

        await Datenbank.FuehreAusAsync(welt.Verbindung, WahlSql(board.Id, "keine"));
        await ErwarteAsync(Verletzung, welt, ZeileSql(board.Id, klasse, "Fehler", 1), "unter der Wahl `keine` gibt es keine Zeile (Fremdschlüssel auf die Konstante)");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardKlasse;"), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Wahl_bei_vorhandenen_Zeilen_auf_keine_springt_dann_scheitert_das_UPDATE()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var klasse = await LegeKlasseAnAsync(welt, "bug");
        await Datenbank.FuehreAusAsync(welt.Verbindung, WahlSql(board.Id, "eigene") + ZeileSql(board.Id, klasse, "Fehler", 1));

        await ErwarteAsync(Verletzung, welt, $"UPDATE dbo.BoardKlassenwahl SET Quelle = 'keine' WHERE BoardId = {board.Id};", "Quelle `keine` mit Zeilen ist unmöglich");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Quelle FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};"), Is.EqualTo("eigene"));

        await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardKlasse WHERE BoardId = {board.Id}; UPDATE dbo.BoardKlassenwahl SET Quelle = 'keine' WHERE BoardId = {board.Id};");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Quelle FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};"), Is.EqualTo("keine"),
            "Positivkontrolle: ohne Zeilen springt die Wahl");
    }

    [TestCase("x")]
    [TestCase("Eigene")]
    [TestCase("EIGENE")]
    [TestCase("vorgabe")]
    [TestCase("eigene ")]
    [TestCase("")]
    public async Task Wenn_die_Quelle_nicht_eines_der_beiden_Woerter_klein_und_exakt_ist_dann_weist_die_Datenbank_sie_ab(string quelle)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        await ErwarteAsync(Verletzung, welt, WahlSql(board.Id, quelle), $"Quelle „{quelle}“");
    }

    [Test]
    public async Task Wenn_Bezeichnung_oder_Position_in_einem_Board_doppelt_vorkommt_dann_scheitert_die_Datenbank_je_Board_nicht_ueber_Boards()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var anderes = await welt.MiLegtAnAsync("Betrieb");
        var bug = await LegeKlasseAnAsync(welt, "bug");
        var feature = await LegeKlasseAnAsync(welt, "feature");
        await Datenbank.FuehreAusAsync(welt.Verbindung, WahlSql(board.Id, "eigene") + WahlSql(anderes.Id, "eigene") + ZeileSql(board.Id, bug, "Fehler", 1));

        await ErwarteAsync(Eindeutigkeit, welt, ZeileSql(board.Id, feature, "FEHLER", 2), "gleiche Bezeichnung ohne Groß-/Kleinschreibung im selben Board");
        await ErwarteAsync(Eindeutigkeit, welt, ZeileSql(board.Id, feature, "Funktion", 1), "gleiche Position im selben Board");
        await Datenbank.FuehreAusAsync(welt.Verbindung, ZeileSql(anderes.Id, feature, "Fehler", 1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardKlasse;"), Is.EqualTo(2),
            "Positivkontrolle: dieselbe Bezeichnung und Position auf einem anderen Board ist erlaubt");
    }

    private static string WahlSql(int board, string quelle) => $"""
        INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
             SELECT {board}, '{quelle}', SYSDATETIMEOFFSET(), MIN(Id)
               FROM dbo.Benutzer;

        """;

    private static string ZeileSql(int board, int klasse, string bezeichnung, int position) => $"""
        INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT {board}, {klasse}, N'{bezeichnung}', 'red', {position}, SYSDATETIMEOFFSET(), MIN(Id), SYSDATETIMEOFFSET(), MIN(Id)
               FROM dbo.Benutzer;

        """;

    private static async Task<int> LegeKlasseAnAsync(Boardwelt welt, string schluessel)
    {
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"INSERT INTO dbo.Klasse (Schluessel) VALUES (N'{schluessel}');");
        return (int)(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Id FROM dbo.Klasse WHERE Schluessel = N'{schluessel}';"))!;
    }

    private static async Task ErwarteAsync(int fehlernummer, Boardwelt welt, string sql, string grund)
    {
        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, sql), grund);
        Assert.That(fehler!.Number, Is.EqualTo(fehlernummer), grund);
        await Task.CompletedTask;
    }

    private static async Task<string[]> Namen(Boardwelt welt, string sql)
    {
        var namen = new List<string>();
        await using var verbindung = new SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            namen.Add(leser.GetString(0));
        }

        return [.. namen];
    }
}

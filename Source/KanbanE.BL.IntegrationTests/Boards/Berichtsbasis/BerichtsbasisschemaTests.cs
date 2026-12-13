using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards.Berichtsbasis;

// B1320 (R00130, ADR-0085 Entscheidung 1; Angriffsmatrix I0080 L1, L5): die Tabelle der Berichtsbasis. Jede Invariante ist ein Versuch, der abgewiesen werden muss.
[TestFixture]
public sealed class BerichtsbasisschemaTests
{
    private const int Verletzung = 547;
    private const int Eindeutigkeit = 2627;

    [Test]
    public async Task Wenn_die_Datenbank_migriert_ist_dann_traegt_die_Tabelle_ihre_Schluessel_und_Verweise_und_Bestandsboards_haben_keine_Zeile()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        Assert.That(await Namen(welt, "SELECT name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.BoardBerichtsbasis')"),
            Is.EquivalentTo(new[] { "PK_BoardBerichtsbasis" }));
        Assert.That(await Namen(welt, "SELECT name FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.BoardBerichtsbasis')"),
            Is.EquivalentTo(new[] { "FK_BoardBerichtsbasis_Board", "FK_BoardBerichtsbasis_Spalte", "FK_BoardBerichtsbasis_AngelegtVon", "FK_BoardBerichtsbasis_GeaendertVon" }));
        Assert.That(await Namen(welt, "SELECT name FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.BoardBerichtsbasis')"),
            Is.EquivalentTo(new[] { "CK_BoardBerichtsbasis_RechnenAb" }));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung,
            "SELECT TYPE_NAME(user_type_id) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.BoardBerichtsbasis') AND name = N'RechnenAb';"), Is.EqualTo("date"),
            "ein Kalendertag ohne Uhrzeit und Zone");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardBerichtsbasis WHERE BoardId = {board.Id};"), Is.Zero,
            "ein bestehendes Board hat keine Zeile (kein Rückfüllen) und rechnet wie vorher");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardBerichtsbasis;"), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Zeile_eine_nicht_vorhandene_Spalte_oder_ein_nicht_vorhandenes_Board_nennt_dann_weist_der_Fremdschluessel_sie_ab()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        await ErwarteAsync(Verletzung, welt, ZeileSql(board.Id, "NULL", "999999"), "Spalte gibt es nicht");
        await ErwarteAsync(Verletzung, welt, ZeileSql(999999, "NULL", "NULL"), "Board gibt es nicht");
        await Datenbank.FuehreAusAsync(welt.Verbindung, ZeileSql(board.Id, "'2026-11-01'", $"{Boardwelt.Spalte(board, "Erledigt").Id}"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardBerichtsbasis;"), Is.EqualTo(1), "Positivkontrolle: mit vorhandenen Werten gelingt das Einfügen");
    }

    [Test]
    public async Task Wenn_die_Zeile_fuer_ein_Board_doppelt_eingefuegt_wird_dann_weist_der_Schluessel_sie_ab()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await Datenbank.FuehreAusAsync(welt.Verbindung, ZeileSql(board.Id, "NULL", "NULL"));

        await ErwarteAsync(Eindeutigkeit, welt, ZeileSql(board.Id, "'2026-11-01'", "NULL"), "zweite Zeile für dasselbe Board");
    }

    [TestCase("1999-12-31", true)]
    [TestCase("2101-01-01", true)]
    [TestCase("0001-01-01", true)]
    [TestCase("9999-12-31", true)]
    [TestCase("2000-01-01", false)]
    [TestCase("2100-12-31", false)]
    [TestCase("2028-02-29", false)]
    public async Task Wenn_das_Datum_ausserhalb_von_2000_bis_2100_liegt_dann_weist_die_Pruefung_es_ab(string datum, bool wirdAbgewiesen)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        if (wirdAbgewiesen)
        {
            await ErwarteAsync(Verletzung, welt, ZeileSql(board.Id, $"'{datum}'", "NULL"), $"Datum {datum}");
            return;
        }

        await Datenbank.FuehreAusAsync(welt.Verbindung, ZeileSql(board.Id, $"'{datum}'", "NULL"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT CONVERT(VARCHAR(10), RechnenAb, 23) FROM dbo.BoardBerichtsbasis WHERE BoardId = {board.Id};"), Is.EqualTo(datum));
    }

    [Test]
    public async Task Wenn_ein_Board_weich_geloescht_wird_dann_bleibt_die_Zeile_stehen_und_die_Spalte_kaskadiert_nicht()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await Datenbank.FuehreAusAsync(welt.Verbindung, ZeileSql(board.Id, "'2026-11-01'", $"{Boardwelt.Spalte(board, "Erledigt").Id}"));

        await welt.LoescheBoardAsync(board);

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardBerichtsbasis WHERE BoardId = {board.Id};"), Is.EqualTo(1));
        await ErwarteAsync(Verletzung, welt, $"DELETE dbo.Spalte WHERE Id = {Boardwelt.Spalte(board, "Erledigt").Id};", "die Spalte, auf die die Zeile zeigt, lässt sich nicht hart löschen (keine Kaskade)");
    }

    private static string ZeileSql(int board, string datum, string spalte) => $"""
        INSERT INTO dbo.BoardBerichtsbasis (BoardId, RechnenAb, ErledigtSpalteId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT {board}, {datum}, {spalte}, SYSDATETIMEOFFSET(), MIN(Id), SYSDATETIMEOFFSET(), MIN(Id)
               FROM dbo.Benutzer;

        """;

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

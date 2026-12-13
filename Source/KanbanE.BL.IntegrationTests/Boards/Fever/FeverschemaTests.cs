using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards.Fever;

// B1333 (R00131, ADR-0086 Entscheidung 1; Angriffsmatrix I0081 L1, L4, L5, E6): die Tabelle der Fever-Einstellungen. Jede Invariante ist ein Versuch, der abgewiesen werden muss,
// jede Grenze ein Versuch, der gelingt (Positivkontrolle).
[TestFixture]
public sealed class FeverschemaTests
{
    private const int Verletzung = 547;
    private const int Eindeutigkeit = 2627;

    [Test]
    public async Task Wenn_die_Datenbank_migriert_ist_dann_traegt_die_Tabelle_ihre_Schluessel_Verweise_und_Pruefungen_und_Bestandsboards_haben_keine_Zeile_und_das_Schema_kennt_keine_Vorgabe()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        Assert.That(await Namen(welt, "SELECT name FROM sys.key_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.BoardFever')"), Is.EquivalentTo(new[] { "PK_BoardFever" }));
        Assert.That(await Namen(welt, "SELECT name FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.BoardFever')"),
            Is.EquivalentTo(new[] { "FK_BoardFever_Board", "FK_BoardFever_AngelegtVon", "FK_BoardFever_GeaendertVon" }));
        Assert.That(await Namen(welt, "SELECT name FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.BoardFever')"),
            Is.EquivalentTo(new[] { "CK_BoardFever_Puffer", "CK_BoardFever_Perzentil", "CK_BoardFever_Wochentage", "CK_BoardFever_Gelb", "CK_BoardFever_Rot", "CK_BoardFever_Aufloesung", "CK_BoardFever_Zieltermin" }));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM sys.default_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.BoardFever');"), Is.Zero,
            "die Vorgaben stehen nur in Feverstandard, nie im Schema");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT TYPE_NAME(user_type_id) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.BoardFever') AND name = N'Zieltermin';"), Is.EqualTo("date"),
            "ein Kalendertag ohne Uhrzeit und Zone");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardFever WHERE BoardId = {board.Id};"), Is.Zero, "ein bestehendes Board hat keine Zeile (kein Rückfüllen)");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardFever;"), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Zeile_ein_nicht_vorhandenes_Board_nennt_dann_weist_der_Fremdschluessel_sie_ab()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();

        await ErwarteAsync(Verletzung, welt, ZeileSql(999999, "NULL"), "Board gibt es nicht");
    }

    [Test]
    public async Task Wenn_die_Zeile_fuer_ein_Board_doppelt_eingefuegt_wird_dann_weist_der_Schluessel_sie_ab_und_eine_Zeile_mit_lauter_NULL_gilt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await Datenbank.FuehreAusAsync(welt.Verbindung, ZeileSql(board.Id, "NULL"));

        await ErwarteAsync(Eindeutigkeit, welt, ZeileSql(board.Id, "NULL"), "zweite Zeile für dasselbe Board");
    }

    // Je Zeile ein Wert in einer Spalte: wirdAbgewiesen sagt, ob die Datenbank ihn ablehnt. Grenzen: kleinster und größter zulässiger, je einer außerhalb.
    [TestCase("Puffer", "1", false)]
    [TestCase("Puffer", "3650", false)]
    [TestCase("Puffer", "0", true)]
    [TestCase("Puffer", "3651", true)]
    [TestCase("Puffer", "-1", true)]
    [TestCase("Perzentil", "50", false)]
    [TestCase("Perzentil", "70", false)]
    [TestCase("Perzentil", "85", false)]
    [TestCase("Perzentil", "95", false)]
    [TestCase("Perzentil", "90", true)]
    [TestCase("Perzentil", "0", true)]
    [TestCase("Wochentage", "5", false)]
    [TestCase("Wochentage", "7", false)]
    [TestCase("Wochentage", "6", true)]
    [TestCase("Wochentage", "0", true)]
    [TestCase("Aufloesung", "1", false)]
    [TestCase("Aufloesung", "7", false)]
    [TestCase("Aufloesung", "30", false)]
    [TestCase("Aufloesung", "2", true)]
    [TestCase("Aufloesung", "0", true)]
    [TestCase("Zieltermin", "'2000-01-01'", false)]
    [TestCase("Zieltermin", "'2100-12-31'", false)]
    [TestCase("Zieltermin", "'2028-02-29'", false)]
    [TestCase("Zieltermin", "'1999-12-31'", true)]
    [TestCase("Zieltermin", "'2101-01-01'", true)]
    [TestCase("Zieltermin", "'0001-01-01'", true)]
    [TestCase("Zieltermin", "'9999-12-31'", true)]
    public async Task Wenn_ein_Einzelwert_ausserhalb_seiner_Liste_oder_Spanne_liegt_dann_weist_die_Pruefung_ihn_ab(string spalte, string wert, bool wirdAbgewiesen)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        await PruefeAsync(welt, ZeileSql(board.Id, $"{spalte} = {wert}"), wirdAbgewiesen, $"{spalte} {wert}");
    }

    [TestCase("Gelb", "0", "1000", false)]
    [TestCase("Gelb", "1000", "0", false)]
    [TestCase("Gelb", "-1", "10", true)]
    [TestCase("Gelb", "10", "1001", true)]
    [TestCase("Gelb", "1001", "10", true)]
    [TestCase("Rot", "0", "1000", false)]
    [TestCase("Rot", "10", "-1", true)]
    [TestCase("Rot", "1001", "10", true)]
    public async Task Wenn_eine_Zonengrenze_ausserhalb_von_0_bis_1000_liegt_dann_weist_die_Pruefung_sie_ab_und_keine_Ordnung_innerhalb_der_Zone_wird_verlangt(string zone, string von, string bis, bool wirdAbgewiesen)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        await PruefeAsync(welt, ZeileSql(board.Id, $"{zone}Von = {von}, {zone}Bis = {bis}"), wirdAbgewiesen, $"{zone} {von}→{bis}");
    }

    [TestCase("GelbVon = 10")]
    [TestCase("GelbBis = 70")]
    [TestCase("RotVon = 30")]
    [TestCase("RotBis = 100")]
    public async Task Wenn_nur_eine_Grenze_einer_Zone_gesetzt_ist_dann_weist_die_Pruefung_sie_ab_denn_eine_Zone_gilt_ganz_oder_gar_nicht(string halbeZone)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");

        await ErwarteAsync(Verletzung, welt, ZeileSql(board.Id, halbeZone), halbeZone);
    }

    [Test]
    public async Task Wenn_ein_Board_weich_geloescht_wird_dann_bleibt_die_Zeile_stehen_und_ein_neues_Board_erbt_sie_nicht()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await Datenbank.FuehreAusAsync(welt.Verbindung, ZeileSql(board.Id, "Puffer = 14"));

        await welt.LoescheBoardAsync(board);
        var neu = await welt.MiLegtAnAsync("Betrieb");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardFever WHERE BoardId = {board.Id};"), Is.EqualTo(1), "die Zeile des gelöschten Boards bleibt");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardFever WHERE BoardId = {neu.Id};"), Is.Zero, "BoardId, nicht der Titel, ist der Schlüssel");
    }

    private static async Task PruefeAsync(Boardwelt welt, string sql, bool wirdAbgewiesen, string grund)
    {
        if (wirdAbgewiesen)
        {
            await ErwarteAsync(Verletzung, welt, sql, grund);
            return;
        }

        await Datenbank.FuehreAusAsync(welt.Verbindung, sql);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardFever;"), Is.EqualTo(1), $"Positivkontrolle: {grund} gelingt");
    }

    // Die Spaltenwerte als Zuweisung („Puffer = 14“) oder „NULL“ für eine Zeile ohne Wert.
    private static string ZeileSql(int board, string zuweisung)
    {
        var spalten = new[] { "Puffer", "Perzentil", "Wochentage", "GelbVon", "GelbBis", "RotVon", "RotBis", "Aufloesung", "Zieltermin" };
        var gesetzt = zuweisung == "NULL" ? [] : zuweisung.Split(',').Select(teil => teil.Split('=', 2)).ToDictionary(paar => paar[0].Trim(), paar => paar[1].Trim());
        var werte = string.Join(", ", spalten.Select(spalte => gesetzt.GetValueOrDefault(spalte, "NULL")));
        return $"""
            INSERT INTO dbo.BoardFever (BoardId, {string.Join(", ", spalten)}, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT {board}, {werte}, SYSDATETIMEOFFSET(), MIN(Id), SYSDATETIMEOFFSET(), MIN(Id)
                   FROM dbo.Benutzer;

            """;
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

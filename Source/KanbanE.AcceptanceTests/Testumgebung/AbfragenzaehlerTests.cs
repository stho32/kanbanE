using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Beweist den Zähler der fachlichen Abfragen (Code-Review B4): er sieht jede ausgeführte Abfrage auf den Aufgaben-Tabellen der eigenen Datenbank — auch die,
// deren Plan nie im Plan-Cache steht —, und nur diese.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AbfragenzaehlerTests
{
    [Test]
    public async Task Wenn_eine_ungecachte_Abfrage_laeuft_dann_zaehlt_sie_genau_einmal_und_eine_gecachte_auch()
    {
        await using var datenbank = await LegeDatenbankMitAufgabenTabelleAnAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(datenbank.Verbindungszeichenfolge);

        var vorher = await zaehler.StandAsync();
        await FuehreAusAsync(datenbank, "SELECT COUNT(*) FROM dbo.Aufgabe OPTION (RECOMPILE)");
        var nachUngecachter = await zaehler.StandAsync();
        await FuehreAusAsync(datenbank, "SELECT COUNT(*) FROM dbo.Aufgabe");
        var nachGecachter = await zaehler.StandAsync();

        Assert.Multiple(() =>
        {
            Assert.That(nachUngecachter - vorher, Is.EqualTo(1), "OPTION (RECOMPILE): ausgeführt, nie im Plan-Cache");
            Assert.That(nachGecachter - nachUngecachter, Is.EqualTo(1), "gewöhnliche Abfrage");
        });
    }

    [Test]
    public async Task Wenn_nichts_Fachliches_oder_nur_die_Messung_laeuft_dann_bleibt_der_Stand_gleich()
    {
        await using var datenbank = await LegeDatenbankMitAufgabenTabelleAnAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(datenbank.Verbindungszeichenfolge);

        var vorher = await zaehler.StandAsync();
        await FuehreAusAsync(datenbank, "SELECT 1");
        await FuehreAusAsync(datenbank, "SELECT name FROM sys.objects WHERE name = N'Benutzer'");
        var nachher = await zaehler.StandAsync();

        Assert.That(nachher, Is.EqualTo(vorher), "andere Tabellen und die Messung selbst zählen nicht");
    }

    [Test]
    public async Task Wenn_die_Abfrage_Parameter_hat_dann_zaehlt_auch_der_Aufruf()
    {
        await using var datenbank = await LegeDatenbankMitAufgabenTabelleAnAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(datenbank.Verbindungszeichenfolge);

        var vorher = await zaehler.StandAsync();
        await using (var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge))
        {
            await verbindung.OpenAsync();
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = "SELECT Id FROM dbo.Aufgabe WHERE Id = @id OPTION (RECOMPILE)";
            befehl.Parameters.AddWithValue("@id", 1);
            await befehl.ExecuteScalarAsync();
        }

        Assert.That(await zaehler.StandAsync() - vorher, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Zaehler_entsorgt_wird_dann_bleibt_keine_Sitzung_auf_dem_Server()
    {
        await using var datenbank = await LegeDatenbankMitAufgabenTabelleAnAsync();
        var zaehler = await Abfragenzaehler.StarteAsync(datenbank.Verbindungszeichenfolge);
        Assert.That(await GibtEsSitzungAsync(datenbank.Name), Is.True, "Positivkontrolle: während der Messung gibt es sie");

        await zaehler.DisposeAsync();

        Assert.That(await GibtEsSitzungAsync(datenbank.Name), Is.False);
    }

    // Geprüft wird nur der Endzustand: Ob die Sitzung zwischen Löschen der Datenbank und der Prüfung noch da ist, hängt davon ab, ob ein anderer, parallel
    // startender Lauf sie schon als verwaiste Sitzung geräumt hat (Code-Review B5) — das ist erlaubt und darf den Test nie rot machen.
    [Test]
    public async Task Wenn_ein_abgestuerzter_Lauf_eine_Sitzung_ohne_Datenbank_hinterliess_dann_raeumt_der_naechste_Start_sie_weg()
    {
        var verwaist = await Testdatenbank.AnlegenAsync();
        _ = await Abfragenzaehler.StarteAsync(verwaist.Verbindungszeichenfolge);
        Assert.That(await GibtEsSitzungAsync(verwaist.Name), Is.True, "Positivkontrolle: solange die Datenbank da ist, gibt es die Sitzung");
        await verwaist.LoeschenAsync();

        await using var datenbank = await LegeDatenbankMitAufgabenTabelleAnAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(await GibtEsSitzungAsync(verwaist.Name), Is.False);
        Assert.That(await GibtEsSitzungAsync(datenbank.Name), Is.True, "die eigene Sitzung bleibt");
    }

    [Test]
    public async Task Wenn_die_Datenbank_vor_dem_Entsorgen_des_Zaehlers_geloescht_wird_dann_raeumt_der_Zaehler_seine_Sitzung_selbst()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var zaehler = await Abfragenzaehler.StarteAsync(datenbank.Verbindungszeichenfolge);
        Assert.That(await GibtEsSitzungAsync(datenbank.Name), Is.True, "Positivkontrolle: während der Messung gibt es sie");
        await datenbank.LoeschenAsync();

        await zaehler.DisposeAsync();

        Assert.That(await GibtEsSitzungAsync(datenbank.Name), Is.False);
    }

    [Test]
    public async Task Wenn_die_verwaiste_Sitzung_schon_von_einem_anderen_geraeumt_ist_dann_ist_das_Loeschen_kein_Fehler()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var zaehler = await Abfragenzaehler.StarteAsync(datenbank.Verbindungszeichenfolge);
        await datenbank.LoeschenAsync();
        await LoescheSitzungDirektAsync(datenbank.Name);

        Assert.That(async () => await zaehler.DisposeAsync(), Throws.Nothing, "B war zuerst, A löscht eine nicht mehr vorhandene Sitzung");
        Assert.That(await GibtEsSitzungAsync(datenbank.Name), Is.False);
    }

    [Test]
    public async Task Wenn_Entsorgen_und_fremder_Start_zeitgleich_dieselbe_verwaiste_Sitzung_raeumen_dann_gibt_es_keinen_Fehler()
    {
        for (var lauf = 0; lauf < 10; lauf++)
        {
            var verwaist = await Testdatenbank.AnlegenAsync();
            var zaehler = await Abfragenzaehler.StarteAsync(verwaist.Verbindungszeichenfolge);
            await verwaist.LoeschenAsync();
            var anderer = await Testdatenbank.AnlegenAsync();

            var entsorgen = Task.Run(async () => await zaehler.DisposeAsync());
            var starten = Task.Run(async () => await (await Abfragenzaehler.StarteAsync(anderer.Verbindungszeichenfolge)).DisposeAsync());

            Assert.That(async () => await Task.WhenAll(entsorgen, starten), Throws.Nothing, $"Lauf {lauf}");
            Assert.That(await GibtEsSitzungAsync(verwaist.Name), Is.False, $"Lauf {lauf}");
            await anderer.DisposeAsync();
        }
    }

    [Test]
    public async Task Wenn_das_Loeschen_der_Sitzung_aus_anderem_Grund_scheitert_dann_bleibt_es_ein_Fehler()
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await verbindung.CloseAsync();

        Assert.That(async () => await Abfragenzaehler.LoescheSitzungAsync(verbindung, "egal"), Throws.InvalidOperationException);
    }

    private static async Task LoescheSitzungDirektAsync(string name)
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"DROP EVENT SESSION [{name}] ON SERVER;";
        await befehl.ExecuteNonQueryAsync();
    }

    private static async Task<Testdatenbank> LegeDatenbankMitAufgabenTabelleAnAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        await FuehreAusAsync(datenbank, "CREATE TABLE dbo.Aufgabe (Id INT NOT NULL); INSERT dbo.Aufgabe (Id) VALUES (1)");
        return datenbank;
    }

    private static async Task FuehreAusAsync(Testdatenbank datenbank, string sql)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        await befehl.ExecuteScalarAsync();
    }

    private static async Task<bool> GibtEsSitzungAsync(string name)
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT COUNT(*) FROM sys.server_event_sessions WHERE name = @name";
        befehl.Parameters.AddWithValue("@name", name);
        return (int)(await befehl.ExecuteScalarAsync())! > 0;
    }
}

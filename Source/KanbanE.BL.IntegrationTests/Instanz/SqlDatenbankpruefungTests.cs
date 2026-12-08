using System.Diagnostics;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Instanz;

public sealed class SqlDatenbankpruefungTests
{
    [Test]
    public async Task Wenn_die_eigene_testdatenbank_laeuft_dann_endet_die_pruefung_ohne_ausnahme()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();

        Assert.DoesNotThrowAsync(() => new SqlDatenbankpruefung(datenbank.Verbindungszeichenfolge).PruefeAsync(CancellationToken.None));
    }

    [Test]
    public async Task Wenn_die_eigene_testdatenbank_offline_ist_dann_wirft_die_pruefung_und_nach_dem_wiedereinschalten_nicht_mehr()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var pruefung = new SqlDatenbankpruefung(datenbank.Verbindungszeichenfolge);
        try
        {
            await StelleEigeneDatenbankAsync(datenbank, "OFFLINE WITH ROLLBACK IMMEDIATE");

            Assert.ThrowsAsync<SqlException>(() => pruefung.PruefeAsync(CancellationToken.None));
        }
        finally
        {
            await StelleEigeneDatenbankAsync(datenbank, "ONLINE");
        }
        await WarteBisGesundAsync(pruefung);
    }

    [Test]
    public void Wenn_der_server_auf_einem_freien_port_nicht_antwortet_dann_wirft_die_pruefung_in_grober_schranke()
    {
        using var reservierung = FreierPort.Ermittle();
        var tot = new SqlConnectionStringBuilder { DataSource = $"127.0.0.1,{reservierung.Nummer}", InitialCatalog = "marke_db_7", UserID = "marke_user_7", Password = "marke-pw-7" }.ConnectionString;
        var uhr = Stopwatch.StartNew();

        Assert.ThrowsAsync<SqlException>(() => new SqlDatenbankpruefung(tot).PruefeAsync(CancellationToken.None));

        Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    [Test]
    public void Wenn_die_adresse_ins_leere_zeigt_dann_wirft_die_pruefung_spaetestens_nach_der_verbindungsfrist_in_grober_schranke()
    {
        var blackhole = new SqlConnectionStringBuilder { DataSource = "192.0.2.1,1433", InitialCatalog = "marke_db_7", UserID = "marke_user_7", Password = "marke-pw-7", ConnectTimeout = 15 }.ConnectionString;
        var uhr = Stopwatch.StartNew();

        Assert.ThrowsAsync<SqlException>(() => new SqlDatenbankpruefung(blackhole).PruefeAsync(CancellationToken.None));

        Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)), "Die Verbindungsfrist der Zeichenfolge (15 s) darf die Pruefung nicht verlaengern.");
    }

    [TestCase("Server=s;Connect Timeout=15", 3)]
    [TestCase("Server=s;Connect Timeout=1", 3)]
    [TestCase("Server=s", 3)]
    public void Wenn_die_zeichenfolge_eine_andere_verbindungszeit_nennt_dann_gilt_fuer_die_pruefung_3_sekunden(string zeichenfolge, int erwartet)
    {
        var wirksam = new SqlConnectionStringBuilder(SqlDatenbankpruefung.MitFristen(zeichenfolge));

        Assert.That(wirksam.ConnectTimeout, Is.EqualTo(erwartet));
        Assert.That(wirksam.ConnectRetryCount, Is.Zero, "Eine Gesundheitsprüfung wiederholt die Verbindung nie (sonst überschritte sie die 3 s).");
        Assert.That(wirksam.DataSource, Is.EqualTo("s"));
    }

    [Test]
    public void Wenn_der_befehl_gebaut_wird_dann_ist_er_select_1_mit_befehlsfrist_3_sekunden()
    {
        using var verbindung = new SqlConnection("Server=s");

        using var befehl = SqlDatenbankpruefung.BaueBefehl(verbindung);

        Assert.That((befehl.CommandText, befehl.CommandTimeout), Is.EqualTo(("SELECT 1", 3)));
    }

    private static async Task WarteBisGesundAsync(SqlDatenbankpruefung pruefung)
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            try
            {
                await pruefung.PruefeAsync(CancellationToken.None);
                return;
            }
            catch (SqlException) when (DateTime.UtcNow < ende)
            {
                await Task.Delay(100);
            }
        }
    }

    private static async Task StelleEigeneDatenbankAsync(Testdatenbank datenbank, string zustand)
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"ALTER DATABASE [{datenbank.Name}] SET {zustand}";
        await befehl.ExecuteNonQueryAsync();
    }
}

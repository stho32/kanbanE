using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// I0184 / R00023: Der Läufer setzt READ_COMMITTED_SNAPSHOT, bevor er das Journal liest (ADR-0031 Festlegung 1).
[TestFixture]
public sealed class DatenbankeinstellungTests
{
    private const string Einstellung = "SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID()";

    private static readonly DateTimeOffset Zeitpunkt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_die_Datenbank_ohne_die_Einstellung_eingespielt_wird_dann_ist_sie_danach_gesetzt_und_der_Bericht_sagt_es()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, Einstellung), Is.EqualTo(false), "Ausgangslage: nicht gesetzt");

        var bericht = await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt);

        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, Einstellung), Is.EqualTo(true));
        Assert.That(bericht.EinstellungGesetzt, Is.True);
    }

    [Test]
    public async Task Wenn_ein_zweiter_Start_folgt_dann_schickt_er_kein_ALTER_und_eine_offene_Verbindung_bleibt_am_Leben()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt);
        await using var fremd = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await fremd.OpenAsync();
        Assert.That(await Frage(fremd, "SELECT 1"), Is.EqualTo(1));

        var bericht = await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt.AddHours(1));

        Assert.That(await Frage(fremd, "SELECT 2"), Is.EqualTo(2), "ROLLBACK IMMEDIATE hätte die offene Verbindung beendet");
        Assert.That(bericht.EinstellungGesetzt, Is.False);
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, Einstellung), Is.EqualTo(true));
    }

    [Test]
    public async Task Wenn_eine_zweite_Verbindung_offen_ist_dann_gelingt_das_Setzen_trotzdem()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var fremd = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await fremd.OpenAsync();
        Assert.That(await Frage(fremd, "SELECT 1"), Is.EqualTo(1));

        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt);

        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, Einstellung), Is.EqualTo(true));
    }

    [Test]
    public async Task Wenn_dem_Login_das_Recht_fehlt_dann_verweigert_der_Start_mit_Code_3_und_nennt_die_Einstellung()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var login = $"{Testdatenbank.Praefix}{Guid.NewGuid():N}";
        var passwort = $"Pw-{Guid.NewGuid():N}-Aa1!";
        await Datenbank.FuehreAusAsync(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank(),
            $"CREATE LOGIN [{login}] WITH PASSWORD = N'{passwort}', CHECK_POLICY = OFF;");
        var verbindung = new SqlConnectionStringBuilder(datenbank.Verbindungszeichenfolge) { UserID = login, Password = passwort }.ConnectionString;
        try
        {
            await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"""
                CREATE USER [{login}] FOR LOGIN [{login}];
                ALTER ROLE db_ddladmin ADD MEMBER [{login}];
                ALTER ROLE db_datareader ADD MEMBER [{login}];
                ALTER ROLE db_datawriter ADD MEMBER [{login}];
                """);

            var fehler = Assert.ThrowsAsync<StartVerweigertException>(() => new MigrationenEinspielen().EinspielenAsync(verbindung, Zeitpunkt));

            Assert.That(fehler!.Code, Is.EqualTo(Startcode.Migration));
            Assert.That(fehler.Message, Does.Contain("READ_COMMITTED_SNAPSHOT"));
            Assert.That(fehler.Message, Does.Not.Contain(passwort));
            Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, Einstellung), Is.EqualTo(false));
        }
        finally
        {
            using (var pool = new SqlConnection(verbindung))
            {
                SqlConnection.ClearPool(pool);
            }

            await Datenbank.FuehreAusAsync(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank(), $"DROP LOGIN [{login}];");
        }
    }

    private static async Task<int> Frage(SqlConnection verbindung, string sql)
    {
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return (int)(await befehl.ExecuteScalarAsync())!;
    }
}

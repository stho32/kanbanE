using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Start;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
[Category("I0002")]
public class MigrationsabbruchTests
{
    private const string MigrationA = "CREATE TABLE dbo.A (Id INT NOT NULL);";
    private const string MigrationB = "CREATE TABLE dbo.B (Id INT NOT NULL);";
    private const string NameB = "0902_b.sql";
    private static readonly DateTimeOffset Zeitpunkt = DateTimeOffset.UnixEpoch;

    [TestCase("", "INSERT INTO dbo.B (Id) VALUES (1/0); CREATE TABLE dbo.C (Id INT);", "")]
    [TestCase("SET XACT_ABORT ON;", "THROW 50001, 'Abbruchmarke', 1;", "Abbruchmarke")]
    [TestCase("", "SELEC 1;", "")]
    [TestCase("", "SELECT Id FROM dbo.Fehlt;", "")]
    public async Task Wenn_0902_scheitert_dann_bleibt_nur_0901_eingespielt(string vorspann, string fehlerhaftesSql, string ursache)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var runner = MitTestmigrationen($"{vorspann}\n{MigrationB}\n{fehlerhaftesSql}");

        var fehler = Assert.CatchAsync(async () => await runner.EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt));
        var journal = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);
        var tabellen = await AnzahlTesttabellenAsync(datenbank);

        PruefeMigrationsfehler(fehler, $"Migration {NameB} gescheitert: ");
        var erwartetBestimmteUrsache = ursache.Length > 0;
        if (erwartetBestimmteUrsache)
        {
            Assert.That(fehler.Message, Does.Contain(ursache));
        }
        Assert.That(journal.Select(zeile => zeile.Nummer), Is.EqualTo(new[] { 1, 901 }));
        Assert.That(tabellen, Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.A;"), Is.Zero);
    }

    [TestCase("COMMIT;")]
    [TestCase("ROLLBACK;")]
    [TestCase("BEGIN TRAN;")]
    public async Task Wenn_0902_die_Transaktion_steuert_dann_laeuft_keine_Migration(string transaktionsbefehl)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var runner = MitTestmigrationen($"{MigrationB}\n{transaktionsbefehl}");

        var fehler = Assert.CatchAsync(async () => await runner.EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt));
        var journal = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);

        PruefeMigrationsfehler(fehler, $"Migration {NameB} abgelehnt: enthält Transaktionssteuerung");
        Assert.That(journal, Is.Empty);
        Assert.That(await AnzahlTesttabellenAsync(datenbank), Is.Zero);
    }

    [Test]
    public async Task Wenn_COMMIT_nur_im_Kommentar_steht_dann_werden_beide_Migrationen_eingespielt()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var runner = MitTestmigrationen($"-- COMMIT\n{MigrationB} /* COMMIT */");

        await runner.EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt);
        var journal = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(journal.Select(zeile => zeile.Nummer), Is.EqualTo(new[] { 1, 901, 902 }));
        Assert.That(await AnzahlTesttabellenAsync(datenbank), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_Journalpruefsumme_abweicht_dann_laeuft_keine_weitere_Migration()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            UPDATE dbo.Schemamigration
               SET Pruefsumme = REPLICATE('0', 64)
             WHERE Id = 1;
            """);
        var vorher = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);
        var runner = MitTestmigrationen(MigrationB);

        var fehler = Assert.CatchAsync(async () => await runner.EinspielenAsync(datenbank.Verbindungszeichenfolge, Zeitpunkt));
        var nachher = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);

        PruefeMigrationsfehler(fehler, "Migration 0001_schemamigration.sql verändert: ");
        Assert.That(nachher, Is.EqualTo(vorher));
        Assert.That(await AnzahlTesttabellenAsync(datenbank), Is.Zero);
    }

    private static MigrationenEinspielen MitTestmigrationen(string sqlB)
    {
        var journalmigration = new MigrationenAusRessourcen().Lesen()[0];
        var migrationA = new Migration(901, "0901_a.sql", MigrationA, new string('A', 64));
        var migrationB = new Migration(902, NameB, sqlB, new string('B', 64));
        return new MigrationenEinspielen(new BL.Migrationen.Migrationen([journalmigration, migrationA, migrationB]));
    }

    private static Task<int> AnzahlTesttabellenAsync(Testdatenbank datenbank)
    {
        return Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, """
            SELECT COUNT(*)
              FROM sys.tables
             WHERE Name IN (N'A', N'B', N'C');
            """);
    }

    private static void PruefeMigrationsfehler(Exception fehler, string praefix)
    {
        Assert.That(fehler, Is.TypeOf<StartVerweigertException>());
        Assert.That(((StartVerweigertException)fehler).Code, Is.EqualTo(Startcode.Migration));
        Assert.That(fehler.Message, Does.StartWith(praefix));
        Assert.That(fehler.Message[praefix.Length..].Trim(), Is.Not.Empty);
    }
}

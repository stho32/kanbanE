using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Migrationen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Einspielwerk;

[TestFixture]
public class MigrationEinspielenTests
{
    [Test]
    public async Task Wenn_eine_migration_eingespielt_wird_dann_stehen_ihre_tabelle_und_ihre_journalzeile_in_der_datenbank()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var migration = new MigrationenAusRessourcen().Lesen()[0];
        var zeitpunkt = new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.FromHours(1));

        await new SqlZugriff().MitVerbindungAsync(datenbank.Verbindungszeichenfolge, async verbindung =>
        {
            await new MigrationEinspielen().EinspielenAsync(verbindung, migration, zeitpunkt, CancellationToken.None);
            return 0;
        });

        var journal = await Journalleser.LiesAsync(datenbank.Verbindungszeichenfolge);
        Assert.That(journal, Has.Count.EqualTo(1));
        Assert.That(journal[0].Nummer, Is.EqualTo(migration.Nummer));
        Assert.That(journal[0].Name, Is.EqualTo(migration.Name));
        Assert.That(journal[0].Pruefsumme, Is.EqualTo(migration.Pruefsumme));
        Assert.That(journal[0].EingespieltAm, Is.EqualTo(zeitpunkt));

        var tabelleExistiert = await TabelleExistiertAsync(datenbank.Verbindungszeichenfolge, "Schemamigration");
        Assert.That(tabelleExistiert, Is.True);
    }

    private static async Task<bool> TabelleExistiertAsync(string verbindungszeichenfolge, string tabelle)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT OBJECT_ID(N'dbo.' + @Tabelle, N'U')";
        befehl.Parameters.AddWithValue("@Tabelle", tabelle);
        var ergebnis = await befehl.ExecuteScalarAsync();
        return ergebnis is not DBNull;
    }
}

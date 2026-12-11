using System.Data;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class AufgabeFortschrittMigrationTests
{
    [Test]
    public async Task Wenn_die_Migration_eingespielt_wird_dann_bleibt_der_Altbestand_leer_und_nur_gueltige_Einzelstaende_passen()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var ziel = datenbank.Verbindungszeichenfolge;
        var (vorher, _) = TrenneMigrationen();
        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);
        await Datenbank.FuehreAusAsync(ziel, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());
            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT NEWID(), N'Altbestand', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
                   FROM dbo.Benutzer b;
            """);

        await new MigrationenEinspielen().EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);

        Assert.That(await Datenbank.ZaehleAsync(ziel, "SELECT COUNT(*) FROM dbo.AufgabeFortschritt;"), Is.Zero);
        await using var verbindung = new SqlConnection(ziel);
        await verbindung.OpenAsync();
        await using var einfuegen = verbindung.CreateCommand();
        einfuegen.CommandText = """
            INSERT INTO dbo.AufgabeFortschritt (AufgabeId, Prozent, Kurzstatus, GesetztAm, GesetztVonBenutzerId, GesetztVonPersonId)
                 SELECT a.Id, @Prozent, @Kurzstatus, a.AngelegtAm, a.AngelegtVonBenutzerId + @Benutzerversatz, p.Id
                   FROM dbo.Aufgabe a
                   CROSS JOIN dbo.Person p;
            """;
        var prozent = einfuegen.Parameters.Add("@Prozent", SqlDbType.Int);
        var kurzstatus = einfuegen.Parameters.Add("@Kurzstatus", SqlDbType.NVarChar, -1);
        var benutzerversatz = einfuegen.Parameters.Add("@Benutzerversatz", SqlDbType.Int);
        benutzerversatz.Value = 0;
        kurzstatus.Value = DBNull.Value;
        foreach (var wert in new[] { -1, 101 })
        {
            prozent.Value = wert;
            Assert.ThrowsAsync<SqlException>(() => einfuegen.ExecuteNonQueryAsync());
        }

        prozent.Value = DBNull.Value;
        Assert.That(Assert.ThrowsAsync<SqlException>(() => einfuegen.ExecuteNonQueryAsync())!.Number, Is.EqualTo(547));
        kurzstatus.Value = "";
        Assert.That(Assert.ThrowsAsync<SqlException>(() => einfuegen.ExecuteNonQueryAsync())!.Number, Is.EqualTo(547));
        kurzstatus.Value = string.Concat(Enumerable.Repeat("\U0001D11E", 120));
        benutzerversatz.Value = 100;
        Assert.That(Assert.ThrowsAsync<SqlException>(() => einfuegen.ExecuteNonQueryAsync())!.Number, Is.EqualTo(547));
        benutzerversatz.Value = 0;
        prozent.Value = 0;
        Assert.That(await einfuegen.ExecuteNonQueryAsync(), Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(ziel, "SELECT Kurzstatus FROM dbo.AufgabeFortschritt;"), Is.EqualTo(kurzstatus.Value));
        Assert.That(Assert.ThrowsAsync<SqlException>(() => einfuegen.ExecuteNonQueryAsync())!.Number, Is.EqualTo(2627));
        await Datenbank.FuehreAusAsync(ziel, "DELETE FROM dbo.AufgabeFortschritt;");
        prozent.Value = 100;
        kurzstatus.Value = DBNull.Value;
        Assert.That(await einfuegen.ExecuteNonQueryAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_0034_nach_dem_Anlegen_abbricht_dann_bleiben_Tabelle_und_Journaleintrag_aus()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var ziel = datenbank.Verbindungszeichenfolge;
        var (vorher, fortschritt) = TrenneMigrationen();
        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);
        var journalVorher = await Journalleser.LiesAsync(ziel);
        vorher.Add(fortschritt with { Sql = fortschritt.Sql + "\nTHROW 51001, 'Probe nach DDL', 1;" });
        var mitAbbruch = new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher));

        var fehler = Assert.ThrowsAsync<StartVerweigertException>(() => mitAbbruch.EinspielenAsync(ziel, DateTimeOffset.UnixEpoch));

        Assert.That(fehler!.Message, Does.Contain("Probe nach DDL"));
        Assert.That(await Journalleser.LiesAsync(ziel), Is.EqualTo(journalVorher));
        Assert.That(await Datenbank.ZaehleAsync(ziel,
            "SELECT COUNT(*) FROM sys.tables WHERE object_id = OBJECT_ID(N'dbo.AufgabeFortschritt');"), Is.Zero);
        await new MigrationenEinspielen().EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);
        Assert.That(await Datenbank.ZaehleAsync(ziel, "SELECT COUNT(*) FROM dbo.AufgabeFortschritt;"), Is.Zero);
    }

    private static (List<Migration> Vorher, Migration Fortschritt) TrenneMigrationen()
    {
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (migration.Nummer == 34)
            {
                return (vorher, migration);
            }

            vorher.Add(migration);
        }

        throw new AssertionException("Migration 0034 fehlt.");
    }
}

using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// R00111 K9 (I0032, F0064, B1116, Matrix F4): die Migration füllt GesetztVonPersonId aus der Person des Benutzers und macht die Spalte zur Pflicht.
[TestFixture]
public sealed class FortschrittHandelndePersonMigrationTests
{
    private const int NummerDerMigration = 36;

    [Test]
    public async Task Wenn_Bestandsfortschritt_vor_der_Migration_liegt_dann_steht_danach_die_Person_des_Benutzers_als_Setzer()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var ziel = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(MigrationenVorDerNummer())).EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);
        await Datenbank.FuehreAusAsync(ziel, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'st', N'Stefan', 1, SYSDATETIMEOFFSET()), (N'mi', N'Mia', 1, SYSDATETIMEOFFSET());
            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm, GeloeschtAm)
                 SELECT p.Id, p.Kuerzel, 'test', 0, 0, SYSDATETIMEOFFSET(),
                        CASE
                            WHEN p.Kuerzel = N'mi'
                            THEN SYSDATETIMEOFFSET()
                            ELSE NULL
                        END
                   FROM dbo.Person p;
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT NEWID(), N'Altbestand ' + b.Anmeldename, SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
                   FROM dbo.Benutzer b;
            INSERT INTO dbo.AufgabeFortschritt (AufgabeId, Prozent, Kurzstatus, GesetztAm, GesetztVonBenutzerId)
                 SELECT a.Id, 50, N'Läuft', a.AngelegtAm, a.AngelegtVonBenutzerId
                   FROM dbo.Aufgabe a;
            """);

        await new MigrationenEinspielen().EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);

        var zeilen = await Datenbank.LiesWertAsync(ziel, """
            SELECT STRING_AGG(CONCAT(p.Kuerzel, '=', q.Kuerzel), ',') WITHIN GROUP (ORDER BY p.Kuerzel)
              FROM dbo.AufgabeFortschritt f
              JOIN dbo.Benutzer           b ON b.Id = f.GesetztVonBenutzerId
              JOIN dbo.Person             p ON p.Id = b.PersonId
              JOIN dbo.Person             q ON q.Id = f.GesetztVonPersonId;
            """);
        Assert.That(zeilen, Is.EqualTo("mi=mi,st=st"), "auch der Fortschritt eines gelöschten Benutzers wandert mit seiner Person");
        var istPflicht = await Datenbank.ZaehleAsync(ziel, """
            SELECT COUNT(*)
              FROM sys.columns
             WHERE object_id = OBJECT_ID(N'dbo.AufgabeFortschritt')
               AND name      = N'GesetztVonPersonId'
               AND is_nullable = 0;
            """);
        Assert.That(istPflicht, Is.EqualTo(1));
        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(ziel, """
            UPDATE dbo.AufgabeFortschritt
               SET GesetztVonPersonId = 0;
            """));
        Assert.That(fehler!.Number, Is.EqualTo(547), "Fremdschlüssel auf dbo.Person");
    }

    private static List<Migration> MigrationenVorDerNummer()
    {
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (migration.Nummer == NummerDerMigration)
            {
                return vorher;
            }

            vorher.Add(migration);
        }

        throw new AssertionException($"Migration {NummerDerMigration:0000} fehlt.");
    }
}

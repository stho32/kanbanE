using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer.Keys;

[TestFixture]
public sealed class ApiKeyMigrationTests
{
    [Test]
    public async Task Wenn_0033_auf_einem_Altkey_eingespielt_wird_dann_bleibt_die_Nutzung_leer_und_eine_Person_ohne_Zeitpunkt_ist_verboten()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var jetzt = new DateTimeOffset(2026, 12, 8, 9, 34, 0, TimeSpan.Zero);
        var alt = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (migration.Nummer < 33)
            {
                alt.Add(migration);
            }
        }
        var altbestand = new KanbanE.BL.Migrationen.Migrationen(alt);
        await new MigrationenEinspielen(altbestand).EinspielenAsync(verbindung, jetzt);
        var sitzung = Sitzungswert.StelleAus(new byte[32], jetzt);
        await new BenutzerRepository(verbindung).LegeSuperadminMitSitzungAnAsync(new Passworthash("Test-Hash"), sitzung, default);
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.ApiKey (KeyId, BenutzerId, Name, SchluesselHash, AngelegtAm)
                 SELECT NEWID(), Id, N'Altkey', REPLICATE('a', 64), AngelegtAm
                   FROM dbo.Benutzer;
            """);

        await new MigrationenEinspielen().EinspielenAsync(verbindung, jetzt);

        Assert.That(await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM sys.columns
             WHERE object_id = OBJECT_ID(N'dbo.ApiKey')
               AND is_nullable = 1
               AND ((name = N'ZuletztBenutztAm' AND TYPE_NAME(user_type_id) = N'datetimeoffset' AND scale = 0)
                 OR (name = N'ZuletztAlsPersonId' AND TYPE_NAME(user_type_id) = N'int'));
            """), Is.EqualTo(2));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM dbo.ApiKey
             WHERE Name = N'Altkey'
               AND ZuletztBenutztAm IS NULL
               AND ZuletztAlsPersonId IS NULL;
            """), Is.EqualTo(1));
        await Datenbank.FuehreAusAsync(verbindung, """
            UPDATE dbo.ApiKey
               SET ZuletztBenutztAm = AngelegtAm
             WHERE Name = N'Altkey';

            UPDATE dbo.ApiKey
               SET ZuletztBenutztAm = NULL
             WHERE Name = N'Altkey';
            """);
        PruefeVerletzung(verbindung, "ZuletztAlsPersonId = (SELECT Id FROM dbo.Person)", "CK_ApiKey_Nutzung");
        PruefeVerletzung(verbindung, "ZuletztBenutztAm = AngelegtAm, ZuletztAlsPersonId = -1", "FK_ApiKey_ZuletztAlsPerson");
        await Datenbank.FuehreAusAsync(verbindung, """
            UPDATE dbo.ApiKey
               SET ZuletztBenutztAm = AngelegtAm,
                   ZuletztAlsPersonId = (SELECT Id FROM dbo.Person)
             WHERE Name = N'Altkey';
            """);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM dbo.ApiKey k
              JOIN dbo.Person p ON p.Id = k.ZuletztAlsPersonId
             WHERE k.Name = N'Altkey'
               AND k.ZuletztBenutztAm = k.AngelegtAm;
            """), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_Migrationen_eingespielt_werden_dann_entsteht_ein_Speicher_ohne_Klartextspalte()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var migrationen = new MigrationenEinspielen();
        await migrationen.EinspielenAsync(verbindung, DateTimeOffset.UtcNow);
        await migrationen.EinspielenAsync(verbindung, DateTimeOffset.UtcNow);

        var spalten = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY column_id)
              FROM sys.columns
             WHERE object_id = OBJECT_ID(N'dbo.ApiKey');
            """);

        Assert.That(spalten, Is.EqualTo("Id,KeyId,BenutzerId,Name,SchluesselHash,AngelegtAm,WiderrufenAm,ZuletztBenutztAm,ZuletztAlsPersonId"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.ApiKey"), Is.Zero);
    }

    private static void PruefeVerletzung(string verbindung, string setzung, string erwarteteRegel)
    {
        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, $"""
            UPDATE dbo.ApiKey
               SET {setzung}
             WHERE Name = N'Altkey';
            """));
        Assert.That(fehler!.Number, Is.EqualTo(547));
        Assert.That(fehler.Message, Does.Contain(erwarteteRegel));
    }
}

using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class BoardArchivierungMigrationTests
{
    [Test]
    public async Task Wenn_0035_eingespielt_wird_dann_bleibt_das_Board_aktiv_und_die_Archivmarke_ist_ein_Paar()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var ziel = datenbank.Verbindungszeichenfolge;
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (migration.Nummer < 35)
            {
                vorher.Add(migration);
            }
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);
        await Datenbank.FuehreAusAsync(ziel, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'mi', N'Mira Imhof', 1, SYSDATETIMEOFFSET());
            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'altsystem', 0);
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'altsystem', N'Altsystem', n.Id, b.AngelegtAm, b.Id, b.AngelegtAm, b.Id
                   FROM dbo.Nummernkreis n
              CROSS JOIN dbo.Benutzer b;
            """);

        await new MigrationenEinspielen().EinspielenAsync(ziel, DateTimeOffset.UnixEpoch);

        const string aktiv = "SELECT COUNT(*) FROM dbo.Board WHERE ArchiviertAm IS NULL AND ArchiviertVonBenutzerId IS NULL;";
        Assert.That(await Datenbank.ZaehleAsync(ziel, aktiv), Is.EqualTo(1));
        VerwirftArchivmarke(ziel, "UPDATE dbo.Board SET ArchiviertAm = AngelegtAm;");
        VerwirftArchivmarke(ziel, "UPDATE dbo.Board SET ArchiviertVonBenutzerId = AngelegtVonBenutzerId;");
        VerwirftArchivmarke(ziel, "UPDATE dbo.Board SET ArchiviertAm = AngelegtAm, ArchiviertVonBenutzerId = -1;");
        Assert.That(await Datenbank.ZaehleAsync(ziel, aktiv), Is.EqualTo(1));
        await Datenbank.FuehreAusAsync(ziel, """
            UPDATE dbo.Board
               SET ArchiviertAm = AngelegtAm,
                   ArchiviertVonBenutzerId = AngelegtVonBenutzerId;
            """);
        Assert.That(await Datenbank.ZaehleAsync(ziel, """
            SELECT COUNT(*)
              FROM dbo.Board
             WHERE ArchiviertAm = AngelegtAm
               AND ArchiviertVonBenutzerId = AngelegtVonBenutzerId;
            """), Is.EqualTo(1));
        await Datenbank.FuehreAusAsync(ziel, "UPDATE dbo.Board SET ArchiviertAm = NULL, ArchiviertVonBenutzerId = NULL;");
        Assert.That(await Datenbank.ZaehleAsync(ziel, aktiv), Is.EqualTo(1));
    }

    private static void VerwirftArchivmarke(string ziel, string sql)
    {
        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(ziel, sql));
        Assert.That(fehler!.Number, Is.EqualTo(547));
    }
}

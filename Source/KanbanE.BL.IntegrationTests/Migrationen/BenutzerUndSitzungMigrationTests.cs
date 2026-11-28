using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Einspielwerk;

[TestFixture]
public class BenutzerUndSitzungMigrationTests
{
    private const string LegeSuperadminAn = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
        VALUES (N'{1}', N'Superadmin', 1, SYSDATETIMEOFFSET());
        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
        VALUES (SCOPE_IDENTITY(), N'{0}', 'pbkdf2-sha512$210000$a$b', 1, 0, SYSDATETIMEOFFSET())
        """;

    [Test]
    public async Task Wenn_die_migrationen_eingespielt_sind_dann_bestehen_benutzer_und_sitzung_mit_ihren_spalten()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();

        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);

        var benutzerspalten = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, """
            SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'Benutzer'
               AND COLUMN_NAME IN ('Id', 'PersonId', 'Anmeldename', 'PasswortHash', 'IstSuperadmin', 'MussPasswortAendern', 'AngelegtAm', 'AngelegtVonBenutzerId')
            """);
        var sitzungsspalten = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, """
            SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'Sitzung'
               AND COLUMN_NAME IN ('IdHash', 'BenutzerId', 'Beginn', 'ZuletztGesehen', 'Ablauf')
            """);
        Assert.That(benutzerspalten, Is.EqualTo(8));
        Assert.That(sitzungsspalten, Is.EqualTo(5));
    }

    [Test]
    public async Task Wenn_ein_zweiter_benutzer_mit_dem_recht_superadmin_angelegt_wird_dann_scheitert_er_mit_2601_und_ein_normaler_benutzer_nicht()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, string.Format(LegeSuperadminAn, "superadmin", "sa"));

        var zweiter = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, string.Format(LegeSuperadminAn, "zweiter", "zw")));
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, string.Format(LegeSuperadminAn.Replace(", 1, 0,", ", 0, 0,", StringComparison.Ordinal), "normal", "no"));

        Assert.That(zweiter!.Number, Is.EqualTo(2601));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer"), Is.EqualTo(2));
    }
}

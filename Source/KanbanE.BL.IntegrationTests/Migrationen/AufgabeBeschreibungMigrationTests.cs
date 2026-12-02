using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0485 (R00043): Stand jeder Aufgabe ab 1, Beschreibung als eigene Zeile, die per Primärschlüssel auf die Aufgabe zeigt.
[TestFixture]
public sealed class AufgabeBeschreibungMigrationTests
{
    private const string MigrationBeschreibung = "_aufgabe_beschreibung.sql";
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private const string MiMitAufgabe = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), N'Altbestand', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b;
        """;

    [Test]
    public async Task Wenn_die_Migration_auf_eine_vorhandene_Aufgabe_trifft_dann_hat_sie_Stand_1_und_keine_Beschreibung()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorBeschreibungAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, MiMitAufgabe);

        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT STRING_AGG(CONCAT(Titel, '|', Version), ';') FROM dbo.Aufgabe;"),
            Is.EqualTo("Altbestand|1"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBeschreibung;"), Is.Zero);
        var zweiterLauf = await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Version = 1;"), Is.EqualTo(1),
            $"zweiter Lauf: {zweiterLauf}");
    }

    [Test]
    public async Task Wenn_eine_Beschreibung_80000_Byte_hat_dann_nimmt_die_Tabelle_sie_an_und_weist_80002_Byte_und_fremde_Kennungen_ab()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiMitAufgabe);
        var zwanzigtausendLachende = string.Concat(Enumerable.Repeat("😀", 20_000));

        await FuegeBeschreibungEinAsync(verbindung, zwanzigtausendLachende, "(SELECT Id FROM dbo.Aufgabe)");

        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT DATALENGTH(Text) FROM dbo.AufgabeBeschreibung;"), Is.EqualTo(80_000L));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Text FROM dbo.AufgabeBeschreibung;"), Is.EqualTo(zwanzigtausendLachende));
        await Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.AufgabeBeschreibung;");
        var zuLang = Assert.ThrowsAsync<SqlException>(() => FuegeBeschreibungEinAsync(verbindung, zwanzigtausendLachende + "a", "(SELECT Id FROM dbo.Aufgabe)"));
        Assert.That(zuLang!.Message, Does.Contain("CK_AufgabeBeschreibung_Text"));
        var leer = Assert.ThrowsAsync<SqlException>(() => FuegeBeschreibungEinAsync(verbindung, "", "(SELECT Id FROM dbo.Aufgabe)"));
        Assert.That(leer!.Message, Does.Contain("CK_AufgabeBeschreibung_Text"), "eine leere Beschreibung ist keine Zeile");
        var fremd = Assert.ThrowsAsync<SqlException>(() => FuegeBeschreibungEinAsync(verbindung, "x", "NEWID()"));
        Assert.That(fremd!.Message, Does.Contain("FK_AufgabeBeschreibung_Aufgabe"));
        var verweis = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id))
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
             WHERE f.name = N'FK_AufgabeBeschreibung_Aufgabe';
            """);
        Assert.That(verweis, Is.EqualTo("Aufgabe.Id"), "Verweis per Primärschlüssel");
    }

    private static async Task FuegeBeschreibungEinAsync(string verbindung, string text, string aufgabeId)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = $"INSERT INTO dbo.AufgabeBeschreibung (AufgabeId, Text) VALUES ({aufgabeId}, @Text);";
        befehl.Parameters.Add(new SqlParameter("@Text", System.Data.SqlDbType.NVarChar, -1) { Value = text });
        await befehl.ExecuteNonQueryAsync();
    }

    private static async Task SpieleEinBisVorBeschreibungAsync(string verbindung)
    {
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieMigrationBeschreibung = migration.Name.EndsWith(MigrationBeschreibung, StringComparison.Ordinal);
            if (istDieMigrationBeschreibung)
            {
                break;
            }

            vorher.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(verbindung, EingespieltAm);
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Aufgabe') AND name = N'Version'"), Is.Zero, "Stand vor der Migration");
    }
}

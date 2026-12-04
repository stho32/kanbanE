using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0596 (R00051; Angriffsmatrix I0104 T3, O2, H2): 500 Codepunkte außerhalb der Grundebene passen, ein Zeichen mehr nicht; die Position ist je
// Aufgabe eindeutig, der Tausch zweier Positionen in einer Anweisung gelingt; alle Verweise zeigen auf Primärschlüssel ohne Kaskade.
[TestFixture]
public sealed class AufgabeTeilaufgabeMigrationTests
{
    private const string MigrationTeilaufgabe = "0026_aufgabe_teilaufgabe.sql";
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 4, 9, 0, 0, TimeSpan.Zero);

    private const string MiMitZweiAufgaben = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), t.Titel, SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b
              CROSS JOIN (VALUES (N'Erste'), (N'Zweite')) t (Titel);
        """;

    [Test]
    public async Task T3_Wenn_500_Codepunkte_ausserhalb_der_Grundebene_kommen_dann_passen_sie_und_501_oder_leer_scheitern_am_Check()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var fuenfhundert = string.Concat(Enumerable.Repeat("😀", 500));

        await FuegeEinAsync(verbindung, fuenfhundert, 1);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Text FROM dbo.AufgabeTeilaufgabe;"), Is.EqualTo(fuenfhundert));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT DATALENGTH(Text) FROM dbo.AufgabeTeilaufgabe;"), Is.EqualTo(2000L));
        var zuLangAusserhalb = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(verbindung, fuenfhundert + "😀", 2));
        Assert.That(zuLangAusserhalb!.Message, Does.Contain("truncated"), "1 002 UTF-16-Einheiten passen nicht in die Spalte");
        var zuLang = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(verbindung, new string('a', 501), 2));
        Assert.That(zuLang!.Message, Does.Contain("CK_AufgabeTeilaufgabe_Text"), "501 Codepunkte der Grundebene trifft der Check");
        var leer = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(verbindung, "", 3));
        Assert.That(leer!.Message, Does.Contain("CK_AufgabeTeilaufgabe_Text"));
    }

    [Test]
    public async Task O2_Wenn_zwei_Zeilen_derselben_Aufgabe_dieselbe_Position_haben_wollen_dann_scheitert_es_und_der_Tausch_in_einer_Anweisung_gelingt()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await FuegeEinAsync(verbindung, "A", 1);
        await FuegeEinAsync(verbindung, "B", 2);

        var doppelt = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(verbindung, "C", 2));
        await Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.AufgabeTeilaufgabe SET Position = 3 - Position;");

        Assert.That(doppelt!.Message, Does.Contain("UQ_AufgabeTeilaufgabe_Position"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung,
            "SELECT STRING_AGG(Text, ',') WITHIN GROUP (ORDER BY Position) FROM dbo.AufgabeTeilaufgabe;"), Is.EqualTo("B,A"));
    }

    [Test]
    public async Task O2_Wenn_zwei_verschiedene_Aufgaben_Position_1_haben_wollen_dann_gelingt_beides_und_nur_die_doppelte_Position_derselben_Aufgabe_scheitert()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        await FuegeEinAsync(verbindung, "Erste Aufgabe", 1, "Erste");
        await FuegeEinAsync(verbindung, "Zweite Aufgabe", 1, "Zweite");
        var doppelt = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(verbindung, "noch eine", 1, "Zweite"));

        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeTeilaufgabe WHERE Position = 1;"), Is.EqualTo(2),
            "dieselbe Position an zwei Aufgaben ist erlaubt");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(DISTINCT AufgabeId) FROM dbo.AufgabeTeilaufgabe;"), Is.EqualTo(2));
        Assert.That(doppelt!.Message, Does.Contain("UQ_AufgabeTeilaufgabe_Position"), "die doppelte Position derselben Aufgabe trifft die Eindeutigkeit");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeTeilaufgabe;"), Is.EqualTo(2), "der abgewiesene Platz hinterlässt nichts");
    }

    [Test]
    public async Task B0596_Wenn_die_Migration_0026_abbricht_dann_bleiben_weder_Tabelle_noch_Journaleintrag()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var alle = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieTeilaufgabenmigration = migration.Name.EndsWith(MigrationTeilaufgabe, StringComparison.Ordinal);
            if (istDieTeilaufgabenmigration)
            {
                alle.Add(migration with { Sql = migration.Sql + "\nTHROW 50001, 'Abbruchmarke', 1;" });
                break;
            }

            alle.Add(migration);
        }

        var fehler = Assert.CatchAsync(async () =>
            await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(alle)).EinspielenAsync(verbindung, EingespieltAm));

        Assert.That(fehler!.Message, Does.Contain("Abbruchmarke"), "die Migration 0026 selbst scheitert, nicht eine frühere");
        Assert.That(fehler.Message, Does.Contain(MigrationTeilaufgabe));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT OBJECT_ID(N'dbo.AufgabeTeilaufgabe', N'U');"), Is.EqualTo(DBNull.Value));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Schemamigration WHERE Id = 26;"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Schemamigration;"), Is.EqualTo(alle.Count - 1), "frühere Migrationen bleiben eingespielt");
    }

    [Test]
    public async Task H2_Wenn_die_Tabelle_besteht_dann_zeigen_alle_Verweise_auf_Primaerschluessel_ohne_Kaskade_und_keine_Spalte_traegt_ein_Kuerzel()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(f.name, '>', OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id),
                              '|', f.delete_referential_action_desc) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY f.name)
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
             WHERE f.parent_object_id = OBJECT_ID(N'dbo.AufgabeTeilaufgabe');
            """);

        Assert.That(verweise, Is.EqualTo("FK_AufgabeTeilaufgabe_AngelegtBenutzer>Benutzer.Id|NO_ACTION;FK_AufgabeTeilaufgabe_AngelegtPerson>Person.Id|NO_ACTION;"
            + "FK_AufgabeTeilaufgabe_Aufgabe>Aufgabe.Id|NO_ACTION;FK_AufgabeTeilaufgabe_GeaendertBenutzer>Benutzer.Id|NO_ACTION;"
            + "FK_AufgabeTeilaufgabe_GeaendertPerson>Person.Id|NO_ACTION"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.AufgabeTeilaufgabe') AND (name LIKE N'%Kuerzel%' OR name LIKE N'%Kennung%');"), Is.Zero);
    }

    private static async Task<Testdatenbank> EingespielteWeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiMitZweiAufgaben);
        return datenbank;
    }

    // Standardmäßig an der ersten Aufgabe (nach Titel), damit eine doppelte Position derselben Aufgabe möglich ist.
    private static async Task FuegeEinAsync(string verbindung, string text, int position, string aufgabe = "Erste")
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.AufgabeTeilaufgabe (Id, AufgabeId, Position, Text, AngelegtAm, AngelegtVonBenutzerId, AngelegtVonPersonId,
                                                GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
                 SELECT NEWID(), a.Id, @Position, @Text, SYSDATETIMEOFFSET(), b.Id, b.PersonId, SYSDATETIMEOFFSET(), b.Id, b.PersonId
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Benutzer b
                  WHERE a.Titel = @Aufgabe;
            """;
        befehl.Parameters.AddWithValue("@Position", position);
        befehl.Parameters.AddWithValue("@Aufgabe", aufgabe);
        befehl.Parameters.Add(new SqlParameter("@Text", System.Data.SqlDbType.NVarChar, -1) { Value = text });
        await befehl.ExecuteNonQueryAsync();
    }
}

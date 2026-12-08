using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Transkripterfassung;

// B0957 (R00098 K1; ADR-0059): die Vorgabe der Instanz ist genau eine Zeile mit Anfangswert „an“ und ohne Setzer; der Board-Wert ist je Board höchstens eine Zeile,
// fehlt sie, ist der Wert ungesetzt; Verweise nur auf Primärschlüssel.
[TestFixture]
public sealed class TranskripterfassungMigrationTests
{
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    private const string MiUndZweiBoards = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
             VALUES ('global', 'test', 0);

        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT t.Slug, t.Slug, n.Id, SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b
              CROSS JOIN dbo.Nummernkreis n
              CROSS JOIN (VALUES (N'entwicklung'), (N'personal')) t (Slug);
        """;

    [Test]
    public async Task Wenn_die_Migration_eingespielt_ist_dann_gibt_es_genau_eine_Vorgabe_auf_an_ohne_Setzer_und_keinen_Board_Wert()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var vorgabe = await Datenbank.LiesWertAsync(verbindung,
            "SELECT CONCAT(Id, '|', Erfassen, '|', ISNULL(CONVERT(VARCHAR(40), GesetztAm), 'leer'), '|', ISNULL(CONVERT(VARCHAR(20), GesetztVonBenutzerId), 'leer')) FROM dbo.Transkriptvorgabe;");

        Assert.That(vorgabe, Is.EqualTo("1|1|leer|leer"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Transkriptvorgabe;"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardTranskriptwert;"), Is.Zero);
    }

    [Test]
    public async Task Wenn_eine_zweite_Vorgabezeile_oder_ein_Setzer_ohne_Zeitpunkt_eingetragen_wird_dann_weist_die_Tabelle_es_ab()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var zweite = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung,
            "INSERT INTO dbo.Transkriptvorgabe (Id, Erfassen) VALUES (2, 0);"));
        var ohneZeitpunkt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung,
            "UPDATE dbo.Transkriptvorgabe SET GesetztVonBenutzerId = (SELECT MIN(Id) FROM dbo.Benutzer);"));

        Assert.That(zweite!.Message, Does.Contain("CK_Transkriptvorgabe_EineZeile"));
        Assert.That(ohneZeitpunkt!.Message, Does.Contain("CK_Transkriptvorgabe_Setzung"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Transkriptvorgabe;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Board_einen_zweiten_Wert_bekommt_oder_unbekannt_ist_dann_weist_die_Tabelle_es_ab()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await TrageBoardwertEinAsync(verbindung, "personal", true);

        var doppelt = Assert.ThrowsAsync<SqlException>(() => TrageBoardwertEinAsync(verbindung, "personal", false));
        var unbekannt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 SELECT 999999, 1, SYSDATETIMEOFFSET(), Id FROM dbo.Benutzer;
            """));

        Assert.That(doppelt!.Message, Does.Contain("PK_BoardTranskriptwert"));
        Assert.That(unbekannt!.Message, Does.Contain("FK_BoardTranskriptwert_Board"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardTranskriptwert;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Board_mit_Wert_geloescht_wird_dann_geht_seine_Zeile_mit_und_die_eines_anderen_Boards_bleibt()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await TrageBoardwertEinAsync(verbindung, "personal", true);
        await TrageBoardwertEinAsync(verbindung, "entwicklung", false);

        await Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.Board WHERE Slug = N'personal';");

        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(b.Slug, '=', w.Erfassen), ';')
              FROM dbo.BoardTranskriptwert w
              JOIN dbo.Board               b ON b.Id = w.BoardId;
            """), Is.EqualTo("entwicklung=0"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardTranskriptwert;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Tabellen_bestehen_dann_zeigen_die_Verweise_auf_Primaerschluessel_und_keine_Spalte_traegt_Slug_Kuerzel_oder_Titel()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(f.parent_object_id), '.', f.name, '>', OBJECT_NAME(f.referenced_object_id), '.',
                              COL_NAME(fc.referenced_object_id, fc.referenced_column_id), '|', f.delete_referential_action_desc) COLLATE DATABASE_DEFAULT, ';')
                   WITHIN GROUP (ORDER BY f.name)
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
             WHERE f.parent_object_id IN (OBJECT_ID(N'dbo.Transkriptvorgabe'), OBJECT_ID(N'dbo.BoardTranskriptwert'));
            """);

        Assert.That(verweise, Is.EqualTo("BoardTranskriptwert.FK_BoardTranskriptwert_Benutzer>Benutzer.Id|NO_ACTION;"
            + "BoardTranskriptwert.FK_BoardTranskriptwert_Board>Board.Id|CASCADE;"
            + "Transkriptvorgabe.FK_Transkriptvorgabe_Benutzer>Benutzer.Id|NO_ACTION"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM sys.columns
             WHERE object_id IN (OBJECT_ID(N'dbo.Transkriptvorgabe'), OBJECT_ID(N'dbo.BoardTranskriptwert'))
               AND (name LIKE N'%Slug%' OR name LIKE N'%Kuerzel%' OR name LIKE N'%Titel%');
            """), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Migration_abbricht_dann_bleiben_weder_Tabellen_noch_Journaleintrag()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var alle = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieTranskripterfassung = migration.Name.EndsWith("_transkripterfassung.sql", StringComparison.Ordinal);
            if (istDieTranskripterfassung)
            {
                alle.Add(migration with { Sql = migration.Sql + "\nTHROW 50001, 'Abbruchmarke', 1;" });
                break;
            }

            alle.Add(migration);
        }

        var fehler = Assert.CatchAsync(async () =>
            await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(alle)).EinspielenAsync(verbindung, EingespieltAm));

        Assert.That(fehler!.Message, Does.Contain("Abbruchmarke"), "die Migration selbst scheitert, nicht eine frühere");
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT OBJECT_ID(N'dbo.Transkriptvorgabe', N'U');"), Is.EqualTo(DBNull.Value));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT OBJECT_ID(N'dbo.BoardTranskriptwert', N'U');"), Is.EqualTo(DBNull.Value));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Schemamigration;"), Is.EqualTo(alle.Count - 1), "frühere Migrationen bleiben eingespielt");
    }

    private static async Task<Testdatenbank> EingespielteWeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiUndZweiBoards);
        return datenbank;
    }

    private static Task TrageBoardwertEinAsync(string verbindung, string slug, bool erfassen) => Datenbank.FuehreAusAsync(verbindung, $"""
        INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
             SELECT bo.Id, {(erfassen ? 1 : 0)}, SYSDATETIMEOFFSET(), be.Id
               FROM dbo.Board bo
              CROSS JOIN dbo.Benutzer be
              WHERE bo.Slug = N'{slug}';
        """);
}

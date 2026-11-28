using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class BoardsMigrationTests
{
    private static readonly DateTimeOffset EingespieltAm = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_migriert_wird_dann_bestehen_die_fuenf_Tabellen_und_die_Ereignisfolge()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);

        var tabellen = await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM sys.tables
             WHERE schema_id = SCHEMA_ID('dbo')
               AND name IN ('Nummernkreis', 'Board', 'Spalte', 'BoardRecht', 'BoardEreignis');
            """);
        var sequenzen = await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM sys.sequences
             WHERE schema_id = SCHEMA_ID('dbo')
               AND name = 'EreignisNr';
            """);
        Assert.That(tabellen, Is.EqualTo(5));
        Assert.That(sequenzen, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Slug_bereits_vergeben_ist_dann_weist_die_Datenbank_ein_zweites_Board_ab()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());
            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 SELECT Id, N'mi', 'test', 0, 0, SYSDATETIMEOFFSET()
                   FROM dbo.Person;
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'entwicklung', 0);
            """);
        const string einfuegen = """
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'entwicklung', N'Entwicklung', n.Id, SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
                   FROM dbo.Nummernkreis n
              CROSS JOIN dbo.Benutzer b;
            """;
        await Datenbank.FuehreAusAsync(verbindung, einfuegen);

        var konflikt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, einfuegen));

        Assert.That(konflikt!.Number, Is.AnyOf(2601, 2627));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Board"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_Historie_geschrieben_wurde_dann_sperrt_der_Trigger_Update_und_Delete_aber_nicht_Truncate()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, """
            DECLARE @Jetzt DATETIMEOFFSET = SYSDATETIMEOFFSET();
            INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, NeuerWert)
                 VALUES (1, @Jetzt, @Jetzt, 0, 1, 'board.angelegt', N'{"slug":"entwicklung"}');
            """);

        var update = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung,
            "UPDATE dbo.BoardEreignis SET Art = 'andere.art'"));
        var delete = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.BoardEreignis"));

        Assert.That(update!.Number, Is.EqualTo(50001));
        Assert.That(delete!.Number, Is.EqualTo(50001));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.angelegt'"),
            Is.EqualTo(1));
        await Datenbank.FuehreAusAsync(verbindung, "TRUNCATE TABLE dbo.BoardEreignis");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis"), Is.Zero);
    }
}

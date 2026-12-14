using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class BoardAnsehenMigrationTests
{
    private static readonly DateTimeOffset EingespieltAm = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_migriert_wird_dann_haben_Platz_und_BoardNutzung_ihre_Schluessel_und_Platz_zeigt_seit_0006_auf_die_Aufgabe()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);

        var schluessel = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(i.object_id), ':', i.name, ':', i.is_primary_key, i.is_unique, ':', s.Spalten), '|')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(i.object_id), i.name)
              FROM sys.indexes i
             CROSS APPLY
                   (
                       SELECT STRING_AGG(CONCAT(c.name, IIF(ic.is_descending_key = 1, ' DESC', ''),
                                                IIF(ic.is_included_column = 1, ' INCLUDE', '')), ',')
                              WITHIN GROUP (ORDER BY ic.is_included_column, ic.key_ordinal, c.name) AS Spalten
                         FROM sys.index_columns ic
                         JOIN sys.columns c ON c.object_id = ic.object_id
                                           AND c.column_id = ic.column_id
                        WHERE ic.object_id = i.object_id
                          AND ic.index_id = i.index_id
                   ) s
             WHERE i.object_id IN (OBJECT_ID('dbo.Platz'), OBJECT_ID('dbo.BoardNutzung'))
               AND i.type > 0;
            """);
        var fremdschluessel = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(parent_object_id), '->', OBJECT_NAME(referenced_object_id)), '|')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(parent_object_id), OBJECT_NAME(referenced_object_id))
              FROM sys.foreign_keys
             WHERE parent_object_id IN (OBJECT_ID('dbo.Platz'), OBJECT_ID('dbo.BoardNutzung'));
            """);

        Assert.That(schluessel, Is.EqualTo(
            "BoardNutzung:IX_BoardNutzung_Benutzer_ZuletztAm:00:BenutzerId,ZuletztAm DESC,BoardId INCLUDE|" +
            "BoardNutzung:PK_BoardNutzung:11:BenutzerId,BoardId|" +
            "Platz:IX_Platz_Aufgabe:00:AufgabeId,BoardId INCLUDE,SpalteId INCLUDE|" +
            "Platz:PK_Platz:11:BoardId,SpalteId,Position|" +
            "Platz:UQ_Platz_Board_Aufgabe:01:BoardId,AufgabeId"));
        Assert.That(fremdschluessel, Is.EqualTo("BoardNutzung->Benutzer|BoardNutzung->Board|Platz->Aufgabe|Platz->Board|Platz->Spalte"));
    }

    [Test]
    public async Task Wenn_dieselbe_Aufgabe_oder_dieselbe_Position_zweimal_platziert_wird_dann_weist_die_Datenbank_ab()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await LegeBoardMitSpalteAnAsync(verbindung);
        const string platziere = """
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT @AufgabeId, N'Aufgabe', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
                   FROM dbo.Benutzer b
                  WHERE NOT EXISTS
                        (
                            SELECT 1
                              FROM dbo.Aufgabe a
                             WHERE a.Id = @AufgabeId
                        );

            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 SELECT s.BoardId, s.Id, @Position, @AufgabeId
                   FROM dbo.Spalte s;
            """;
        var aufgabe = Guid.NewGuid();
        await PlatziereAsync(verbindung, platziere, 10, aufgabe);

        var aufgabeDoppelt = Assert.ThrowsAsync<SqlException>(() => PlatziereAsync(verbindung, platziere, 20, aufgabe));
        var positionDoppelt = Assert.ThrowsAsync<SqlException>(() => PlatziereAsync(verbindung, platziere, 10, Guid.NewGuid()));

        Assert.That(aufgabeDoppelt!.Number, Is.EqualTo(2627));
        Assert.That(aufgabeDoppelt.Message, Does.Contain("UQ_Platz_Board_Aufgabe"));
        Assert.That(positionDoppelt!.Number, Is.EqualTo(2627));
        Assert.That(positionDoppelt.Message, Does.Contain("PK_Platz"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Platz"), Is.EqualTo(1));
        await PlatziereAsync(verbindung, platziere, 20, Guid.NewGuid());
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Platz"), Is.EqualTo(2), "Positivkontrolle: andere Aufgabe an anderer Position");
    }

    [Test]
    public async Task Wenn_ein_Benutzer_dasselbe_Board_zweimal_merkt_dann_weist_die_Datenbank_die_zweite_Zeile_ab()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await LegeBoardMitSpalteAnAsync(verbindung);
        const string merke = """
            INSERT INTO dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)
                 SELECT b.AngelegtVonBenutzerId, b.Id, SYSDATETIMEOFFSET()
                   FROM dbo.Board b;
            """;
        await Datenbank.FuehreAusAsync(verbindung, merke);

        var doppelt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, merke));

        Assert.That(doppelt!.Number, Is.EqualTo(2627));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardNutzung"), Is.EqualTo(1));
    }

    private static async Task LegeBoardMitSpalteAnAsync(string verbindung)
    {
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'entwicklung', 0);

            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'entwicklung', N'Entwicklung', n.Id, SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
                   FROM dbo.Nummernkreis n
             CROSS JOIN dbo.Benutzer b;

            INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId,
                                    GeaendertAm, GeaendertVonBenutzerId)
                 SELECT b.Id, N'Zu erledigen', 1, SYSDATETIMEOFFSET(), b.AngelegtVonBenutzerId,
                        SYSDATETIMEOFFSET(), b.AngelegtVonBenutzerId
                   FROM dbo.Board b;
            """);
    }

    private static async Task PlatziereAsync(string verbindung, string sql, long position, Guid aufgabe)
    {
        await using var sqlVerbindung = new SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.CommandText = sql;
        befehl.Parameters.AddWithValue("@Position", position);
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        await befehl.ExecuteNonQueryAsync();
    }
}

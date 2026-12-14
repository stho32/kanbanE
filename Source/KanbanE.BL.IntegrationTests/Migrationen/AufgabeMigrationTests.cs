using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class AufgabeMigrationTests
{
    private static readonly DateTimeOffset EingespieltAm = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private const string MiMitEntwicklung = """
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
        """;

    private const string LegeAufgabeAn = """
        INSERT INTO dbo.Aufgabe (Id, NummernkreisId, Nummer, Titel, AngelegtAm, AngelegtVonBenutzerId,
                                 GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), @KreisId, @Nummer, N'Aufgabe', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b;
        """;

    [Test]
    public async Task Wenn_migriert_wird_dann_bestehen_Aufgabe_Zustaendige_Folge_und_Historie_mit_ihren_Schluesseln()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);

        var indizes = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(i.object_id), ':', i.name, ':', i.is_unique, ':', s.Spalten, ':', ISNULL(i.filter_definition, '')), '|')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(i.object_id), i.name)
              FROM sys.indexes i
             CROSS APPLY
                   (
                       SELECT STRING_AGG(CONCAT(c.name, IIF(ic.is_included_column = 1, ' INCLUDE', '')), ',')
                              WITHIN GROUP (ORDER BY ic.is_included_column, ic.key_ordinal, c.name) AS Spalten
                         FROM sys.index_columns ic
                         JOIN sys.columns c ON c.object_id = ic.object_id
                                           AND c.column_id = ic.column_id
                        WHERE ic.object_id = i.object_id
                          AND ic.index_id = i.index_id
                   ) s
             WHERE i.object_id IN (OBJECT_ID('dbo.Aufgabe'), OBJECT_ID('dbo.AufgabeZustaendige'),
                                   OBJECT_ID('dbo.AufgabeEreignis'), OBJECT_ID('dbo.Spaltenwechsel'))
               AND i.type > 0;
            """);
        var fremdschluessel = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(parent_object_id), '->', OBJECT_NAME(referenced_object_id)), '|')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(parent_object_id), OBJECT_NAME(referenced_object_id))
              FROM sys.foreign_keys
             WHERE parent_object_id IN (OBJECT_ID('dbo.Aufgabe'), OBJECT_ID('dbo.AufgabeZustaendige'), OBJECT_ID('dbo.Platz'));
            """);
        var folge = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(CAST(start_value AS BIGINT), '|', CAST(increment AS BIGINT), '|', is_cached, '|', TYPE_NAME(system_type_id))
              FROM sys.sequences
             WHERE name = N'PlatzOben';
            """);

        Assert.That(indizes, Is.EqualTo(
            "Aufgabe:PK_Aufgabe:1:Id:|" +
            "Aufgabe:UX_Aufgabe_Eingang:1:Eingang:|" +
            "Aufgabe:UX_Aufgabe_Nummer:1:NummernkreisId,Nummer:([Nummer] IS NOT NULL)|" +
            "AufgabeEreignis:IX_AufgabeEreignis_Aufgabe:0:AufgabeId,Nr:|" +
            "AufgabeEreignis:PK_AufgabeEreignis:1:Nr:|" +
            "AufgabeZustaendige:IX_AufgabeZustaendige_Person:0:PersonId,AufgabeId:|" +
            "AufgabeZustaendige:PK_AufgabeZustaendige:1:AufgabeId,PersonId:|" +
            "Spaltenwechsel:IX_Spaltenwechsel_Aufgabe:0:AufgabeId,Nr:|" +
            "Spaltenwechsel:IX_Spaltenwechsel_Board_Zeitpunkt:0:BoardId,Zeitpunkt,AufgabeId INCLUDE,NachSpalteId INCLUDE,VonSpalteId INCLUDE:|" +
            "Spaltenwechsel:PK_Spaltenwechsel:1:Nr:"));
        Assert.That(fremdschluessel, Is.EqualTo(
            "Aufgabe->Benutzer|Aufgabe->Benutzer|Aufgabe->Klasse|Aufgabe->Nummernkreis|AufgabeZustaendige->Aufgabe|AufgabeZustaendige->Person|" +
            "Platz->Aufgabe|Platz->Board|Platz->Spalte"));
        Assert.That(folge, Is.EqualTo("0|-1024|1|bigint"));
    }

    [Test]
    public async Task Wenn_zwei_Aufgaben_ohne_Nummer_und_zwei_mit_derselben_Nummer_entstehen_dann_scheitert_nur_die_doppelte_Nummer()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiMitEntwicklung);
        var kreis = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Nummernkreis"))!;

        await FuehreAusAsync(verbindung, LegeAufgabeAn, ("@KreisId", DBNull.Value), ("@Nummer", DBNull.Value));
        await FuehreAusAsync(verbindung, LegeAufgabeAn, ("@KreisId", DBNull.Value), ("@Nummer", DBNull.Value));
        await FuehreAusAsync(verbindung, LegeAufgabeAn, ("@KreisId", kreis), ("@Nummer", 1L));
        var doppelt = Assert.ThrowsAsync<SqlException>(() => FuehreAusAsync(verbindung, LegeAufgabeAn, ("@KreisId", kreis), ("@Nummer", 1L)));

        Assert.That(doppelt!.Number, Is.EqualTo(2601));
        Assert.That(doppelt.Message, Does.Contain("UX_Aufgabe_Nummer"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe"), Is.EqualTo(3));
        await FuehreAusAsync(verbindung, LegeAufgabeAn, ("@KreisId", kreis), ("@Nummer", 2L));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe"), Is.EqualTo(4), "Positivkontrolle: nächste Nummer");
    }

    [TestCase("UPDATE dbo.AufgabeEreignis SET Art = 'x';")]
    [TestCase("DELETE FROM dbo.AufgabeEreignis;")]
    [TestCase("UPDATE dbo.Spaltenwechsel SET NachSpalteId = 0;")]
    [TestCase("DELETE FROM dbo.Spaltenwechsel;")]
    public async Task Wenn_die_Historie_geaendert_oder_geloescht_werden_soll_dann_endet_es_mit_50001(string aenderung)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, AufgabeId)
                 VALUES (SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 0, 1, 'aufgabe.angelegt', NEWID());

            INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, AufgabeId, BoardId, NachSpalteId)
                 VALUES (SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 0, 1, NEWID(), 1, 1);
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, aenderung));

        Assert.That(fehler!.Number, Is.EqualTo(50001));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Spaltenwechsel"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Platz_auf_eine_fehlende_Aufgabe_oder_eine_Zustaendige_auf_eine_fehlende_Person_zeigt_dann_scheitert_es_mit_547()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiMitEntwicklung);
        await FuehreAusAsync(verbindung, LegeAufgabeAn, ("@KreisId", DBNull.Value), ("@Nummer", DBNull.Value));
        var aufgabe = (Guid)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Aufgabe"))!;
        const string platziere = """
            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 SELECT s.BoardId, s.Id, 0, @AufgabeId
                   FROM dbo.Spalte s;
            """;
        const string zustaendig = """
            INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
                 VALUES (@AufgabeId, @PersonId);
            """;

        var ohneAufgabe = Assert.ThrowsAsync<SqlException>(() => FuehreAusAsync(verbindung, platziere, ("@AufgabeId", Guid.NewGuid())));
        var mi = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'mi'"))!;
        var fehlendePerson = Assert.ThrowsAsync<SqlException>(() => FuehreAusAsync(verbindung, zustaendig, ("@AufgabeId", aufgabe), ("@PersonId", mi + 100)));

        Assert.That(ohneAufgabe!.Number, Is.EqualTo(547));
        Assert.That(fehlendePerson!.Number, Is.EqualTo(547));
        await FuehreAusAsync(verbindung, platziere, ("@AufgabeId", aufgabe));
        await FuehreAusAsync(verbindung, zustaendig, ("@AufgabeId", aufgabe), ("@PersonId", mi));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Platz"), Is.EqualTo(1), "Positivkontrolle: vorhandene Aufgabe");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeZustaendige"), Is.EqualTo(1), "Positivkontrolle: vorhandene Person");
    }

    [Test]
    public async Task Wenn_0006_auf_einen_Bestand_mit_Boards_Nutzung_und_Plaetzen_ohne_Aufgabe_eingespielt_wird_dann_bleibt_alles_ausser_den_Plaetzen()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorAufgabeAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, MiMitEntwicklung);
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe)
                 SELECT Id, AngelegtVonBenutzerId, 3
                   FROM dbo.Board;

            INSERT INTO dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)
                 SELECT AngelegtVonBenutzerId, Id, SYSDATETIMEOFFSET()
                   FROM dbo.Board;

            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 SELECT s.BoardId, s.Id, 10, NEWID()
                   FROM dbo.Spalte s;
            """);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Platz"), Is.EqualTo(1), "Vorher-Stand mit Platz ohne Aufgabe");

        const int versionAufgabe = 6;
        var bisAufgabe = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (migration.Nummer <= versionAufgabe)
            {
                bisAufgabe.Add(migration);
            }
        }

        var aufgabenstand = new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(bisAufgabe));
        var bericht = await aufgabenstand.EinspielenAsync(verbindung, EingespieltAm);

        Assert.That(bericht.AnzahlEingespielt, Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Platz"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Board"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Spalte"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardRecht"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardNutzung"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM sys.foreign_keys WHERE name = N'FK_Platz_Aufgabe'"), Is.EqualTo(1));
        Assert.That((await aufgabenstand.EinspielenAsync(verbindung, EingespieltAm)).AnzahlEingespielt, Is.Zero,
            "ein zweiter Start desselben Migrationsstands spielt nichts mehr ein");
    }

    private static async Task SpieleEinBisVorAufgabeAsync(string verbindung)
    {
        var bisFuenfte = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieMigrationAufgabe = migration.Name.EndsWith("_aufgabe.sql", StringComparison.Ordinal);
            if (istDieMigrationAufgabe)
            {
                break;
            }

            bisFuenfte.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(bisFuenfte)).EinspielenAsync(verbindung, EingespieltAm);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM sys.tables WHERE name = N'Aufgabe'"), Is.Zero, "Stand vor 0006");
    }

    private static async Task FuehreAusAsync(string verbindung, string sql, params (string Name, object Wert)[] parameter)
    {
        await using var sqlVerbindung = new SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.CommandText = sql;
        foreach (var (name, wert) in parameter)
        {
            befehl.Parameters.AddWithValue(name, wert);
        }

        await befehl.ExecuteNonQueryAsync();
    }
}

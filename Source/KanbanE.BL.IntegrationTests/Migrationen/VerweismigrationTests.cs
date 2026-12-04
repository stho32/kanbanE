using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0505, B0506: Migration der Verweise auf dem Bestand über den echten Läufer
// (R00044 Kriterien „Update auf dem Bestand“ und „Anwendungskürzel“; Angriffsmatrix I0196 K3, B1–B5, B7–B9, C1).
[TestFixture]
public sealed class VerweismigrationTests
{
    private const string PaareVorher = """
        SELECT STRING_AGG(CONCAT(a.Nummer, ':', p.Kuerzel), ',') WITHIN GROUP (ORDER BY a.Nummer, p.Kuerzel)
          FROM dbo.AufgabeZustaendige z
          JOIN dbo.Aufgabe            a ON a.Id = z.AufgabeId
          JOIN dbo.Person             p ON p.Kuerzel = z.Kuerzel;
        """;

    private const string PaareNachher = """
        SELECT STRING_AGG(CONCAT(a.Nummer, ':', p.Kuerzel), ',') WITHIN GROUP (ORDER BY a.Nummer, p.Kuerzel)
          FROM dbo.AufgabeZustaendige z
          JOIN dbo.Aufgabe            a ON a.Id = z.AufgabeId
          JOIN dbo.Person             p ON p.Id = z.PersonId;
        """;

    private const string Anwendungen = """
        SELECT STRING_AGG(CONCAT(CAST(Kuerzel AS NVARCHAR(8)) COLLATE DATABASE_DEFAULT, N'|', Name COLLATE DATABASE_DEFAULT, N'|',
                                ISNULL(Repository COLLATE DATABASE_DEFAULT, N'<null>')), ';')
               WITHIN GROUP (ORDER BY Kuerzel)
          FROM dbo.Anwendung;
        """;

    private const string Historie = """
        SELECT CONCAT
               (
                   (
                       SELECT STRING_AGG(CONCAT(Nr, '|', Art, '|', CONVERT(VARCHAR(40), Zeitpunkt, 127), '|', AlterWert, '|', NeuerWert), '#')
                              WITHIN GROUP (ORDER BY Nr)
                         FROM dbo.AufgabeEreignis
                   ), '§',
                   (
                       SELECT STRING_AGG(CONCAT(Nr, '|', AufgabeId, '|', CONVERT(VARCHAR(40), Zeitpunkt, 127), '|', NachSpalteId), '#')
                              WITHIN GROUP (ORDER BY Nr)
                         FROM dbo.Spaltenwechsel
                   ), '§',
                   (
                       SELECT STRING_AGG(CONCAT(Nr, '|', Art, '|', CONVERT(VARCHAR(40), Zeitpunkt, 127), '|', AlterWert, '|', NeuerWert), '#')
                              WITHIN GROUP (ORDER BY Nr)
                         FROM dbo.BoardEreignis
                   ), '§',
                   (
                       SELECT STRING_AGG(CONCAT(Nr, '|', Art, '|', CONVERT(VARCHAR(40), Zeitpunkt, 127), '|', AlterWert, '|', NeuerWert), '#')
                              WITHIN GROUP (ORDER BY Nr)
                         FROM dbo.BenutzerEreignis
                   )
               );
        """;

    private const string Spalten = """
        SELECT STRING_AGG(CONCAT(OBJECT_NAME(object_id), '.', name COLLATE DATABASE_DEFAULT), ',') WITHIN GROUP (ORDER BY OBJECT_NAME(object_id), column_id)
          FROM sys.columns
         WHERE object_id IN (OBJECT_ID(N'dbo.AufgabeZustaendige'), OBJECT_ID(N'dbo.Anwendung'));
        """;

    private const string Schluessel = """
        SELECT STRING_AGG(CONCAT(OBJECT_NAME(i.object_id), ':', i.name COLLATE DATABASE_DEFAULT, ':', c.name COLLATE DATABASE_DEFAULT), ',')
               WITHIN GROUP (ORDER BY OBJECT_NAME(i.object_id), i.name, ic.key_ordinal)
          FROM sys.indexes       i
          JOIN sys.index_columns ic ON ic.object_id = i.object_id
                                   AND ic.index_id = i.index_id
          JOIN sys.columns       c ON c.object_id = ic.object_id
                                  AND c.column_id = ic.column_id
         WHERE i.object_id IN (OBJECT_ID(N'dbo.AufgabeZustaendige'), OBJECT_ID(N'dbo.Anwendung'));
        """;

    private const string Fremdschluessel = """
        SELECT STRING_AGG(CONCAT(fk.name COLLATE DATABASE_DEFAULT, '->', OBJECT_NAME(fk.referenced_object_id), '(', c.name COLLATE DATABASE_DEFAULT, ')'), ',') WITHIN GROUP (ORDER BY fk.name)
          FROM sys.foreign_keys        fk
          JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
          JOIN sys.columns             c ON c.object_id = fkc.referenced_object_id
                                        AND c.column_id = fkc.referenced_column_id
         WHERE fk.parent_object_id = OBJECT_ID(N'dbo.AufgabeZustaendige');
        """;

    [Test]
    public async Task Wenn_kanbanE_auf_dem_Bestand_startet_dann_bleiben_alle_Paare_Anwendungen_und_Ereigniszeilen_und_ein_zweiter_Start_spielt_nichts_ein()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBestandAnAsync(verbindung);
        var paareVorher = await Datenbank.LiesWertAsync(verbindung, PaareVorher);
        var anwendungenVorher = await Datenbank.LiesWertAsync(verbindung, Anwendungen);
        var historieVorher = await Datenbank.LiesWertAsync(verbindung, Historie);
        Assert.That(paareVorher, Is.EqualTo("1:kd,1:mi,2:mi,3:7,3:kd,4:mi"), "Bestand über den alten Fremdschlüssel");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeZustaendige"), Is.EqualTo(6));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Anwendung"), Is.EqualTo(2));

        var erster = await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch);

        Assert.That(erster.AnzahlEingespielt, Is.EqualTo(Verweismigration.AnzahlAbVerweismigration()).And.GreaterThanOrEqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, PaareNachher), Is.EqualTo(paareVorher));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeZustaendige"), Is.EqualTo(6));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Anwendungen), Is.EqualTo(anwendungenVorher));
        Assert.That(anwendungenVorher, Is.EqualTo("gw|gitweb|<null>;kd|kanbanD|ssh://host/kanbanD"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(DISTINCT Id) FROM dbo.Anwendung"), Is.EqualTo(2));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Historie), Is.EqualTo(historieVorher), "Ereigniszeilen Zeichen für Zeichen");
        Assert.That((string)historieVorher!, Does.Contain("\"zustaendige\":[\"mi\",\"kd\"]").And.Contain("{\"kuerzel\":\"jb\"}"));

        var zweiter = await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch);

        Assert.That(zweiter.AnzahlEingespielt, Is.Zero);
        Assert.That(await JournalzeilenDerVerweismigrationAsync(verbindung), Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, PaareNachher), Is.EqualTo(paareVorher));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Anwendungen), Is.EqualTo(anwendungenVorher));
    }

    [Test]
    public async Task Wenn_die_Migration_nach_dem_letzten_Schritt_scheitert_dann_verweigert_kanbanE_den_Start_mit_Code_3_und_die_Datenbank_steht_wie_vorher()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBestandAnAsync(verbindung);
        var vorher = await StandAsync(verbindung);
        Assert.That(vorher[0], Is.EqualTo("Anwendung.Kuerzel,Anwendung.Name,Anwendung.Repository,Anwendung.GeaendertAm,Anwendung.GeaendertVonBenutzerId," +
            "AufgabeZustaendige.AufgabeId,AufgabeZustaendige.Kuerzel"));

        var fehler = Assert.CatchAsync(() => Verweismigration.MitFehlerAmEnde("THROW 50999, N'Abbruchprobe', 1;")
            .EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch));

        Assert.That(fehler, Is.TypeOf<StartVerweigertException>());
        Assert.That(((StartVerweigertException)fehler!).Code, Is.EqualTo(Startcode.Migration));
        Assert.That((int)Startcode.Migration, Is.EqualTo(3));
        Assert.That(fehler.Message, Does.Contain("Abbruchprobe"));
        Assert.That(await StandAsync(verbindung), Is.EqualTo(vorher));
        Assert.That(await JournalzeilenDerVerweismigrationAsync(verbindung), Is.Zero);
    }

    [Test]
    public async Task Wenn_eine_Zustaendigkeit_keine_Person_hat_dann_bricht_die_Migration_mit_51017_ab_und_nichts_geht_verloren()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBestandAnAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, """
            ALTER TABLE dbo.AufgabeZustaendige NOCHECK CONSTRAINT FK_AufgabeZustaendige_Person;

            INSERT INTO dbo.AufgabeZustaendige (AufgabeId, Kuerzel)
                 SELECT Id, N'zz'
                   FROM dbo.Aufgabe
                  WHERE Nummer = 2;
            """);
        var vorher = await StandAsync(verbindung);

        var fehler = Assert.CatchAsync(() => new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch));

        Assert.That(fehler, Is.TypeOf<StartVerweigertException>());
        Assert.That(((StartVerweigertException)fehler!).Code, Is.EqualTo(Startcode.Migration));
        Assert.That(fehler.Message, Does.Contain("migration.zustaendige-ohne-person"));
        Assert.That(await StandAsync(verbindung), Is.EqualTo(vorher));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeZustaendige"), Is.EqualTo(7));
    }

    [Test]
    public async Task Wenn_alle_Migrationen_eingespielt_sind_dann_zeigen_Zustaendige_auf_Person_Id_und_die_Anwendung_hat_Id_und_eindeutiges_Kuerzel()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, Spalten), Is.EqualTo(
            "Anwendung.Kuerzel,Anwendung.Name,Anwendung.Repository,Anwendung.GeaendertAm,Anwendung.GeaendertVonBenutzerId,Anwendung.Id," +
            "AufgabeZustaendige.AufgabeId,AufgabeZustaendige.PersonId"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Schluessel), Is.EqualTo(
            "Anwendung:PK_Anwendung:Id,Anwendung:UQ_Anwendung_Kuerzel:Kuerzel,Anwendung:UX_Anwendung_Name:Name," +
            "AufgabeZustaendige:IX_AufgabeZustaendige_Person:PersonId,AufgabeZustaendige:IX_AufgabeZustaendige_Person:AufgabeId," +
            "AufgabeZustaendige:PK_AufgabeZustaendige:AufgabeId,AufgabeZustaendige:PK_AufgabeZustaendige:PersonId"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Fremdschluessel), Is.EqualTo(
            "FK_AufgabeZustaendige_Aufgabe->Aufgabe(Id),FK_AufgabeZustaendige_Person->Person(Id)"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(delete_referential_action, '|', update_referential_action, '|', is_not_trusted, '|', is_disabled)
              FROM sys.foreign_keys
             WHERE name = N'FK_AufgabeZustaendige_Person';
            """), Is.EqualTo("0|0|0|0"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(kc.type, '|', i.is_unique_constraint, '|', i.type_desc)
              FROM sys.key_constraints kc
              JOIN sys.indexes         i ON i.object_id = kc.parent_object_id
                                        AND i.index_id = kc.unique_index_id
             WHERE kc.name = N'UQ_Anwendung_Kuerzel';
            """), Is.EqualTo("UQ|1|NONCLUSTERED"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(i.type_desc, '|', i.is_primary_key)
              FROM sys.indexes i
             WHERE i.name = N'PK_Anwendung';
            """), Is.EqualTo("CLUSTERED|1"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung,
            "SELECT collation_name FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Anwendung') AND name = N'Kuerzel';"),
            Is.EqualTo("Latin1_General_100_BIN2"));
    }

    [Test]
    public async Task Wenn_das_Kuerzel_einer_Anwendung_geaendert_wird_dann_aendert_sich_genau_eine_Zeile_und_die_Id_bleibt()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBestandAnAsync(verbindung);
        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch);
        var idVorher = await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Anwendung WHERE Kuerzel = 'kd';");
        var gwVorher = await Datenbank.LiesWertAsync(verbindung, "SELECT CONCAT(Id, '|', Name COLLATE DATABASE_DEFAULT) FROM dbo.Anwendung WHERE Kuerzel = 'gw';");

        var geaendert = await AnzahlGeaenderterZeilenAsync(verbindung, "UPDATE dbo.Anwendung SET Kuerzel = 'kx' WHERE Kuerzel = 'kd';");

        Assert.That(geaendert, Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Anwendungen), Is.EqualTo("gw|gitweb|<null>;kx|kanbanD|ssh://host/kanbanD"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Anwendung WHERE Kuerzel = 'kx';"), Is.EqualTo(idVorher));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT CONCAT(Id, '|', Name COLLATE DATABASE_DEFAULT) FROM dbo.Anwendung WHERE Kuerzel = 'gw';"), Is.EqualTo(gwVorher));
    }

    [TestCase("AufgabeEreignis", "UPDATE dbo.AufgabeEreignis SET Art = 'x';")]
    [TestCase("AufgabeEreignis", "DELETE FROM dbo.AufgabeEreignis;")]
    [TestCase("AufgabeEreignis", "MERGE dbo.AufgabeEreignis AS z USING (SELECT 1 AS x) AS q ON 1 = 1 WHEN MATCHED THEN UPDATE SET NeuerWert = N'{}';")]
    [TestCase("Spaltenwechsel", "UPDATE dbo.Spaltenwechsel SET NachSpalteId = 0;")]
    [TestCase("Spaltenwechsel", "DELETE FROM dbo.Spaltenwechsel;")]
    [TestCase("Spaltenwechsel", "MERGE dbo.Spaltenwechsel AS z USING (SELECT 1 AS x) AS q ON 1 = 1 WHEN MATCHED THEN DELETE;")]
    [TestCase("BoardEreignis", "UPDATE dbo.BoardEreignis SET NeuerWert = N'{}';")]
    [TestCase("BoardEreignis", "DELETE FROM dbo.BoardEreignis;")]
    [TestCase("BoardEreignis", "MERGE dbo.BoardEreignis AS z USING (SELECT 1 AS x) AS q ON 1 = 1 WHEN MATCHED THEN UPDATE SET Art = 'x';")]
    [TestCase("BenutzerEreignis", "UPDATE dbo.BenutzerEreignis SET NeuerWert = N'{}';")]
    [TestCase("BenutzerEreignis", "DELETE FROM dbo.BenutzerEreignis;")]
    [TestCase("BenutzerEreignis", "MERGE dbo.BenutzerEreignis AS z USING (SELECT 1 AS x) AS q ON 1 = 1 WHEN MATCHED THEN DELETE;")]
    public async Task Wenn_nach_dem_Update_eine_alte_Ereigniszeile_geaendert_oder_geloescht_werden_soll_dann_endet_es_mit_50001(string tabelle, string aenderung)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await LegeBestandAnAsync(verbindung);
        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch);
        var historieVorher = await Datenbank.LiesWertAsync(verbindung, Historie);
        var ausloeser = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(t.parent_id), ':', t.is_instead_of_trigger, ':', t.is_disabled), ',')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(t.parent_id))
              FROM sys.triggers t
             WHERE t.name LIKE N'TR[_]%[_]Unveraenderlich';
            """);
        Assert.That(ausloeser, Is.EqualTo("AufgabeEreignis:1:0,AufgabeKommentar:1:0,BenutzerEreignis:1:0,BoardEreignis:1:0,PersonEreignis:1:0,Spaltenwechsel:1:0"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, $"SELECT COUNT(*) FROM dbo.{tabelle}"), Is.GreaterThan(0), "die Tabelle trägt Altbestand");

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, aenderung));

        Assert.That(fehler!.Number, Is.EqualTo(50001));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Historie), Is.EqualTo(historieVorher));
    }

    // Testwelt der Angriffsmatrix I0196: Ids fallen nicht mit Kürzeln zusammen (Person „7“ hat Id 4); Aufgabe 3 und 4 tragen
    // Kürzel, die nur der alte Fremdschlüssel in der Kollation der Datenbank zuließ (KD, „mi “).
    private static async Task LegeBestandAnAsync(string verbindung)
    {
        await Verweismigration.SpieleEinBisVorAsync(verbindung);
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.AufgabeZustaendige') AND name = N'Kuerzel'"), Is.EqualTo(1),
            "Stand vor der Verweismigration");
        await Datenbank.FuehreAusAsync(verbindung, """
            SET IDENTITY_INSERT dbo.Person ON;

            INSERT INTO dbo.Person (Id, Kuerzel, Name, Art, AngelegtAm)
                 VALUES (1, N'sa', N'Superadmin', 1, '2026-09-01T08:00:00+00:00'),
                        (2, N'mi', N'Mira Imhof', 1, '2026-09-01T08:00:00+00:00'),
                        (3, N'kd', N'kanbanD-Agent', 2, '2026-09-01T08:00:00+00:00'),
                        (4, N'7', N'Agent Sieben', 2, '2026-09-01T08:00:00+00:00'),
                        (5, N'jb', N'Jonas Bauer', 1, '2026-09-01T08:00:00+00:00');

            SET IDENTITY_INSERT dbo.Person OFF;

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 SELECT p.Id,
                        CASE
                            WHEN p.Kuerzel = N'sa'
                            THEN N'superadmin'
                            ELSE p.Kuerzel
                        END,
                        'test',
                        CASE
                            WHEN p.Kuerzel = N'sa'
                            THEN 1
                            ELSE 0
                        END,
                        0, p.AngelegtAm
                   FROM dbo.Person p
                  WHERE p.Art = 1;

            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'entwicklung', 4);

            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'entwicklung', N'Entwicklung', n.Id, '2026-10-01T10:00:00+00:00', b.Id, '2026-10-01T10:00:00+00:00', b.Id
                   FROM dbo.Nummernkreis n
                  CROSS JOIN dbo.Benutzer b
                  WHERE b.Anmeldename = N'mi';

            INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT b.Id, N'Zu erledigen', 1, b.AngelegtAm, b.AngelegtVonBenutzerId, b.AngelegtAm, b.AngelegtVonBenutzerId
                   FROM dbo.Board b;

            INSERT INTO dbo.Aufgabe (Id, NummernkreisId, Nummer, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT CONCAT('00000000-0000-4000-8000-00000000000', z.Nummer), n.Id, z.Nummer, CONCAT(N'Aufgabe ', z.Nummer),
                        '2026-10-02T10:00:00+00:00', b.Id, '2026-10-02T10:00:00+00:00', b.Id
                   FROM (VALUES (1), (2), (3), (4)) z (Nummer)
                  CROSS JOIN dbo.Nummernkreis n
                  CROSS JOIN dbo.Benutzer b
                  WHERE b.Anmeldename = N'mi';

            INSERT INTO dbo.AufgabeZustaendige (AufgabeId, Kuerzel)
                 SELECT a.Id, z.Kuerzel
                   FROM (VALUES (1, N'kd'), (1, N'mi'), (2, N'mi'), (3, N'KD'), (3, N'7'), (4, N'mi ')) z (Nummer, Kuerzel)
                   JOIN dbo.Aufgabe a ON a.Nummer = z.Nummer;

            INSERT INTO dbo.Anwendung (Kuerzel, Name, Repository, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT z.Kuerzel, z.Name, z.Repository, '2026-10-03T10:00:00+00:00', b.Id
                   FROM (VALUES ('kd', N'kanbanD', N'ssh://host/kanbanD'), ('gw', N'gitweb', NULL)) z (Kuerzel, Name, Repository)
                  CROSS JOIN dbo.Benutzer b
                  WHERE b.IstSuperadmin = 1;

            INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, AufgabeId, BoardId, NeuerWert)
                 SELECT '2026-10-02T10:00:00+00:00', '2026-10-02T10:00:00+00:00', 0, b.Id, b.PersonId, 'aufgabe.angelegt', a.Id, a.NummernkreisId,
                        CASE
                            WHEN a.Nummer = 1
                            THEN N'{"titel":"Aufgabe 1","zustaendige":["mi","kd"],"boardId":1,"spalteId":1}'
                            ELSE N'{"titel":"Aufgabe 3","zustaendige":["7"],"boardId":1,"spalteId":1}'
                        END
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Benutzer b
                  WHERE b.Anmeldename = N'mi'
                    AND a.Nummer IN (1, 3);

            INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, AufgabeId, BoardId, NachSpalteId)
                 SELECT '2026-10-02T10:00:00+00:00', '2026-10-02T10:00:00+00:00', 0, a.AngelegtVonBenutzerId, a.Id, s.BoardId, s.Id
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Spalte s
                  WHERE a.Nummer = 1;

            INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, AlterWert, NeuerWert)
                 SELECT b.Id, '2026-10-01T10:00:00+00:00', '2026-10-01T10:00:00+00:00', 0, b.AngelegtVonBenutzerId, z.Art, NULL, z.Wert
                   FROM (VALUES ('board.angelegt', N'{"slug":"entwicklung","titel":"Entwicklung"}'),
                                ('recht.gewaehrt', N'{"kuerzel":"jb","stufe":"lesen"}')) z (Art, Wert)
                  CROSS JOIN dbo.Board b;

            INSERT INTO dbo.BenutzerEreignis (BetroffenerBenutzerId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, NeuerWert)
                 SELECT jb.Id, '2026-09-01T08:00:00+00:00', '2026-09-01T08:00:00+00:00', 0, sa.Id, 'benutzer.angelegt', N'{"kuerzel":"jb"}'
                   FROM dbo.Benutzer jb
                  CROSS JOIN dbo.Benutzer sa
                  WHERE jb.Anmeldename = N'jb'
                    AND sa.IstSuperadmin = 1;
            """);
    }

    private static async Task<string[]> StandAsync(string verbindung)
    {
        return
        [
            (string)(await Datenbank.LiesWertAsync(verbindung, Spalten))!,
            (string)(await Datenbank.LiesWertAsync(verbindung, Schluessel))!,
            (string)(await Datenbank.LiesWertAsync(verbindung, Fremdschluessel))!,
            (string)(await Datenbank.LiesWertAsync(verbindung, PaareVorher))!,
            (string)(await Datenbank.LiesWertAsync(verbindung, Anwendungen))!,
            (string)(await Datenbank.LiesWertAsync(verbindung, Historie))!,
            (string)(await Datenbank.LiesWertAsync(verbindung,
                "SELECT STRING_AGG(CONCAT(Id, ':', Name), ',') WITHIN GROUP (ORDER BY Id) FROM dbo.Schemamigration;"))!
        ];
    }

    private static Task<int> JournalzeilenDerVerweismigrationAsync(string verbindung) =>
        Datenbank.ZaehleAsync(verbindung, $"SELECT COUNT(*) FROM dbo.Schemamigration WHERE Name LIKE N'%{Verweismigration.Namensende}';");

    private static async Task<int> AnzahlGeaenderterZeilenAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return await befehl.ExecuteNonQueryAsync();
    }
}

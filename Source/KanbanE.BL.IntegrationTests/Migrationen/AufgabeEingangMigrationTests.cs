using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B1457 (R00143, ADR-0097 Entscheidung 3; Angriffsmatrix I0035 J1, J2, J3): drei Aufgaben liegen VOR der Migration (AngelegtAm 3., 1., 2. Dezember); danach tragen sie Eingang in der
// Reihenfolge (AngelegtAm, Id), keine fehlt, keine andere Tabelle ist berührt, ein zweiter Lauf ändert nichts, und jede neue Zeile bekommt einen höheren Wert aus der Folge.
// Die Migration wird über ihren Namen gefunden, nie über ihre Nummer: wer später auf main kommt, nummeriert beim Rebase um.
[TestFixture]
public sealed class AufgabeEingangMigrationTests
{
    private const string Namensende = "_aufgabe_eingang.sql";

    private const string DreiAufgaben = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             SELECT p.Id, N'mi', 'test', 0, 0, SYSDATETIMEOFFSET()
               FROM dbo.Person p;

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT v.Id, v.Titel, v.Angelegt, b.Id, v.Angelegt, b.Id
               FROM dbo.Benutzer b
              CROSS JOIN (VALUES ('00000000-0000-0000-0000-000000000003', N'Dritte', CAST('2026-12-03T09:00:00+00:00' AS DATETIMEOFFSET)),
                                 ('00000000-0000-0000-0000-000000000001', N'Erste', CAST('2026-12-01T09:00:00+00:00' AS DATETIMEOFFSET)),
                                 ('00000000-0000-0000-0000-000000000002', N'Zweite', CAST('2026-12-02T09:00:00+00:00' AS DATETIMEOFFSET))) v (Id, Titel, Angelegt);
        """;

    private const string EingangJeAufgabe = """
        SELECT STRING_AGG(CONCAT(Titel, '=', Eingang), ';') WITHIN GROUP (ORDER BY Titel)
          FROM dbo.Aufgabe;
        """;

    private const string Fremdstand = """
        SELECT CONCAT((SELECT COUNT(*) FROM dbo.Aufgabe), '|',
                      (SELECT CHECKSUM_AGG(CHECKSUM(Id, Titel, AngelegtAm, GeaendertAm)) FROM dbo.Aufgabe), '|',
                      (SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.Benutzer), '|',
                      (SELECT CHECKSUM_AGG(CHECKSUM(*)) FROM dbo.Person), '|',
                      (SELECT COUNT(*) FROM dbo.Platz));
        """;

    private const string NeueAufgabe = """
        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), @Titel, @Angelegt, b.Id, @Angelegt, b.Id
               FROM dbo.Benutzer b;
        """;

    [Test]
    public async Task J1_Wenn_drei_Aufgaben_vor_der_Migration_liegen_dann_tragen_sie_Eingang_nach_AngelegtAm_und_nichts_anderes_aendert_sich()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var vorher = await Datenbank.LiesWertAsync(verbindung, Fremdstand);

        await SpieleAlleEinAsync(verbindung);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, EingangJeAufgabe), Is.EqualTo("Dritte=3;Erste=1;Zweite=2"), "Reihenfolge der Anlage, nicht der Einfügung");
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Fremdstand), Is.EqualTo(vorher), "keine Aufgabe fehlt, kein Feld anderer Tabellen verändert");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Eingang IS NULL;"), Is.Zero);
    }

    [Test]
    public async Task J1_Wenn_zwei_Aufgaben_dieselbe_Anlagezeit_haben_dann_entscheidet_die_Id_und_die_Spalte_ist_Pflicht_und_eindeutig()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT v.Id, v.Titel, '2026-12-01T09:00:00+00:00', b.Id, '2026-12-01T09:00:00+00:00', b.Id
                   FROM dbo.Benutzer b
                  CROSS JOIN (VALUES ('00000000-0000-0000-0000-00000000000b', N'Gleich B'), ('00000000-0000-0000-0000-00000000000a', N'Gleich A')) v (Id, Titel);
            """);

        await SpieleAlleEinAsync(verbindung);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT STRING_AGG(Titel, ';') WITHIN GROUP (ORDER BY Eingang) FROM dbo.Aufgabe;"),
            Is.EqualTo("Erste;Gleich A;Gleich B;Zweite;Dritte"), "(AngelegtAm, Id): bei gleicher Zeit die kleinere Id zuerst");
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT TYPE_NAME(user_type_id) + '|' + CAST(is_nullable AS VARCHAR(1)) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Aufgabe') AND name = N'Eingang';"),
            Is.EqualTo("bigint|0"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(i.name, ':', i.is_unique, ':', STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal))
              FROM sys.indexes       i
              JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
              JOIN sys.columns       c  ON c.object_id = ic.object_id AND c.column_id = ic.column_id
             WHERE i.object_id = OBJECT_ID(N'dbo.Aufgabe')
               AND i.name = N'UX_Aufgabe_Eingang'
             GROUP BY i.name, i.is_unique;
            """), Is.EqualTo("UX_Aufgabe_Eingang:1:Eingang"));
        var doppelt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.Aufgabe SET Eingang = 1 WHERE Titel = N'Zweite';"));
        Assert.That(doppelt!.Number, Is.EqualTo(2601), "UX_Aufgabe_Eingang als zweite Linie");
    }

    [Test]
    public async Task J1_Wenn_die_Migration_gelaufen_ist_dann_traegt_Platz_den_Index_auf_AufgabeId_mit_Board_und_Spalte()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        await SpieleAlleEinAsync(verbindung);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(IIF(ic.is_included_column = 1, '+', ''), c.name), ',') WITHIN GROUP (ORDER BY ic.is_included_column, ic.key_ordinal, c.name)
              FROM sys.indexes       i
              JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
              JOIN sys.columns       c  ON c.object_id = ic.object_id AND c.column_id = ic.column_id
             WHERE i.object_id = OBJECT_ID(N'dbo.Platz')
               AND i.name = N'IX_Platz_Aufgabe';
            """), Is.EqualTo("AufgabeId,+BoardId,+SpalteId"));
    }

    [Test]
    public async Task J2_Wenn_die_Migration_ein_zweites_Mal_laeuft_dann_aendert_sie_keinen_Wert_und_die_Folge_vergibt_weiter_nur_hoehere()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleAlleEinAsync(verbindung);
        await LegeAnAsync(verbindung, "Vierte", new(2026, 12, 4, 9, 0, 0, TimeSpan.Zero));
        var vorher = await Datenbank.LiesWertAsync(verbindung, EingangJeAufgabe);
        var journalVorher = await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Schemamigration;");

        await SpieleAlleEinAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, DieMigration().Sql);
        await Datenbank.FuehreAusAsync(verbindung, DieMigration().Sql);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, EingangJeAufgabe), Is.EqualTo(vorher), "zweiter Start und zwei erneute Läufe der Datei: keine Wirkung");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Schemamigration;"), Is.EqualTo(journalVorher), "der Journal wächst nicht");
        await LegeAnAsync(verbindung, "Fuenfte", new(2026, 12, 5, 9, 0, 0, TimeSpan.Zero));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Eingang FROM dbo.Aufgabe WHERE Titel = N'Fuenfte';"), Is.GreaterThan(4L), "die Folge hat nach dem erneuten Lauf nichts zurückgesetzt");
    }

    [Test]
    public async Task J3_Wenn_eine_Aufgabe_nach_der_Migration_mit_weit_zurueckliegendem_AngelegtAm_entsteht_dann_steht_sie_oben_und_ihr_Eingang_aendert_sich_nie()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleAlleEinAsync(verbindung);

        await LegeAnAsync(verbindung, "Nachgetragen", new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero));
        await LegeAnAsync(verbindung, "Nachgetragen zwei", new(2019, 1, 1, 0, 0, 0, TimeSpan.Zero));

        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT STRING_AGG(Titel, ';') WITHIN GROUP (ORDER BY Eingang DESC) FROM dbo.Aufgabe;"),
            Is.EqualTo("Nachgetragen zwei;Nachgetragen;Dritte;Zweite;Erste"), "die Folge zählt Einfügungen, nicht Anlagezeiten");
        var vorher = await Datenbank.LiesWertAsync(verbindung, EingangJeAufgabe);
        await Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.Aufgabe SET Titel = Titel + N' geändert', GeaendertAm = SYSDATETIMEOFFSET();");
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT STRING_AGG(CONCAT(LEFT(Titel, LEN(Titel) - 9), '=', Eingang), ';') WITHIN GROUP (ORDER BY Titel) FROM dbo.Aufgabe;"),
            Is.EqualTo(vorher), "ein Schreiben anderer Spalten lässt Eingang stehen");
    }

    [Test]
    public async Task J1_Wenn_die_Migration_scheitert_dann_steht_der_Ausgangsstand_ohne_Spalte_Folge_und_Index()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var vorher = await Datenbank.LiesWertAsync(verbindung, Fremdstand);

        var fehler = Assert.CatchAsync(async () => await MitFehlerAmEnde("THROW 50099, N'Abbruchmarke', 1;").EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch));

        Assert.That(fehler!.Message, Does.Contain("Abbruchmarke"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Aufgabe') AND name = N'Eingang';"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM sys.sequences WHERE name = N'AufgabeEingang';"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM sys.indexes WHERE name IN (N'UX_Aufgabe_Eingang', N'IX_Platz_Aufgabe');"), Is.Zero);
        Assert.That(await Datenbank.LiesWertAsync(verbindung, Fremdstand), Is.EqualTo(vorher));
    }

    [Test]
    public void J1_Die_Migration_steuert_keine_Transaktion_und_nennt_die_neue_Spalte_nur_in_EXEC()
    {
        var migration = DieMigration();

        Assert.That(Transaktionssteuerung.Finde(migration.Sql), Is.Null, "die Transaktion gehört dem Läufer");
        Assert.That(migration.Sql, Does.Contain("EXEC (N'"), "Anweisungen mit der neuen Spalte laufen über EXEC (Msg 207)");
    }

    private static Migration DieMigration()
    {
        Migration? gefunden = null;
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (IstDieMigration(migration))
            {
                gefunden = migration;
            }
        }

        Assert.That(gefunden, Is.Not.Null, "die Migration *" + Namensende + " fehlt");
        return gefunden!;
    }

    private static bool IstDieMigration(Migration migration) => migration.Name.EndsWith(Namensende, StringComparison.Ordinal);

    private static async Task<Testdatenbank> VorbestandAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (IstDieMigration(migration))
            {
                break;
            }

            vorher.Add(migration);
        }

        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch);
        await Datenbank.FuehreAusAsync(verbindung, DreiAufgaben);
        return datenbank;
    }

    private static Task SpieleAlleEinAsync(string verbindung) => new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch);

    private static MigrationenEinspielen MitFehlerAmEnde(string fehler)
    {
        var migrationen = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var gestoert = migration;
            if (IstDieMigration(migration))
            {
                gestoert = migration with { Sql = migration.Sql + "\n" + fehler };
            }

            migrationen.Add(gestoert);
        }

        return new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(migrationen));
    }

    private static async Task LegeAnAsync(string verbindung, string titel, DateTimeOffset angelegt)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = NeueAufgabe;
        befehl.Parameters.Add(new SqlParameter("@Titel", System.Data.SqlDbType.NVarChar, 400) { Value = titel });
        befehl.Parameters.Add(new SqlParameter("@Angelegt", System.Data.SqlDbType.DateTimeOffset) { Value = angelegt });
        await befehl.ExecuteNonQueryAsync();
    }
}

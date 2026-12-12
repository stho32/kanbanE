using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B1225 (R00120; ADR-0080 Festlegung 2; Angriffsmatrix I0241 G1–G6): zwei Kommentare liegen VOR der Migration; danach tragen sie
// GeschriebenAm = Zeitpunkt und Nachgetragen 0, die Unveränderlichkeit steht wieder, ein Abbruch lässt den Ausgangsstand.
// Die Migration wird über ihren Namen gefunden, nie über ihre Nummer: wer später auf main kommt, nummeriert beim Rebase um.
[TestFixture]
public sealed class KommentarNachtragenMigrationTests
{
    private const string Namensende = "_kommentar_nachtragen.sql";
    private const string Trigger = "TR_AufgabeKommentar_Unveraenderlich";

    private const string MiMitAufgabe = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), N'Login reparieren', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b;
        """;

    private const string AlteKommentare = """
        INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, BenutzerId, PersonId)
             SELECT a.Id, N'Erster', '2026-12-02T09:00:00+00:00', b.Id, b.PersonId
               FROM dbo.Aufgabe  a
              CROSS JOIN dbo.Benutzer b;

        INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, BenutzerId, PersonId)
             SELECT a.Id, N'Zweiter', '2026-12-02T09:05:00+00:00', b.Id, b.PersonId
               FROM dbo.Aufgabe  a
              CROSS JOIN dbo.Benutzer b;
        """;

    private const string Zeilen = """
        SELECT STRING_AGG(CONCAT(Id, '|', Text, '|', FORMAT(Zeitpunkt, 'O'), '|', FORMAT(GeschriebenAm, 'O'), '|', Nachgetragen), ';')
               WITHIN GROUP (ORDER BY Id)
          FROM dbo.AufgabeKommentar;
        """;

    private const string NeuerKommentar = """
        INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId)
             SELECT a.Id, N'Neu', @Zeitpunkt, @GeschriebenAm, 1, b.Id, b.PersonId
               FROM dbo.Aufgabe  a
              CROSS JOIN dbo.Benutzer b;
        """;

    [Test]
    public async Task G1_Wenn_zwei_Kommentare_vor_der_Migration_liegen_dann_tragen_sie_danach_GeschriebenAm_gleich_Zeitpunkt_und_nicht_nachgetragen()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        await SpieleAlleEinAsync(verbindung);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, Zeilen), Is.EqualTo(
            "1|Erster|2026-12-02T09:00:00.0000000+00:00|2026-12-02T09:00:00.0000000+00:00|0;"
            + "2|Zweiter|2026-12-02T09:05:00.0000000+00:00|2026-12-02T09:05:00.0000000+00:00|0"),
            "Id und Text unverändert, Schreibzeit = bisheriger Zeitpunkt, nicht nachgetragen");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeKommentar WHERE GeschriebenAm IS NULL;"), Is.Zero);
    }

    [Test]
    public async Task G2_Wenn_die_Migration_gelaufen_ist_dann_ist_der_Trigger_an_UPDATE_und_MERGE_scheitern_und_INSERT_gelingt()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleAlleEinAsync(verbindung);
        var vorher = await Datenbank.LiesWertAsync(verbindung, Zeilen);
        string[] aenderungen =
        [
            "UPDATE dbo.AufgabeKommentar SET Text = Text;",
            "UPDATE dbo.AufgabeKommentar SET GeschriebenAm = SYSDATETIMEOFFSET();",
            "UPDATE dbo.AufgabeKommentar SET Nachgetragen = 1;",
            """
            MERGE dbo.AufgabeKommentar AS ziel
            USING (SELECT Id FROM dbo.AufgabeKommentar) AS quelle ON ziel.Id = quelle.Id
             WHEN MATCHED THEN UPDATE SET Text = N'gemergt';
            """
        ];

        foreach (var aenderung in aenderungen)
        {
            var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, aenderung), aenderung);
            Assert.That(fehler!.Number, Is.EqualTo(50001), aenderung);
        }

        Assert.That(await Datenbank.LiesWertAsync(verbindung, Zeilen), Is.EqualTo(vorher), "keine Zeile geändert");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, $"SELECT COUNT(*) FROM sys.triggers WHERE name = N'{Trigger}' AND is_disabled = 0;"), Is.EqualTo(1));
        await FuegeEinAsync(verbindung, new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero), new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeKommentar;"), Is.EqualTo(3), "Positivkontrolle: INSERT gelingt");
    }

    [Test]
    public async Task G3_Wenn_Zeitpunkt_nach_GeschriebenAm_liegt_dann_weist_der_Check_ab_und_Gleichheit_geht()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleAlleEinAsync(verbindung);
        var schreibzeit = new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

        var zuSpaet = Assert.ThrowsAsync<SqlException>(() => FuegeEinAsync(verbindung, schreibzeit.AddTicks(1), schreibzeit));
        await FuegeEinAsync(verbindung, schreibzeit, schreibzeit);
        var ohneSchreibzeit = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, BenutzerId, PersonId)
                 SELECT a.Id, N'x', SYSDATETIMEOFFSET(), b.Id, b.PersonId
                   FROM dbo.Aufgabe a CROSS JOIN dbo.Benutzer b;
            """));

        Assert.That(zuSpaet!.Number, Is.EqualTo(547));
        Assert.That(zuSpaet.Message, Does.Contain("CK_AufgabeKommentar_Zeitpunkt"));
        Assert.That(ohneSchreibzeit!.Number, Is.EqualTo(515), "GeschriebenAm ist NOT NULL ohne Vorgabe");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeKommentar;"), Is.EqualTo(3));
    }

    [Test]
    public async Task G4_Wenn_ein_Altschreiber_Nachgetragen_nicht_nennt_dann_gilt_0()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleAlleEinAsync(verbindung);

        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, BenutzerId, PersonId)
                 SELECT a.Id, N'Altschreiber', '2026-12-03T10:00:00+00:00', '2026-12-03T10:00:00+00:00', b.Id, b.PersonId
                   FROM dbo.Aufgabe a CROSS JOIN dbo.Benutzer b;
            """);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Nachgetragen FROM dbo.AufgabeKommentar WHERE Text = N'Altschreiber';"), Is.EqualTo(false));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT is_nullable FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.AufgabeKommentar') AND name = N'Nachgetragen';"),
            Is.EqualTo(false));
    }

    [Test]
    public async Task G5_Wenn_die_Migration_nach_dem_Ausschalten_des_Triggers_scheitert_dann_steht_der_Ausgangsstand_mit_eingeschaltetem_Trigger()
    {
        await using var datenbank = await VorbestandAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var vorher = await Datenbank.LiesWertAsync(verbindung, "SELECT STRING_AGG(CONCAT(Id, '|', Text, '|', FORMAT(Zeitpunkt, 'O')), ';') WITHIN GROUP (ORDER BY Id) FROM dbo.AufgabeKommentar;");
        var abbruch = MitFehlerAmEnde("THROW 50099, N'Abbruchmarke', 1;");

        var fehler = Assert.CatchAsync(async () => await abbruch.EinspielenAsync(verbindung, DateTimeOffset.UnixEpoch));

        Assert.That(fehler!.Message, Does.Contain("Abbruchmarke"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.AufgabeKommentar') AND name IN (N'GeschriebenAm', N'Nachgetragen');"), Is.Zero,
            "Ausgangsstand: die Spalten fehlen");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, $"SELECT COUNT(*) FROM sys.triggers WHERE name = N'{Trigger}' AND is_disabled = 0;"), Is.EqualTo(1),
            "kein Zwischenstand mit ausgeschaltetem Trigger");
        var update = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "UPDATE dbo.AufgabeKommentar SET Text = Text;"));
        Assert.That(update!.Number, Is.EqualTo(50001));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT STRING_AGG(CONCAT(Id, '|', Text, '|', FORMAT(Zeitpunkt, 'O')), ';') WITHIN GROUP (ORDER BY Id) FROM dbo.AufgabeKommentar;"),
            Is.EqualTo(vorher));
    }

    [Test]
    public void G6_Die_Migration_steuert_keine_Transaktion_und_nennt_die_neue_Spalte_nur_in_EXEC()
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
        await Datenbank.FuehreAusAsync(verbindung, MiMitAufgabe);
        await Datenbank.FuehreAusAsync(verbindung, AlteKommentare);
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

    private static async Task FuegeEinAsync(string verbindung, DateTimeOffset zeitpunkt, DateTimeOffset geschriebenAm)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = NeuerKommentar;
        befehl.Parameters.Add(new SqlParameter("@Zeitpunkt", System.Data.SqlDbType.DateTimeOffset) { Value = zeitpunkt });
        befehl.Parameters.Add(new SqlParameter("@GeschriebenAm", System.Data.SqlDbType.DateTimeOffset) { Value = geschriebenAm });
        await befehl.ExecuteNonQueryAsync();
    }
}

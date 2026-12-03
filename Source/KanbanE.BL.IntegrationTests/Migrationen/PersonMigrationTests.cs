using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Einspielwerk;

[TestFixture]
public class PersonMigrationTests
{
    private const string LegeSuperadminImStandVorDenPersonenAn = """
        INSERT INTO dbo.Benutzer (Anmeldename, Kuerzel, Name, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (N'superadmin', N'sa', N'Superadmin', 'pbkdf2-sha512$210000$a$b', 1, 0, SYSDATETIMEOFFSET())
        """;

    [Test]
    public async Task Wenn_der_stand_vor_den_personen_mit_superadmin_migriert_wird_dann_ist_er_die_person_sa_der_art_mensch_und_kuerzel_und_name_fehlen_in_benutzer()
    {
        await using var datenbank = await DatenbankVorDenPersonenMitSuperadminAsync();
        var spaltenVorher = await SpaltenDerBenutzerAsync(datenbank);

        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);

        Assert.That(spaltenVorher, Does.Contain("Kuerzel").And.Contain("Name"));
        var person = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT CONCAT(p.Kuerzel, '|', p.Name, '|', p.Art, '|', ISNULL(CAST(p.AngelegtVonBenutzerId AS VARCHAR(10)), 'keiner'), '|', b.Anmeldename)
              FROM dbo.Benutzer b
              JOIN dbo.Person p ON p.Id = b.PersonId
            """);
        Assert.That(person, Is.EqualTo("sa|Superadmin|1|keiner|superadmin"));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person"), Is.EqualTo(1));
        var spaltenNachher = await SpaltenDerBenutzerAsync(datenbank);
        Assert.That(spaltenNachher, Does.Contain("PersonId").And.Contain("AngelegtVonBenutzerId"));
        Assert.That(spaltenNachher, Does.Not.Contain("Kuerzel").And.Not.Contain("Name"));
    }

    [Test]
    public async Task Wenn_boards_und_rechte_vor_den_personen_bestehen_dann_bleiben_sie_nach_der_migration_an_derselben_benutzer_id_haengen()
    {
        await using var datenbank = await DatenbankVorDenPersonenMitSuperadminAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'entwicklung', 0);
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'entwicklung', N'Entwicklung', n.Id, SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
                   FROM dbo.Nummernkreis n
              CROSS JOIN dbo.Benutzer b;
            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe)
                 SELECT bo.Id, b.Id, 3
                   FROM dbo.Board bo
              CROSS JOIN dbo.Benutzer b;
            """);
        var benutzerIdVorher = await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer");

        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);

        var benutzerIdNachher = await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer");
        Assert.That(benutzerIdNachher, Is.EqualTo(benutzerIdVorher));
        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(bo.Slug, '|', p.Kuerzel, '|', r.Stufe, '|', bo.AngelegtVonBenutzerId - b.Id)
              FROM dbo.Board bo
              JOIN dbo.BoardRecht r ON r.BoardId = bo.Id
              JOIN dbo.Benutzer b ON b.Id = r.BenutzerId
              JOIN dbo.Person p ON p.Id = b.PersonId
            """);
        Assert.That(verweise, Is.EqualTo("entwicklung|sa|3|0"));
    }

    [Test]
    public async Task Wenn_die_migrationen_eingespielt_sind_dann_bestehen_die_schluessel_unter_ihren_namen()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();

        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);

        var schluessel = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY name)
              FROM sys.objects
             WHERE name IN (N'UQ_Person_Kuerzel', N'UQ_Benutzer_Person', N'UQ_Benutzer_Anmeldename', N'CK_Person_Kuerzel', N'CK_Person_Art', N'TR_Person_KuerzelFest', N'TR_Person_Kuerzelregister')
            """);
        Assert.That(schluessel, Is.EqualTo("CK_Person_Art,CK_Person_Kuerzel,TR_Person_Kuerzelregister,UQ_Benutzer_Anmeldename,UQ_Benutzer_Person,UQ_Person_Kuerzel"));
    }

    // Seit R00052 ist das Kürzel änderbar (B0614); Großbuchstaben weist weiter CK_Person_Kuerzel ab (547), der Name bleibt änderbar.
    [TestCase("jb2", 0, "")]
    [TestCase("JB", 547, "CK_Person_Kuerzel")]
    public async Task Wenn_das_kuerzel_einer_person_geaendert_wird_dann_gelingt_es_nur_in_gueltiger_form_und_der_name_laesst_sich_aendern(string neuesKuerzel, int fehlernummer, string meldungsteil)
    {
        await using var datenbank = await LeereDatenbankMitPersonJbAsync();
        var erwartetesKuerzel = "jb";

        if (fehlernummer == 0)
        {
            await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"UPDATE dbo.Person SET Kuerzel = N'{neuesKuerzel}' WHERE Kuerzel = N'jb'");
            erwartetesKuerzel = neuesKuerzel;
        }
        else
        {
            var ausnahme = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"UPDATE dbo.Person SET Kuerzel = N'{neuesKuerzel}' WHERE Kuerzel = N'jb'"));
            Assert.That(ausnahme!.Number, Is.EqualTo(fehlernummer));
            Assert.That(ausnahme.Message, Does.Contain(meldungsteil));
        }

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "UPDATE dbo.Person SET Name = N'Jonas Berger'");

        var person = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT CONCAT(Kuerzel COLLATE Latin1_General_BIN2, '|', Name) FROM dbo.Person");
        Assert.That(person, Is.EqualTo($"{erwartetesKuerzel}|Jonas Berger"));
    }

    [TestCase("JB")]
    [TestCase("j b")]
    [TestCase("ä1")]
    [TestCase("jb!")]
    [TestCase("")]
    public async Task Wenn_ein_kuerzel_ausserhalb_von_kleinbuchstaben_und_ziffern_eingefuegt_wird_dann_scheitert_es_mit_547(string kuerzel)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);

        var ausnahme = Assert.ThrowsAsync<SqlException>(() => FuegePersonEinAsync(datenbank, kuerzel));
        await FuegePersonEinAsync(datenbank, "jb1");

        Assert.That(ausnahme!.Number, Is.EqualTo(547));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person"), Is.EqualTo(1));
    }

    private static async Task<Testdatenbank> DatenbankVorDenPersonenMitSuperadminAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var migrationen = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieMigrationDerPersonen = migration.Name.EndsWith("_person.sql", StringComparison.Ordinal);
            if (istDieMigrationDerPersonen)
            {
                break;
            }

            migrationen.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(migrationen)).EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, LegeSuperadminImStandVorDenPersonenAn);
        return datenbank;
    }

    private static async Task<Testdatenbank> LeereDatenbankMitPersonJbAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.Now);
        await FuegePersonEinAsync(datenbank, "jb");
        return datenbank;
    }

    private static async Task FuegePersonEinAsync(Testdatenbank datenbank, string kuerzel)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (@Kuerzel, N'Jonas Bauer', 1, SYSDATETIMEOFFSET())
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        await befehl.ExecuteNonQueryAsync();
    }

    private static async Task<string[]> SpaltenDerBenutzerAsync(Testdatenbank datenbank)
    {
        var spalten = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            "SELECT STRING_AGG(COLUMN_NAME, ',') FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'Benutzer'");
        return ((string)spalten!).Split(',');
    }
}

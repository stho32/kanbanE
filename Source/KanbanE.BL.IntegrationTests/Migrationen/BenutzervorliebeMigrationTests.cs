using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0965 (R00099; Angriffsmatrix I0163 E12, B10): Primärschlüssel und Verweis auf den Benutzer, Thema binär geprüft, keine Spalte „Signale oben“.
[TestFixture]
public sealed class BenutzervorliebeMigrationTests
{
    [Test]
    public async Task Wenn_0046_zweimal_laeuft_dann_bleiben_Bestand_und_alter_Schreibweg_erhalten()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Datenbank.FuehreAusAsync(verbindung, """
            ALTER TABLE dbo.Benutzervorliebe DROP CONSTRAINT DF_Benutzervorliebe_Tastenkuerzel;
            ALTER TABLE dbo.Benutzervorliebe DROP COLUMN Tastenkuerzel;
            INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, GeaendertAm)
                 SELECT Id, CASE
                                WHEN Anmeldename = N'mi'
                                THEN N'dunkel'
                                ELSE N'hell'
                            END, SYSDATETIMEOFFSET()
                   FROM dbo.Benutzer;
            """);
        var assembly = typeof(MigrationenEinspielen).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith("0046_benutzervorliebe_tastenkuerzel.sql"));
        using var leser = new StreamReader(assembly.GetManifestResourceStream(name)!);
        var migration = await leser.ReadToEndAsync();
        await Datenbank.FuehreAusAsync(verbindung, migration);
        await Datenbank.FuehreAusAsync(verbindung, migration);

        Assert.That(await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM dbo.Benutzervorliebe v
              JOIN dbo.Benutzer b ON b.Id = v.BenutzerId
             WHERE v.Tastenkuerzel = 1
               AND ((b.Anmeldename = N'mi' AND v.Thema = N'dunkel') OR (b.Anmeldename = N'jb' AND v.Thema = N'hell'));
            """), Is.EqualTo(2));
        await Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.Benutzervorliebe;");
        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Benutzervorliebe (BenutzerId, Tastenkuerzel, GeaendertAm)
                 SELECT Id, NULL, SYSDATETIMEOFFSET() FROM dbo.Benutzer;
            """));
        Assert.That(fehler!.Number, Is.EqualTo(515));
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, GeaendertAm)
                 SELECT Id, N'hell', SYSDATETIMEOFFSET() FROM dbo.Benutzer;
            UPDATE dbo.Benutzervorliebe
               SET Thema = N'dunkel', GeaendertAm = SYSDATETIMEOFFSET();
            """);
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM dbo.Benutzervorliebe WHERE Thema = N'dunkel' AND Tastenkuerzel = 1;"), Is.EqualTo(2));
    }

    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    private const string MiUndJb = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET()), (N'jb', N'Jb', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             SELECT p.Id, p.Kuerzel, 'test', 0, 0, SYSDATETIMEOFFSET()
               FROM dbo.Person p;
        """;

    [Test]
    public async Task Nach_der_Migration_besteht_die_Tabelle_mit_den_vier_Spalten_Vorgabe_system_und_ohne_Signale_oben()
    {
        await using var datenbank = await EingespielteWeltAsync();

        var spalten = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT STRING_AGG(CONCAT(c.name, ':', TYPE_NAME(c.system_type_id), ':', c.is_nullable) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY c.column_id)
              FROM sys.columns c
             WHERE c.object_id = OBJECT_ID(N'dbo.Benutzervorliebe');
            """);
        var standard = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT dc.definition
              FROM sys.default_constraints dc
             WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Benutzervorliebe')
               AND COL_NAME(dc.parent_object_id, dc.parent_column_id) = N'Thema';
            """);

        Assert.That(spalten, Is.EqualTo("BenutzerId:int:0;Thema:nvarchar:0;GeaendertAm:datetimeoffset:0;Tastenkuerzel:bit:0"));
        Assert.That(standard, Is.EqualTo("(N'system')"));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge,
            "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = N'Benutzervorliebe' AND COLUMN_NAME LIKE N'%Signal%';"), Is.Zero);
    }

    [Test]
    public async Task Der_Verweis_zeigt_auf_den_Primaerschluessel_des_Benutzers_ohne_Kaskade()
    {
        await using var datenbank = await EingespielteWeltAsync();

        var verweise = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, """
            SELECT STRING_AGG(CONCAT(f.name, '>', OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id),
                              '|', f.delete_referential_action_desc) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY f.name)
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
             WHERE f.parent_object_id = OBJECT_ID(N'dbo.Benutzervorliebe');
            """);

        Assert.That(verweise, Is.EqualTo("FK_Benutzervorliebe_Benutzer>Benutzer.Id|NO_ACTION"));
    }

    [TestCase("x"), TestCase("Hell"), TestCase("HELL"), TestCase("Dunkel"), TestCase("auto"), TestCase("")]
    public async Task Ein_Thema_ausserhalb_der_drei_Woerter_weist_die_Pruefbedingung_ab_auch_in_anderer_Schreibweise(string thema)
    {
        await using var datenbank = await EingespielteWeltAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"""
            INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, GeaendertAm)
                 SELECT b.Id, N'{thema}', SYSDATETIMEOFFSET()
                   FROM dbo.Benutzer b
                  WHERE b.Anmeldename = N'mi';
            """));

        Assert.That(fehler!.Number, Is.EqualTo(547));
        Assert.That(fehler.Message, Does.Contain("CK_Benutzervorliebe_Thema"));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzervorliebe;"), Is.Zero);
    }

    [Test]
    public async Task Ein_zweiter_Satz_fuer_denselben_Benutzer_und_ein_unbekannter_Benutzer_werden_abgewiesen()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, GeaendertAm)
                 SELECT b.Id, N'hell', SYSDATETIMEOFFSET() FROM dbo.Benutzer b WHERE b.Anmeldename = N'mi';
            """);

        var doppelt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, GeaendertAm)
                 SELECT b.Id, N'dunkel', SYSDATETIMEOFFSET() FROM dbo.Benutzer b WHERE b.Anmeldename = N'mi';
            """));
        var unbekannt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung,
            "INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, GeaendertAm) VALUES (999999, N'hell', SYSDATETIMEOFFSET());"));

        Assert.That(doppelt!.Number, Is.EqualTo(2627));
        Assert.That(unbekannt!.Number, Is.EqualTo(547));
        Assert.That(unbekannt.Message, Does.Contain("FK_Benutzervorliebe_Benutzer"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Benutzervorliebe;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Ein_Benutzer_mit_Vorliebe_laesst_sich_nicht_hart_loeschen_die_Vorliebe_muss_zuerst_weg()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Benutzervorliebe (BenutzerId, Thema, GeaendertAm)
                 SELECT b.Id, N'hell', SYSDATETIMEOFFSET() FROM dbo.Benutzer b WHERE b.Anmeldename = N'mi';
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.Benutzer WHERE Anmeldename = N'mi';"));
        await Datenbank.FuehreAusAsync(verbindung, """
            DELETE FROM dbo.Benutzervorliebe WHERE BenutzerId = (SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi');
            DELETE FROM dbo.Benutzer WHERE Anmeldename = N'mi';
            """);

        Assert.That(fehler!.Number, Is.EqualTo(547));
        Assert.That(fehler.Message, Does.Contain("FK_Benutzervorliebe_Benutzer"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Benutzer WHERE Anmeldename = N'mi';"), Is.Zero);
    }

    [Test]
    public async Task Ohne_Thema_in_der_Anweisung_gilt_die_Vorgabe_system()
    {
        await using var datenbank = await EingespielteWeltAsync();
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            INSERT INTO dbo.Benutzervorliebe (BenutzerId, GeaendertAm)
                 SELECT b.Id, SYSDATETIMEOFFSET() FROM dbo.Benutzer b WHERE b.Anmeldename = N'jb';
            """);

        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Thema FROM dbo.Benutzervorliebe;"), Is.EqualTo("system"));
    }

    private static async Task<Testdatenbank> EingespielteWeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiUndJb);
        return datenbank;
    }
}

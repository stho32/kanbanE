using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0511 (R00045 K3; Angriffsmatrix I0101 KL5, KL7, LA4): Klassen-Identität, Klasse, Fälligkeit und Labels der Aufgabe.
[TestFixture]
public sealed class KlasseFaelligLabelsMigrationTests
{
    private const string MigrationKlasse = "_klasse_faellig_labels.sql";
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private const string Superadmin = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'sa', N'Sa', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'sa', 'test', 1, 0, SYSDATETIMEOFFSET());
        """;

    private const string VorgabeUndAufgabe = """
        INSERT INTO dbo.Klassenvorgabe (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'feature', N'Funktion', '#b04a8c', {ts '2026-11-30 10:00:00'}, b.Id
               FROM dbo.Benutzer b;

        INSERT INTO dbo.Klassenvorgabe (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'bug', N'Fehler', 'red', {ts '2026-11-30 11:00:00'}, b.Id
               FROM dbo.Benutzer b;

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), N'Altbestand', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b;
        """;

    private const string VorgabeMitIdentitaet = """
        SELECT STRING_AGG(CAST(CONCAT(k.Schluessel, '|', v.Bezeichnung, '|', v.Farbe, '|', v.Position, '|',
                                      FORMAT(v.GeaendertAm, 'yyyy-MM-dd HH:mm'), '|', IIF(v.KlasseId = k.Id, 'id', 'fremd'))
                                 AS NVARCHAR(400)) COLLATE Latin1_General_100_BIN2, ';')
               WITHIN GROUP (ORDER BY v.Position)
          FROM dbo.Klassenvorgabe v
          JOIN dbo.Klasse         k ON k.Id = v.KlasseId;
        """;

    [Test]
    public async Task Wenn_die_Migration_auf_eine_Vorgabe_trifft_dann_hat_jeder_Schluessel_eine_Identitaet_und_die_Vorgabe_bleibt_unveraendert()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorKlasseAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, Superadmin + VorgabeUndAufgabe);

        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);

        Assert.That(await Datenbank.LiesWertAsync(verbindung, VorgabeMitIdentitaet),
            Is.EqualTo("feature|Funktion|#b04a8c|1|2026-11-30 10:00|id;bug|Fehler|red|2|2026-11-30 11:00|id"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Klasse;"), Is.EqualTo(2));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT CONCAT(Titel, '|', ISNULL(CAST(KlasseId AS VARCHAR(9)), '-'), '|', ISNULL(CAST(Faellig AS VARCHAR(10)), '-')) FROM dbo.Aufgabe;"),
            Is.EqualTo("Altbestand|-|-"));
        var zweiterLauf = await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Klasse;"), Is.EqualTo(2), $"zweiter Lauf: {zweiterLauf}");
        await FuegeKlassenvorgabeEinAsync(verbindung, "neu", "Neu");
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT MAX(Position) FROM dbo.Klassenvorgabe;"), Is.EqualTo(3),
            "die Reihenfolge zählt nach der Migration weiter");
    }

    [Test]
    public async Task Wenn_die_Migration_eingespielt_ist_dann_zeigt_jeder_neue_Verweis_auf_einen_Primaerschluessel_und_der_Schluessel_ist_keiner_mehr()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);

        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(f.parent_object_id), '.', COL_NAME(fc.parent_object_id, fc.parent_column_id), '>',
                                     OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id), '|',
                                     IIF(i.is_primary_key = 1, 'pk', 'kein-pk')), ';')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(f.parent_object_id), COL_NAME(fc.parent_object_id, fc.parent_column_id))
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
              JOIN sys.indexes             i  ON i.object_id = f.referenced_object_id
                                             AND i.index_id = f.key_index_id
             WHERE OBJECT_NAME(f.referenced_object_id) IN (N'Klasse', N'Aufgabe')
               AND OBJECT_NAME(f.parent_object_id) IN (N'Klassenvorgabe', N'Aufgabe', N'AufgabeLabel');
            """);
        Assert.That(verweise, Is.EqualTo("Aufgabe.KlasseId>Klasse.Id|pk;AufgabeLabel.AufgabeId>Aufgabe.Id|pk;Klassenvorgabe.KlasseId>Klasse.Id|pk"));
        var primaerschluessel = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(i.object_id), '(', COL_NAME(ic.object_id, ic.column_id), ')'), ';')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(i.object_id), ic.key_ordinal)
              FROM sys.indexes       i
              JOIN sys.index_columns ic ON ic.object_id = i.object_id
                                       AND ic.index_id = i.index_id
             WHERE i.is_primary_key = 1
               AND OBJECT_NAME(i.object_id) IN (N'Klasse', N'Klassenvorgabe', N'AufgabeLabel');
            """);
        Assert.That(primaerschluessel, Is.EqualTo("AufgabeLabel(AufgabeId);AufgabeLabel(Position);Klasse(Id);Klassenvorgabe(KlasseId)"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(TYPE_NAME(c.system_type_id), '|', c.is_nullable)
              FROM sys.columns c
             WHERE c.object_id = OBJECT_ID(N'dbo.Aufgabe')
               AND c.name = N'Faellig';
            """), Is.EqualTo("date|1"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Klassenvorgabe') AND name = N'Schluessel';"), Is.Zero,
            "der Schlüssel steht nur an der Identität");
    }

    [Test]
    public async Task Wenn_ein_Label_nach_der_Faltung_doppelt_ist_dann_weist_die_Tabelle_es_ab_und_die_Identitaet_einer_Klasse_bleibt_bestehen()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, Superadmin);
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT NEWID(), N'Altbestand', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
                   FROM dbo.Benutzer b;

            INSERT INTO dbo.Klasse (Schluessel)
                 VALUES ('bug');

            UPDATE dbo.Aufgabe
               SET KlasseId = (SELECT Id FROM dbo.Klasse);

            INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
                 SELECT Id, 1, N'ui', N'UI'
                   FROM dbo.Aufgabe;

            INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
                 SELECT Id, 2, N'Straße', N'STRAßE'
                   FROM dbo.Aufgabe;

            INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
                 SELECT Id, 3, N'STRASSE', N'STRASSE'
                   FROM dbo.Aufgabe;
            """);

        var doppelt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
                 SELECT Id, 4, N'UI', N'UI'
                   FROM dbo.Aufgabe;
            """));
        var loeschen = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.Klasse;"));

        Assert.That(doppelt!.Number, Is.EqualTo(2627));
        Assert.That(doppelt.Message, Does.Contain("UX_AufgabeLabel_Faltschluessel"), "eindeutig je Aufgabe, nicht Primärschlüssel");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeLabel;"), Is.EqualTo(3),
            "die Datenbank vergleicht den Faltschlüssel nur nach Bytes: Straße und STRASSE sind zwei Labels");
        Assert.That(loeschen!.Message, Does.Contain("FK_Aufgabe_Klasse"), "eine Identität, auf die eine Aufgabe zeigt, verschwindet nie (KL5)");
    }

    [Test]
    public async Task Wenn_die_Migration_abbricht_dann_steht_der_Ausgangsstand()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorKlasseAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, Superadmin + VorgabeUndAufgabe);
        await Datenbank.FuehreAusAsync(verbindung, "CREATE TABLE dbo.AufgabeLabel (Id INT NOT NULL);");

        Assert.CatchAsync(async () => await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm));

        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(Schluessel, '|', Position), ';') WITHIN GROUP (ORDER BY Position)
              FROM dbo.Klassenvorgabe;
            """), Is.EqualTo("feature|1;bug|2"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT OBJECT_ID(N'dbo.Klasse', N'U');"), Is.EqualTo(DBNull.Value));
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Aufgabe') AND name = N'KlasseId';"), Is.Zero);
    }

    private static async Task FuegeKlassenvorgabeEinAsync(string verbindung, string schluessel, string bezeichnung)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Klasse (Schluessel)
                 VALUES (@Schluessel);

            INSERT INTO dbo.Klassenvorgabe (KlasseId, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT SCOPE_IDENTITY(), @Bezeichnung, 'amber', SYSDATETIMEOFFSET(), MIN(b.Id)
                   FROM dbo.Benutzer b;
            """;
        befehl.Parameters.AddWithValue("@Schluessel", schluessel);
        befehl.Parameters.AddWithValue("@Bezeichnung", bezeichnung);
        await befehl.ExecuteNonQueryAsync();
    }

    private static async Task SpieleEinBisVorKlasseAsync(string verbindung)
    {
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieMigrationKlasse = migration.Name.EndsWith(MigrationKlasse, StringComparison.Ordinal);
            if (istDieMigrationKlasse)
            {
                break;
            }

            vorher.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(verbindung, EingespieltAm);
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.tables WHERE name = N'Klasse';"), Is.Zero, "Stand vor der Migration");
    }
}

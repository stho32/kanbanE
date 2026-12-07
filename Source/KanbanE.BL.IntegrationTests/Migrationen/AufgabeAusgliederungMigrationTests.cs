using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0854 (R00088 K10; Angriffsmatrix I0229 R6): je Aufgabe höchstens eine Zeile, Verweise nur auf Primärschlüssel, Index auf der Quelle, bei Abbruch der Ausgangsstand.
[TestFixture]
public sealed class AufgabeAusgliederungMigrationTests
{
    private const string Migration = "0029_aufgabe_ausgliederung.sql";
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 7, 9, 0, 0, TimeSpan.Zero);

    private const string MiMitDreiAufgaben = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'mi', N'Mi', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'mi', 'test', 0, 0, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), t.Titel, SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b
              CROSS JOIN (VALUES (N'Quelle'), (N'Erste'), (N'Zweite')) t (Titel);
        """;

    [Test]
    public async Task Wenn_eine_Aufgabe_zweimal_als_ausgegliedert_eingetragen_wird_dann_weist_der_Primaerschluessel_die_zweite_Zeile_ab()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        await TrageEinAsync(verbindung, "Erste");
        var doppelt = Assert.ThrowsAsync<SqlException>(() => TrageEinAsync(verbindung, "Erste"));
        await TrageEinAsync(verbindung, "Zweite");

        Assert.That(doppelt!.Message, Does.Contain("PK_AufgabeAusgliederung"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeAusgliederung;"), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_Quelle_die_Aufgabe_selbst_ist_oder_eine_Kennung_nicht_besteht_dann_weist_die_Tabelle_es_ab()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var selbst = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.AufgabeAusgliederung (AufgabeId, QuelleAufgabeId, TeilaufgabeId, BenutzerId, Zeitpunkt)
                 SELECT a.Id, a.Id, NEWID(), b.Id, SYSDATETIMEOFFSET()
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Benutzer b
                  WHERE a.Titel = N'Erste';
            """));
        var ohneQuelle = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.AufgabeAusgliederung (AufgabeId, QuelleAufgabeId, TeilaufgabeId, BenutzerId, Zeitpunkt)
                 SELECT a.Id, NEWID(), NEWID(), b.Id, SYSDATETIMEOFFSET()
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Benutzer b
                  WHERE a.Titel = N'Erste';
            """));

        Assert.That(selbst!.Message, Does.Contain("CK_AufgabeAusgliederung_Quelle"));
        Assert.That(ohneQuelle!.Message, Does.Contain("FK_AufgabeAusgliederung_Quelle"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.AufgabeAusgliederung;"), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Tabelle_besteht_dann_zeigen_alle_Verweise_auf_Primaerschluessel_ohne_Kaskade_die_Teilaufgabe_hat_keinen_und_der_Index_auf_der_Quelle_steht()
    {
        await using var datenbank = await EingespielteWeltAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;

        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(f.name, '>', OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id),
                              '|', f.delete_referential_action_desc) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY f.name)
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
             WHERE f.parent_object_id = OBJECT_ID(N'dbo.AufgabeAusgliederung');
            """);

        Assert.That(verweise, Is.EqualTo("FK_AufgabeAusgliederung_Aufgabe>Aufgabe.Id|NO_ACTION;FK_AufgabeAusgliederung_Benutzer>Benutzer.Id|NO_ACTION;"
            + "FK_AufgabeAusgliederung_Quelle>Aufgabe.Id|NO_ACTION"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.AufgabeAusgliederung') AND (name LIKE N'%Kuerzel%' OR name LIKE N'%Slug%' OR name LIKE N'%Titel%' OR name LIKE N'%Nummer%');"),
            Is.Zero, "keine Spalte für Kürzel, Slug, Titel oder Nummer");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM sys.indexes i
              JOIN sys.index_columns c ON c.object_id = i.object_id AND c.index_id = i.index_id
             WHERE i.object_id = OBJECT_ID(N'dbo.AufgabeAusgliederung')
               AND i.name = N'IX_AufgabeAusgliederung_Quelle'
               AND COL_NAME(c.object_id, c.column_id) = N'QuelleAufgabeId';
            """), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Migration_0029_abbricht_dann_bleiben_weder_Tabelle_noch_Journaleintrag()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var alle = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieAusgliederung = migration.Name.EndsWith(Migration, StringComparison.Ordinal);
            if (istDieAusgliederung)
            {
                alle.Add(migration with { Sql = migration.Sql + "\nTHROW 50001, 'Abbruchmarke', 1;" });
                break;
            }

            alle.Add(migration);
        }

        var fehler = Assert.CatchAsync(async () =>
            await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(alle)).EinspielenAsync(verbindung, EingespieltAm));

        Assert.That(fehler!.Message, Does.Contain("Abbruchmarke"), "die Migration 0029 selbst scheitert, nicht eine frühere");
        Assert.That(fehler.Message, Does.Contain(Migration));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT OBJECT_ID(N'dbo.AufgabeAusgliederung', N'U');"), Is.EqualTo(DBNull.Value));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Schemamigration WHERE Id = 29;"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Schemamigration;"), Is.EqualTo(alle.Count - 1), "frühere Migrationen bleiben eingespielt");
    }

    private static async Task<Testdatenbank> EingespielteWeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, MiMitDreiAufgaben);
        return datenbank;
    }

    private static Task TrageEinAsync(string verbindung, string aufgabe) => Datenbank.FuehreAusAsync(verbindung, $"""
        INSERT INTO dbo.AufgabeAusgliederung (AufgabeId, QuelleAufgabeId, TeilaufgabeId, BenutzerId, Zeitpunkt)
             SELECT a.Id, q.Id, NEWID(), b.Id, SYSDATETIMEOFFSET()
               FROM dbo.Aufgabe a
              CROSS JOIN dbo.Aufgabe q
              CROSS JOIN dbo.Benutzer b
              WHERE a.Titel = N'{aufgabe}'
                AND q.Titel = N'Quelle';
        """);
}

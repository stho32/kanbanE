using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0582 (R00050 K3; Angriffsmatrix I0110 M1–M4, M8): Signal per Identität, Einrichtung daneben, Signale der Aufgabe per Primärschlüssel.
[TestFixture]
public sealed class SignalIdentitaetMigrationTests
{
    private const string MigrationSignal = "_signal_identitaet.sql";
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private const string SuperadminUndAufgabe = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (N'sa', N'Sa', 1, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (SCOPE_IDENTITY(), N'sa', 'test', 1, 0, SYSDATETIMEOFFSET());

        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT NEWID(), N'Login reparieren', SYSDATETIMEOFFSET(), b.Id, SYSDATETIMEOFFSET(), b.Id
               FROM dbo.Benutzer b;
        """;

    // Anlegereihenfolge ≠ Schlüsselreihenfolge, Positionen mit Lücke (mitte entfernt): eine Zuordnung über die Position statt über den
    // Schlüssel vertauschte Bezeichnung und Farbe (M1).
    private const string BestandVorDerMigration = """
        INSERT INTO dbo.Signal (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'zeta', N'Z', 'red', {ts '2026-11-30 10:00:00'}, b.Id
               FROM dbo.Benutzer b;

        INSERT INTO dbo.Signal (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'alpha', N'A', 'blue', {ts '2026-11-30 11:00:00'}, b.Id
               FROM dbo.Benutzer b;

        INSERT INTO dbo.Signal (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'mitte', N'M', 'green', {ts '2026-11-30 12:00:00'}, b.Id
               FROM dbo.Benutzer b;

        INSERT INTO dbo.Signal (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'ende', N'E', 'teal', {ts '2026-11-30 13:00:00'}, b.Id
               FROM dbo.Benutzer b;

        DELETE
          FROM dbo.Signal
         WHERE Schluessel = 'mitte';

        INSERT INTO dbo.Signal (Schluessel, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'beta', N'B', 'violet', {ts '2026-11-30 14:00:00'}, b.Id
               FROM dbo.Benutzer b;
        """;

    private const string EinrichtungenVorher = """
        SELECT STRING_AGG(CAST(CONCAT(Schluessel, '|', Bezeichnung, '|', Farbe, '|', Position, '|', FORMAT(GeaendertAm, 'yyyy-MM-dd HH:mm'))
                               AS NVARCHAR(400)) COLLATE Latin1_General_100_BIN2, ';')
               WITHIN GROUP (ORDER BY Position)
          FROM dbo.Signal;
        """;

    private const string EinrichtungenNachher = """
        SELECT STRING_AGG(CAST(CONCAT(s.Schluessel, '|', e.Bezeichnung, '|', e.Farbe, '|', e.Position, '|',
                                      FORMAT(e.GeaendertAm, 'yyyy-MM-dd HH:mm')) AS NVARCHAR(400)) COLLATE Latin1_General_100_BIN2, ';')
               WITHIN GROUP (ORDER BY e.Position)
          FROM dbo.Signaleinrichtung e
          JOIN dbo.Signal            s ON s.Id = e.SignalId;
        """;

    [Test]
    public async Task M1_Wenn_die_Migration_auf_Einrichtungen_trifft_dann_hat_jeder_Schluessel_eine_Identitaet_und_seine_Einrichtung_bleibt_unveraendert()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorSignalAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, SuperadminUndAufgabe + BestandVorDerMigration);
        var vorher = await Datenbank.LiesWertAsync(verbindung, EinrichtungenVorher);

        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);

        Assert.That(vorher, Is.EqualTo("zeta|Z|red|1|2026-11-30 10:00;alpha|A|blue|2|2026-11-30 11:00;ende|E|teal|4|2026-11-30 13:00;" +
            "beta|B|violet|5|2026-11-30 14:00"), "Positivkontrolle des Bestands");
        Assert.That(await Datenbank.LiesWertAsync(verbindung, EinrichtungenNachher), Is.EqualTo(vorher));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signal;"), Is.EqualTo(4), "je Schlüssel genau eine Identität");
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM dbo.Signaleinrichtung e JOIN dbo.Signal s ON s.Id = e.SignalId JOIN dbo.Benutzer b ON b.Id = e.GeaendertVonBenutzerId;"),
            Is.EqualTo(4), "geändert von bleibt übernommen");
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Signal (Schluessel)
                 VALUES ('neu');

            INSERT INTO dbo.Signaleinrichtung (SignalId, Bezeichnung, Farbe, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT SCOPE_IDENTITY(), N'Neu', 'amber', SYSDATETIMEOFFSET(), MIN(b.Id)
                   FROM dbo.Benutzer b;
            """);
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT TOP (1) s.Schluessel FROM dbo.Signaleinrichtung e JOIN dbo.Signal s ON s.Id = e.SignalId ORDER BY e.Position DESC;"),
            Is.EqualTo("neu"), "die Reihenfolge zählt nach der Migration weiter");
        var zweiterLauf = await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signal;"), Is.EqualTo(5), $"zweiter Lauf spielt nichts doppelt ein: {zweiterLauf}");
    }

    [Test]
    public async Task M3_M4_M8_Wenn_die_Migration_eingespielt_ist_dann_zeigt_die_Aufgabe_per_Primaerschluessel_auf_eine_Identitaet_die_nie_verschwindet()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);
        await Datenbank.FuehreAusAsync(verbindung, SuperadminUndAufgabe + """
            INSERT INTO dbo.Signal (Schluessel)
                 VALUES ('fragen');

            INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId)
                 SELECT a.Id, s.Id
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Signal s;
            """);

        var doppelt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId)
                 SELECT a.Id, s.Id
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Signal s;
            """));
        var loeschen = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "DELETE FROM dbo.Signal;"));
        var reserviert = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "INSERT INTO dbo.Signal (Schluessel) VALUES ('due');"));
        var beliebig = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, "INSERT INTO dbo.Signal (Schluessel) VALUES ('any');"));

        Assert.That(doppelt!.Number, Is.EqualTo(2627), "eine Aufgabe trägt ein Signal einmal");
        Assert.That(loeschen!.Number, Is.EqualTo(547));
        Assert.That(loeschen.Message, Does.Contain("FK_AufgabeSignal_Signal"), "keine Kaskade: eine getragene Identität verschwindet nie");
        Assert.That(new[] { reserviert!.Number, beliebig!.Number }, Is.All.EqualTo(547), "zweite Schranke: due und any bekommen nie eine Identität");
        var verweise = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(f.parent_object_id), '.', COL_NAME(fc.parent_object_id, fc.parent_column_id), '>',
                                     OBJECT_NAME(f.referenced_object_id), '.', COL_NAME(fc.referenced_object_id, fc.referenced_column_id), '|',
                                     IIF(i.is_primary_key = 1, 'pk', 'kein-pk'), '|', f.delete_referential_action_desc), ';')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(f.parent_object_id), COL_NAME(fc.parent_object_id, fc.parent_column_id))
              FROM sys.foreign_keys        f
              JOIN sys.foreign_key_columns fc ON fc.constraint_object_id = f.object_id
              JOIN sys.indexes             i  ON i.object_id = f.referenced_object_id
                                             AND i.index_id = f.key_index_id
             WHERE OBJECT_NAME(f.parent_object_id) IN (N'AufgabeSignal', N'Signaleinrichtung')
               AND OBJECT_NAME(f.referenced_object_id) IN (N'Signal', N'Aufgabe');
            """);
        Assert.That(verweise, Is.EqualTo("AufgabeSignal.AufgabeId>Aufgabe.Id|pk|NO_ACTION;AufgabeSignal.SignalId>Signal.Id|pk|NO_ACTION;" +
            "Signaleinrichtung.SignalId>Signal.Id|pk|NO_ACTION"));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(OBJECT_NAME(i.object_id), '.', i.name, '(', COL_NAME(ic.object_id, ic.column_id), ')'), ';')
                   WITHIN GROUP (ORDER BY OBJECT_NAME(i.object_id), i.name, ic.key_ordinal)
              FROM sys.indexes       i
              JOIN sys.index_columns ic ON ic.object_id = i.object_id
                                       AND ic.index_id = i.index_id
             WHERE OBJECT_NAME(i.object_id) = N'AufgabeSignal';
            """), Is.EqualTo("AufgabeSignal.IX_AufgabeSignal_Signal(SignalId);AufgabeSignal.IX_AufgabeSignal_Signal(AufgabeId);" +
            "AufgabeSignal.PK_AufgabeSignal(AufgabeId);AufgabeSignal.PK_AufgabeSignal(SignalId)"));
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Signaleinrichtung') AND name = N'Schluessel';"), Is.Zero,
            "der Schlüssel steht nur an der Identität");
    }

    [Test]
    public async Task M1_Wenn_Schluessel_sich_nur_binaer_oder_im_Leerraum_unterscheiden_dann_nimmt_die_Identitaet_sie_nicht_als_gleich()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await new MigrationenEinspielen().EinspielenAsync(verbindung, EingespieltAm);

        await Datenbank.FuehreAusAsync(verbindung, "INSERT INTO dbo.Signal (Schluessel) VALUES ('fragen'), ('Fragen');");

        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signal;"), Is.EqualTo(2), "binär: Fragen ist nicht fragen");
    }

    [Test]
    public async Task M2_Wenn_die_Migration_abbricht_dann_steht_der_Ausgangsstand()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorSignalAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, SuperadminUndAufgabe + BestandVorDerMigration);
        var vorher = await Datenbank.LiesWertAsync(verbindung, EinrichtungenVorher);
        var alle = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieSignalmigration = migration.Name.EndsWith(MigrationSignal, StringComparison.Ordinal);
            if (istDieSignalmigration)
            {
                alle.Add(migration with { Sql = migration.Sql + "\nTHROW 50001, 'Abbruchmarke', 1;" });
                break;
            }

            alle.Add(migration);
        }

        Assert.CatchAsync(async () => await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(alle)).EinspielenAsync(verbindung, EingespieltAm));

        Assert.That(await Datenbank.LiesWertAsync(verbindung, EinrichtungenVorher), Is.EqualTo(vorher));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT OBJECT_ID(N'dbo.Signaleinrichtung', N'U');"), Is.EqualTo(DBNull.Value));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT OBJECT_ID(N'dbo.AufgabeSignal', N'U');"), Is.EqualTo(DBNull.Value));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT COL_NAME(ic.object_id, ic.column_id) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id WHERE i.is_primary_key = 1 AND i.object_id = OBJECT_ID(N'dbo.Signal');"),
            Is.EqualTo("Schluessel"));
    }

    private static async Task SpieleEinBisVorSignalAsync(string verbindung)
    {
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieSignalmigration = migration.Name.EndsWith(MigrationSignal, StringComparison.Ordinal);
            if (istDieSignalmigration)
            {
                break;
            }

            vorher.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(verbindung, EingespieltAm);
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.tables WHERE name = N'Signaleinrichtung';"), Is.Zero, "Stand vor der Migration");
    }
}

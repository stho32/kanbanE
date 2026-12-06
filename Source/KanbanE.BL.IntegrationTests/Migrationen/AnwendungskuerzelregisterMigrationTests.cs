using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Start;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class AnwendungskuerzelregisterMigrationTests
{
    [Test]
    public async Task Wenn_Anwendungen_migriert_werden_dann_sind_alle_heutigen_Kuerzel_im_eigenen_Register()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var (bestand, registermigration) = await RichteBestandEinAsync(verbindung);
        // Spätere Migrationen anderer Karten laufen mit; erwartet wird genau alles nach dem Bestand, die Registermigration darunter.
        var alle = new MigrationenAusRessourcen().Lesen();
        var erwartet = new List<Migration>();
        for (var index = bestand.Count; index < alle.Anzahl; index++)
        {
            erwartet.Add(alle[index]);
        }


        var bericht = await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UtcNow);
        var wiederholung = await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.UtcNow);

        Assert.That(bericht.AnzahlEingespielt, Is.EqualTo(erwartet.Count));
        Assert.That(erwartet.Select(migration => migration.Name), Does.Contain(registermigration.Name));
        var journal = await Journalleser.LiesAsync(verbindung);
        Assert.That(journal.Select(eintrag => eintrag.Name), Does.Contain(registermigration.Name), "Registermigration steht im Journal");
        Assert.That(journal, Has.Count.EqualTo(bestand.Count + erwartet.Count));
        Assert.That(wiederholung.AnzahlEingespielt, Is.Zero);
        var register = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(r.Kuerzel, ',') WITHIN GROUP (ORDER BY r.Kuerzel)
              FROM dbo.Anwendungskuerzelregister r
              JOIN dbo.Anwendung a ON a.Id = r.AnwendungId AND a.Kuerzel = r.Kuerzel
             WHERE r.AbgeloestAm IS NULL
               AND r.AbgeloestVonBenutzerId IS NULL;
            """);
        Assert.That(register, Is.EqualTo("5,gw,kd,kdabcdef"));
        var schluessel = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(c.collation_name COLLATE DATABASE_DEFAULT, '|', c.max_length, '|', kc.type COLLATE DATABASE_DEFAULT)
              FROM sys.columns c
              JOIN sys.index_columns ic ON ic.object_id = c.object_id AND ic.column_id = c.column_id
              JOIN sys.key_constraints kc ON kc.parent_object_id = ic.object_id AND kc.unique_index_id = ic.index_id
             WHERE c.object_id = OBJECT_ID(N'dbo.Anwendungskuerzelregister')
               AND c.name = N'Kuerzel';
            """);
        Assert.That(schluessel, Is.EqualTo("Latin1_General_100_BIN2|8|UQ"));
    }

    [Test]
    public async Task Wenn_die_Migration_nach_der_Rueckfuellung_abbricht_dann_bleiben_Schema_und_Bestand_unveraendert()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var (bestand, registermigration) = await RichteBestandEinAsync(verbindung);
        var journal = await Journalleser.LiesAsync(verbindung);
        var abbruch = registermigration with { Sql = registermigration.Sql + "\nTHROW 50001, 'Abbruchmarke', 1;" };
        var migrationen = new KanbanE.BL.Migrationen.Migrationen(bestand.Append(abbruch));

        var fehler = Assert.ThrowsAsync<StartVerweigertException>(() =>
            new MigrationenEinspielen(migrationen).EinspielenAsync(verbindung, DateTimeOffset.UtcNow));

        Assert.That(fehler!.Message, Does.Contain("Abbruchmarke"));
        Assert.That(await Journalleser.LiesAsync(verbindung), Is.EqualTo(journal));
        var neueObjekte = await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM sys.objects
             WHERE name IN (N'Anwendungskuerzelregister', N'TR_Anwendung_Kuerzelregister');
            """);
        Assert.That(neueObjekte, Is.Zero);
        var anwendungen = await new AnwendungRepository(verbindung).LiesAsync();
        Assert.That(anwendungen.Select(anwendung => anwendung.Kuerzel), Is.EqualTo(new[] { "5", "gw", "kd", "kdabcdef" }));
    }

    [TestCase("INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId) VALUES ('kd', N'Probe', SYSDATETIMEOFFSET(), 1);")]
    [TestCase("UPDATE dbo.Anwendung SET Kuerzel = 'kd' WHERE Kuerzel = 'gw';")]
    [TestCase("UPDATE dbo.Anwendung SET Kuerzel = 'kd' WHERE Kuerzel = 'kx';")]
    public async Task Wenn_ein_abgeloestes_Kuerzel_erneut_geschrieben_wird_dann_weist_die_Datenbank_es_ab(string schreibweg)
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await FuegeAnwendungenEinAsync(verbindung);
        await WechsleKuerzelAsync(verbindung);

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(verbindung, schreibweg));

        Assert.That(fehler!.Number, Is.EqualTo(2627));
        Assert.That(fehler.Message, Does.Contain("UQ_Anwendungskuerzelregister_Kuerzel"));
        var register = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(a.Kuerzel, '|', r.AbgeloestVonBenutzerId)
              FROM dbo.Anwendungskuerzelregister r
              JOIN dbo.Anwendung a ON a.Id = r.AnwendungId
             WHERE r.Kuerzel = 'kd'
               AND r.AbgeloestAm = a.GeaendertAm;
            """);
        Assert.That(register, Is.EqualTo("kx|1"));
    }

    [TestCase("kd", "kx")]
    [TestCase("gw", "gw")]
    public async Task Wenn_eine_Anwendung_entfernt_wird_dann_wird_nur_ihr_aktuelles_Kuerzel_frei(string bisher, string aktuell)
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await FuegeAnwendungenEinAsync(verbindung);
        await WechsleKuerzelAsync(verbindung);
        var repository = new AnwendungRepository(verbindung);

        var entfernt = await repository.EntfernenAsync(aktuell);
        var neuAngelegt = await repository.AnlegenAsync(new Anwendung(aktuell, "Neu", null), 1, DateTimeOffset.UtcNow);

        Assert.That(entfernt.Ausgang, Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(neuAngelegt, Is.EqualTo(Anwendungsausgang.Erfolg));
        var aktuelleRegisterzeilen = await Datenbank.ZaehleAsync(verbindung, """
            SELECT COUNT(*)
              FROM dbo.Anwendungskuerzelregister r
              JOIN dbo.Anwendung a ON a.Id = r.AnwendungId AND a.Kuerzel = r.Kuerzel
             WHERE a.Name = N'Neu'
               AND r.AbgeloestAm IS NULL;
            """);
        Assert.That(aktuelleRegisterzeilen, Is.EqualTo(1));
        var istAbgeloest = bisher != aktuell;
        if (istAbgeloest)
        {
            var abgeloest = await repository.AnlegenAsync(new Anwendung(bisher, "Andere", null), 1, DateTimeOffset.UtcNow);
            Assert.That(abgeloest, Is.EqualTo(Anwendungsausgang.KuerzelVergeben));
        }
    }

    private static async Task<(List<Migration> Bestand, Migration Registermigration)> RichteBestandEinAsync(string verbindung)
    {
        var bestand = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istRegistermigration = migration.Name.EndsWith("_anwendungskuerzel_aenderbar.sql", StringComparison.Ordinal);
            if (istRegistermigration)
            {
                var migrationen = new KanbanE.BL.Migrationen.Migrationen(bestand);
                await new MigrationenEinspielen(migrationen).EinspielenAsync(verbindung, DateTimeOffset.UtcNow);
                var einrichtung = new Einrichtung(new BenutzerRepository(verbindung), new Zufall(), TimeProvider.System);
                var superadmin = await einrichtung.SuperadminFestlegenAsync("superadmin-test-passwort");
                Assert.That(superadmin.Ausgang, Is.EqualTo(Einrichtungsausgang.Festgelegt));
                await FuegeAnwendungenEinAsync(verbindung);
                return (bestand, migration);
            }

            bestand.Add(migration);
        }

        throw new InvalidOperationException("Die Registermigration fehlt.");
    }

    private static Task FuegeAnwendungenEinAsync(string verbindung) =>
        Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ('gw', N'gitreviewA', SYSDATETIMEOFFSET(), 1),
                        ('5', N'Fünf', SYSDATETIMEOFFSET(), 1),
                        ('kd', N'kanbanD', SYSDATETIMEOFFSET(), 1),
                        ('kdabcdef', N'Acht', SYSDATETIMEOFFSET(), 1);
            """);

    private static Task WechsleKuerzelAsync(string verbindung) =>
        Datenbank.FuehreAusAsync(verbindung, """
            UPDATE dbo.Anwendung
               SET Kuerzel = 'kx', GeaendertAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel = 'kd';
            """);
}

using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class BoardAnsehenAltbestandMigrationTests
{
    private const string MigrationBoardAnsehen = "_board_ansehen.sql";
    private const string MiLegtZweiBoardsAn = """
        INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
             VALUES ('eigen', 'entwicklung', 0),
                    ('eigen', 'privat', 0);

        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                               GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'entwicklung', N'Entwicklung', n.Id, '2026-10-01T10:00:00+00:00', mi.Id,
                    '2026-10-01T10:00:00+00:00', mi.Id
               FROM dbo.Nummernkreis n
              CROSS JOIN dbo.Benutzer mi
              WHERE n.Kennung = 'entwicklung'
                AND mi.Anmeldename = N'mi';

        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                               GeaendertAm, GeaendertVonBenutzerId)
             SELECT 'privat', N'Privat', n.Id, '2026-10-02T09:30:00+00:00', mi.Id,
                    '2026-10-02T09:30:00+00:00', mi.Id
               FROM dbo.Nummernkreis n
              CROSS JOIN dbo.Benutzer mi
              WHERE n.Kennung = 'privat'
                AND mi.Anmeldename = N'mi';

        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe)
             SELECT b.Id, b.AngelegtVonBenutzerId, 3
               FROM dbo.Board b;
        """;

    [Test]
    public async Task Wenn_0005_auf_Boards_von_mi_vor_dem_ersten_Oeffnen_eingespielt_wird_dann_liest_mi_beide_und_Privat_steht_vorn_und_andere_sehen_keinen()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorBoardAnsehenAsync(verbindung);
        await LegeBenutzerAnAsync(verbindung, ("sa", true), ("mi", false), ("jb", false), ("neu", false));
        await Datenbank.FuehreAusAsync(verbindung, MiLegtZweiBoardsAn);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Board"), Is.EqualTo(2));

        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);

        var lesen = new SichtbareBoardsLesen(verbindung);
        Assert.That(await SlugsAsync(lesen, verbindung, "mi"), Is.EqualTo(new[] { "privat", "entwicklung" }));
        Assert.That(await SlugsAsync(lesen, verbindung, "mi", proSeite: "1"), Is.EqualTo(new[] { "privat" }), "Startadresse #/ öffnet Privat");
        Assert.That(await SlugsAsync(lesen, verbindung, "jb"), Is.Empty, "jb ohne Recht");
        Assert.That(await SlugsAsync(lesen, verbindung, "neu"), Is.Empty, "frischer Benutzer ohne Board");
        Assert.That(await SlugsAsync(lesen, verbindung, "sa"), Is.Empty, "der Superadmin hat nichts angelegt");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardNutzung"), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_0005_eingespielt_wird_dann_traegt_die_Nutzung_den_Zeitpunkt_der_Anlage_und_je_Anleger_und_Board_eine_Zeile()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorBoardAnsehenAsync(verbindung);
        await LegeBenutzerAnAsync(verbindung, ("sa", true), ("mi", false));
        await Datenbank.FuehreAusAsync(verbindung, MiLegtZweiBoardsAn);

        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);

        var nutzungen = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(u.Anmeldename, '|', b.Slug, '|', FORMAT(n.ZuletztAm, 'yyyy-MM-ddTHH:mm:sszzz')), ';')
                   WITHIN GROUP (ORDER BY b.Slug)
              FROM dbo.BoardNutzung n
              JOIN dbo.Benutzer u ON u.Id = n.BenutzerId
              JOIN dbo.Board b ON b.Id = n.BoardId;
            """);
        Assert.That(nutzungen, Is.EqualTo("mi|entwicklung|2026-10-01T10:00:00+00:00;mi|privat|2026-10-02T09:30:00+00:00"));
    }

    [Test]
    public async Task Wenn_0005_auf_Boards_mit_entzogenem_Recht_geloeschten_und_Superadminboards_eingespielt_wird_dann_erscheinen_nur_die_dem_Anleger_sichtbaren()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorBoardAnsehenAsync(verbindung);
        await LegeBenutzerAnAsync(verbindung, ("sa", true), ("mi", false), ("jb", false));
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'kreis', 0);

            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId, GeloeschtAm)
                 SELECT v.Slug, v.Titel, n.Id, v.AngelegtAm, u.Id, v.AngelegtAm, u.Id, v.GeloeschtAm
                   FROM (VALUES ('eingeladen', N'Nur eingeladen', 'mi', '2026-10-01T10:00:00+00:00', NULL),
                                ('entzogen', N'Recht entzogen', 'mi', '2026-10-02T10:00:00+00:00', NULL),
                                ('geloescht', N'Gelöscht', 'mi', '2026-10-03T10:00:00+00:00', '2026-10-04T10:00:00+00:00'),
                                ('verwaltung', N'Verwaltung', 'sa', '2026-10-05T10:00:00+00:00', NULL),
                                ('von-jb', N'Von jb', 'jb', '2026-10-06T10:00:00+00:00', NULL))
                        AS v (Slug, Titel, Anleger, AngelegtAm, GeloeschtAm)
                   JOIN dbo.Benutzer u ON u.Anmeldename = v.Anleger
             CROSS JOIN dbo.Nummernkreis n;

            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe)
                 SELECT b.Id, u.Id, v.Stufe
                   FROM (VALUES ('eingeladen', 'mi', 1),
                                ('geloescht', 'mi', 3),
                                ('von-jb', 'jb', 3),
                                ('entzogen', 'jb', 3))
                        AS v (Slug, Anmeldename, Stufe)
                   JOIN dbo.Board b ON b.Slug = v.Slug
                   JOIN dbo.Benutzer u ON u.Anmeldename = v.Anmeldename;
            """);

        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);

        var lesen = new SichtbareBoardsLesen(verbindung);
        Assert.That(await SlugsAsync(lesen, verbindung, "mi"), Is.EqualTo(new[] { "eingeladen" }), "entzogen und gelöscht fehlen");
        Assert.That(await SlugsAsync(lesen, verbindung, "sa"), Is.EqualTo(new[] { "verwaltung" }), "der Superadmin sieht sein Board ohne Recht");
        Assert.That(await SlugsAsync(lesen, verbindung, "jb"), Is.EqualTo(new[] { "von-jb" }));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardNutzung"), Is.EqualTo(3));
    }

    [Test]
    public async Task Wenn_0005_auf_einer_Datenbank_ohne_Boards_eingespielt_wird_dann_bleibt_die_Nutzung_leer()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorBoardAnsehenAsync(verbindung);
        await LegeBenutzerAnAsync(verbindung, ("sa", true), ("mi", false));

        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);

        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardNutzung"), Is.Zero);
    }

    private static async Task SpieleEinBisVorBoardAnsehenAsync(string verbindung)
    {
        var bisVierte = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieMigrationBoardAnsehen = migration.Name.EndsWith(MigrationBoardAnsehen, StringComparison.Ordinal);
            if (istDieMigrationBoardAnsehen)
            {
                break;
            }

            bisVierte.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(bisVierte)).EinspielenAsync(verbindung, DateTimeOffset.Now);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM sys.tables WHERE name = N'BoardNutzung'"), Is.Zero, "Stand vor 0005");
    }

    private static async Task LegeBenutzerAnAsync(string verbindung, params (string Name, bool IstSuperadmin)[] benutzer)
    {
        foreach (var (name, istSuperadmin) in benutzer)
        {
            var superadmin = 0;
            if (istSuperadmin)
            {
                superadmin = 1;
            }

            await Datenbank.FuehreAusAsync(verbindung, $"""
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                     VALUES (N'{name}', N'{name}', 1, SYSDATETIMEOFFSET());

                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                     VALUES (SCOPE_IDENTITY(), N'{name}', 'test', {superadmin}, 0, SYSDATETIMEOFFSET());
                """);
        }
    }

    private static async Task<string[]> SlugsAsync(SichtbareBoardsLesen lesen, string verbindung, string anmeldename, string? proSeite = null)
    {
        var benutzer = await BenutzerAsync(verbindung, anmeldename);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, new("zuletzt", false), new(null, false), new(proSeite, false), new(null, false));
        var gefunden = (Boardauswahlergebnis.Gefunden)ergebnis;
        var slugs = new List<string>();
        foreach (var eintrag in gefunden.Auswahl)
        {
            slugs.Add(eintrag.Slug);
        }

        return slugs.ToArray();
    }

    private static async Task<AngemeldeterBenutzer> BenutzerAsync(string verbindung, string anmeldename)
    {
        var zeile = await Datenbank.LiesWertAsync(verbindung, $"""
            SELECT CONCAT(b.Id, '|', b.IstSuperadmin)
              FROM dbo.Benutzer b
             WHERE b.Anmeldename = N'{anmeldename}';
            """);
        var teile = ((string)zeile!).Split('|');
        return new AngemeldeterBenutzer(int.Parse(teile[0]), anmeldename, anmeldename, teile[1] == "1", Sitzungswert.IdHashVon("sitzung"), false, null, Zugangsart.Sitzung);
    }
}

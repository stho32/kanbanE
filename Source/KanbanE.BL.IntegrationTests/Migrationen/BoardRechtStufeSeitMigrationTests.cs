using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Migrationen;

[TestFixture]
public sealed class BoardRechtStufeSeitMigrationTests
{
    private const string MigrationStufeSeit = "_board_recht_stufe_seit.sql";

    [Test]
    public async Task Wenn_die_Migration_auf_Rechte_des_Altbestands_trifft_dann_beginnt_jede_Stufe_mit_der_Anlage_ihres_Boards()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await SpieleEinBisVorStufeSeitAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'mi', N'Mira Imhof', 1, '2026-09-01T08:00:00+00:00'),
                        (N'jb', N'Jonas Bauer', 1, '2026-09-01T08:00:00+00:00');

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 SELECT p.Id, p.Kuerzel, 'test', 0, 0, p.AngelegtAm
                   FROM dbo.Person p;

            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'entwicklung', 0),
                        ('eigen', 'privat', 0);

            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId)
                 SELECT n.Kennung, n.Kennung, n.Id,
                        CASE
                            WHEN n.Kennung = 'entwicklung'
                            THEN '2026-10-01T10:00:00+02:00'
                            ELSE '2026-10-02T09:30:00+00:00'
                        END,
                        mi.Id, '2026-11-01T10:00:00+00:00', mi.Id
                   FROM dbo.Nummernkreis n
             CROSS JOIN dbo.Benutzer mi
                  WHERE mi.Anmeldename = N'mi';

            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe)
                 SELECT b.Id, u.Id, 3
                   FROM dbo.Board b
             CROSS JOIN dbo.Benutzer u
                  WHERE u.Anmeldename = N'mi'
                     OR b.Slug = 'privat';
            """);

        await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);

        var seit = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(b.Slug, '|', u.Anmeldename, '|', FORMAT(r.StufeSeit, 'yyyy-MM-ddTHH:mm:sszzz')), ';')
                   WITHIN GROUP (ORDER BY b.Slug, u.Anmeldename)
              FROM dbo.BoardRecht r
              JOIN dbo.Board b ON b.Id = r.BoardId
              JOIN dbo.Benutzer u ON u.Id = r.BenutzerId;
            """);
        Assert.That(seit, Is.EqualTo(
            "entwicklung|mi|2026-10-01T10:00:00+02:00;privat|jb|2026-10-02T09:30:00+00:00;privat|mi|2026-10-02T09:30:00+00:00"));
        var spalte = await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT(t.name, '|', c.is_nullable)
              FROM sys.columns c
              JOIN sys.types t ON t.user_type_id = c.user_type_id
             WHERE c.object_id = OBJECT_ID(N'dbo.BoardRecht')
               AND c.name = N'StufeSeit';
            """);
        Assert.That(spalte, Is.EqualTo("datetimeoffset|0"));

        var zweiterLauf = await new MigrationenEinspielen().EinspielenAsync(verbindung, DateTimeOffset.Now);
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardRecht WHERE StufeSeit <> (SELECT b.AngelegtAm FROM dbo.Board b WHERE b.Id = BoardId);"),
            Is.Zero, $"zweiter Lauf: {zweiterLauf}");
    }

    [Test]
    public async Task Wenn_ein_Board_angelegt_wird_dann_beginnt_die_Stufe_des_Anlegers_zur_Zeit_der_Uhr()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var spaeter = Boardwelt.Zehn.AddHours(3).AddMinutes(7);
        welt.Uhr.Jetzt = spaeter;

        var board = await welt.MiLegtAnAsync("Entwicklung");

        var seit = await Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT StufeSeit FROM dbo.BoardRecht WHERE BoardId = {board.Id} AND BenutzerId = {welt.Mi.Id};");
        Assert.That(seit, Is.EqualTo(spaeter));
    }

    private static async Task SpieleEinBisVorStufeSeitAsync(string verbindung)
    {
        var vorher = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieMigrationStufeSeit = migration.Name.EndsWith(MigrationStufeSeit, StringComparison.Ordinal);
            if (istDieMigrationStufeSeit)
            {
                break;
            }

            vorher.Add(migration);
        }

        await new MigrationenEinspielen(new KanbanE.BL.Migrationen.Migrationen(vorher)).EinspielenAsync(verbindung, DateTimeOffset.Now);
        Assert.That(await Datenbank.ZaehleAsync(verbindung,
            "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.BoardRecht') AND name = N'StufeSeit'"), Is.Zero, "Stand vor der Migration");
    }
}

using KanbanE.BL.Abfragen;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardarchivierungIntegrationTests
{
    [Test]
    public async Task Wenn_eine_Archivierung_wiederholt_wird_dann_bleiben_Zeit_und_Historie_unveraendert()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        var beobachter = new AufzeichnenderVerteiler(welt.Verbindung);
        var archiv = new Boardarchivierung(welt.Verbindung, welt.Uhr, beobachter);
        var archivierungszeit = welt.Uhr.Jetzt.AddMinutes(1);
        welt.Uhr.Jetzt = archivierungszeit;

        Assert.That(await archiv.ArchiviereAsync(welt.Mi, board.Slug, default), Is.TypeOf<Boardarchivergebnis.Archiviert>());
        welt.Uhr.Jetzt = welt.Uhr.Jetzt.AddMinutes(1);
        var wiederholt = await archiv.ArchiviereAsync(welt.Mi, board.Slug, default);
        Assert.That(wiederholt, Is.EqualTo(new Boardarchivergebnis.Unveraendert(board.Slug, board.Titel, archivierungszeit)));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT ArchiviertAm FROM dbo.Board;"), Is.EqualTo(archivierungszeit));

        Assert.That(await archiv.HoleZurueckAsync(welt.Mi, board.Slug, default), Is.TypeOf<Boardarchivergebnis.Zurueckgeholt>());
        Assert.That(await archiv.HoleZurueckAsync(welt.Mi, board.Slug, default),
            Is.EqualTo(new Boardarchivergebnis.Unveraendert(board.Slug, board.Titel, null)));

        Assert.That(beobachter.Gemeldet.Select(meldung => meldung.Art), Is.EqualTo(new[] { "board.archiviert" }));
        Assert.That(beobachter.Gemeldet.Single().Zeitpunkt, Is.EqualTo(archivierungszeit));
        var historie = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(Art, '|') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE Art IN ('board.archiviert', 'board.zurueckgeholt')
               AND AlterWert IS NULL
               AND NeuerWert IS NULL;
            """);
        Assert.That(historie, Is.EqualTo("board.archiviert|board.zurueckgeholt"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art IN ('board.archiviert', 'board.zurueckgeholt');"), Is.EqualTo(2));
    }

    [TestCase(21, null, 20, 1)]
    [TestCase(101, "101", 100, 1)]
    public async Task Wenn_der_Superadmin_das_Archiv_blaettert_dann_ist_die_Seitengroesse_begrenzt_und_Zeilen_ueberlappen_nicht(
        int anzahl, string? seitengroesse, int erste, int zweite)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await LegeArchiviertenBestandAnAsync(welt, anzahl);
        var archiv = new ArchivierteBoardsLesen(welt.Verbindung);
        var groesse = new Abfragewert(seitengroesse, false);

        var seiteEins = await archiv.AusfuehrenAsync(welt.Superadmin, new Abfragewert("1", false), groesse, default);
        var seiteZwei = await archiv.AusfuehrenAsync(welt.Superadmin, new Abfragewert("2", false), groesse, default);

        Assert.That(seiteEins, Is.Not.Null);
        Assert.That(seiteZwei, Is.Not.Null);
        ArchiviertesBoard[] ersterTeil = [.. seiteEins!];
        ArchiviertesBoard[] rest = [.. seiteZwei!];
        Assert.That(ersterTeil, Has.Length.EqualTo(erste));
        Assert.That(rest, Has.Length.EqualTo(zweite));
        Assert.That(seiteEins!.HatWeitere, Is.True);
        Assert.That(seiteZwei!.HatWeitere, Is.False);
        Assert.That(ersterTeil.Select(board => board.Slug), Does.Not.Contain(rest.Single().Slug));
    }

    private static Task LegeArchiviertenBestandAnAsync(Boardwelt welt, int anzahl) => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
        INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
             SELECT TOP ({anzahl}) 'eigen', CONCAT('archivprobe-', ROW_NUMBER() OVER (ORDER BY n.object_id)), 0
               FROM sys.all_objects n;

        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                               GeaendertAm, GeaendertVonBenutzerId, ArchiviertAm, ArchiviertVonBenutzerId)
             SELECT k.Kennung, k.Kennung, k.Id, SYSDATETIMEOFFSET(), {welt.Mi.Id},
                    SYSDATETIMEOFFSET(), {welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Mi.Id}
               FROM dbo.Nummernkreis k;
        """);

    private sealed class AufzeichnenderVerteiler(string verbindung) : IEreignisverteiler
    {
        public List<GeschriebenesEreignis> Gemeldet { get; } = [];

        public async Task MeldenAsync(GeschriebenesEreignis ereignis)
        {
            Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.archiviert';"), Is.EqualTo(1));
            Gemeldet.Add(ereignis);
        }
    }
}

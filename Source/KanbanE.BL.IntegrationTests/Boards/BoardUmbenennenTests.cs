using KanbanE.BL.Boards.Umbenennen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardUmbenennenTests
{
    [Test]
    public async Task Wenn_Mi_speichert_dann_ist_die_Historie_beim_Weckruf_schon_lesbar()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        await welt.MiLegtAnAsync("Personal");
        var identitaeten = await BoardidentitaetenAsync(welt.Verbindung);
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var umbenennen = new BoardUmbenennen(welt.Verbindung, welt.Uhr, verteiler);
        const string titel = "Bau \"\\</script>";
        welt.Uhr.Jetzt = welt.Uhr.Jetzt.AddMinutes(1);

        var ergebnis = await umbenennen.AusfuehrenAsync(welt.Mi, "entwicklung", $" {titel} ");

        Assert.That(ergebnis, Is.TypeOf<Umbenennergebnis.Umbenannt>());
        Assert.That(verteiler.Gemeldet, Has.Count.EqualTo(1));
        Assert.That(verteiler.Gemeldet[0].Zeitpunkt, Is.EqualTo(welt.Uhr.Jetzt));
        Assert.That(verteiler.Gemeldet[0].Art, Is.EqualTo("board.umbenannt"));
        Assert.That(await HistorieAsync(welt.Verbindung), Is.EqualTo($"Entwicklung|{titel}|{welt.Mi.Id}|{welt.Mi.EigenePersonId}"));
        Assert.That(await BoardidentitaetenAsync(welt.Verbindung), Is.EqualTo(identitaeten));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Titel FROM dbo.Board WHERE Slug = 'personal';"), Is.EqualTo("Personal"));

        welt.Uhr.Jetzt = welt.Uhr.Jetzt.AddMinutes(1);
        var unveraendert = await umbenennen.AusfuehrenAsync(welt.Mi, "entwicklung", $"{titel} ");
        Assert.That(unveraendert, Is.TypeOf<Umbenennergebnis.Unveraendert>());
        Assert.That(verteiler.Gemeldet, Has.Count.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.umbenannt';"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, """
            SELECT COUNT(*)
              FROM dbo.Board b
              JOIN dbo.BoardEreignis e ON e.BoardId = b.Id
             WHERE e.Art = 'board.umbenannt'
               AND b.GeaendertAm = e.Zeitpunkt;
            """), Is.EqualTo(1));
        var neueSchreibweise = await umbenennen.AusfuehrenAsync(welt.Mi, "entwicklung", titel.ToLowerInvariant());
        Assert.That(neueSchreibweise, Is.TypeOf<Umbenennergebnis.Umbenannt>());
        Assert.That(verteiler.Gemeldet, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Wenn_Historienwerte_mit_Sonderzeichen_gespeichert_werden_dann_liest_der_Parser_sie_unveraendert()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var sql = new SqlZugriff();
        var ereignisse = new EreignisRepository();
        const string titel = "Bau \"\\</script>\u2028b";

        Task<GeschriebenesEreignis> SpeichereAsync(SqlTransaktion tx, CancellationToken ct) =>
            ereignisse.BoardUmbenanntAnhaengenAsync(tx, board.Id, welt.Mi, board.Titel, titel, welt.Uhr.Jetzt, ct);

        Assert.ThrowsAsync<InvalidOperationException>(async () => await sql.MitVerbindungAsync(welt.Verbindung,
            verbindung => verbindung.InTransaktionAsync<GeschriebenesEreignis>(async tx =>
            {
                await SpeichereAsync(tx, default);
                throw new InvalidOperationException("Rollback");
            }, default), default));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.umbenannt';"), Is.Zero);

        await sql.MitVerbindungAsync(welt.Verbindung,
            verbindung => verbindung.InTransaktionAsync(tx => SpeichereAsync(tx, default), default), default);

        Assert.That(await HistorieAsync(welt.Verbindung), Is.EqualTo($"Entwicklung|{titel}|{welt.Mi.Id}|{welt.Mi.EigenePersonId}"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Zugriff_zwischen_Vorpruefung_und_Sperre_verloren_geht_dann_aendert_sich_nichts(bool geloescht)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var umbenennen = new BoardUmbenennen(welt.Verbindung, welt.Uhr, verteiler, vorSperre: async _ =>
        {
            if (geloescht)
            {
                await Datenbank.FuehreAusAsync(welt.Verbindung, """
                    UPDATE dbo.Board
                       SET GeloeschtAm = SYSDATETIMEOFFSET()
                     WHERE Slug = 'entwicklung';
                    """);
            }
            else
            {
                await Datenbank.FuehreAusAsync(welt.Verbindung, """
                    UPDATE dbo.BoardRecht
                       SET Stufe = 2;
                    """);
            }
        });

        var ergebnis = await umbenennen.AusfuehrenAsync(welt.Mi, "entwicklung", "Bau");

        if (geloescht)
        {
            Assert.That(ergebnis, Is.TypeOf<Umbenennergebnis.BoardUnbekannt>());
        }
        else
        {
            Assert.That(ergebnis, Is.TypeOf<Umbenennergebnis.KeinRecht>());
        }
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Titel FROM dbo.Board;"), Is.EqualTo("Entwicklung"));
        Assert.That(verteiler.Gemeldet, Is.Empty);
    }

    [Test]
    public async Task Wenn_zwei_Schreiber_ueberlappen_dann_kann_der_Leser_weiterlesen_und_die_Historie_ist_eine_Kette()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ersteSperre = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var zweiterBeginn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var erster = new BoardUmbenennen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(),
            nachSperre: async ct =>
            {
                ersteSperre.SetResult();
                await freigabe.Task.WaitAsync(ct);
            });
        var zweiter = new BoardUmbenennen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(),
            vorSperre: _ => { zweiterBeginn.SetResult(); return Task.CompletedTask; });

        var ersterZug = erster.AusfuehrenAsync(welt.Mi, "entwicklung", "A", frist.Token);
        await ersteSperre.Task.WaitAsync(frist.Token);
        var zweiterZug = zweiter.AusfuehrenAsync(welt.Superadmin, "entwicklung", "B", frist.Token);
        try
        {
            await zweiterBeginn.Task.WaitAsync(frist.Token);
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiterZug), Is.True);
            var titel = await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Titel FROM dbo.Board;").WaitAsync(frist.Token);
            Assert.That(titel, Is.EqualTo("Entwicklung"));
            Assert.That(zweiterZug.IsCompleted, Is.False);
        }
        finally
        {
            freigabe.SetResult();
            await Task.WhenAll(ersterZug, zweiterZug);
        }

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Titel FROM dbo.Board;"), Is.EqualTo("B"));
        Assert.That(await HistorieAsync(welt.Verbindung), Is.EqualTo($"Entwicklung|A|{welt.Mi.Id}|{welt.Mi.EigenePersonId};A|B|{welt.Superadmin.Id}|{welt.Superadmin.EigenePersonId}"));
    }

    private static Task<object?> HistorieAsync(string verbindung) =>
        Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(JSON_VALUE(AlterWert, '$.titel'), '|', JSON_VALUE(NeuerWert, '$.titel'), '|', BenutzerId, '|', PersonId), ';')
                   WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE Art = 'board.umbenannt';
            """);

    private static Task<object?> BoardidentitaetenAsync(string verbindung) =>
        Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(b.Slug, '|', b.StandardNummernkreisId, '|', k.Kennung, '|', b.AngelegtAm), ';')
                   WITHIN GROUP (ORDER BY b.Id)
              FROM dbo.Board b
              JOIN dbo.Nummernkreis k ON k.Id = b.StandardNummernkreisId;
            """);

    private sealed class AufzeichnenderVerteiler(string verbindung) : IEreignisverteiler
    {
        public List<GeschriebenesEreignis> Gemeldet { get; } = [];

        public async Task MeldenAsync(GeschriebenesEreignis ereignis)
        {
            Assert.That(await HistorieAsync(verbindung), Is.Not.Empty);
            Gemeldet.Add(ereignis);
        }
    }
}

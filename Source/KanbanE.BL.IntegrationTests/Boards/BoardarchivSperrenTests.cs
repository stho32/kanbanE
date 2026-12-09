using KanbanE.BL.Aufgaben;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardarchivSperrenTests
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_eine_Aufgabe_ihren_Anlageort_haelt_dann_kann_das_Board_erst_danach_archiviert_werden(bool spalteAusgewaehlt)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        await welt.GewaehreAsync(board, welt.Jb, (byte)Boardstufe.Bearbeiten);
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var ortGehalten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gibOrtFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var verteiler = new LeererEreignisverteiler();
        var aufgaben = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, verteiler, Guid.NewGuid)
        {
            NachDerAufloesung = async () =>
            {
                ortGehalten.SetResult();
                await gibOrtFrei.Task.WaitAsync(frist.Token);
            }
        };
        int? spalte = null;
        if (spalteAusgewaehlt)
        {
            spalte = Boardwelt.Spalte(board, "Zu erledigen").Id;
        }

        var anfrage = new Aufgabenanfrage("Aufgabe vor dem Archivieren", board.Slug, [], spalte);
        var angelegt = aufgaben.AusfuehrenAsync(welt.Jb, anfrage, frist.Token);
        await ortGehalten.Task.WaitAsync(frist.Token);
        var archiv = new Boardarchivierung(welt.Verbindung, welt.Uhr, verteiler);
        var archiviert = archiv.ArchiviereAsync(welt.Mi, board.Slug, frist.Token);
        bool wartete;
        try
        {
            wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, archiviert);
        }
        finally
        {
            gibOrtFrei.TrySetResult();
        }

        Assert.That(await angelegt, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        Assert.That(await archiviert, Is.TypeOf<Boardarchivergebnis.Archiviert>());
        Assert.That(wartete, Is.True, "Archivieren muss auf den vom Anlegen gehaltenen Anlageort warten.");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Platz;"), Is.EqualTo(1));
        var ereignisse = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT MAX(a.Nr) - MAX(b.Nr)
              FROM dbo.AufgabeEreignis a
             CROSS JOIN dbo.BoardEreignis b
             WHERE a.Art = 'aufgabe.angelegt'
               AND b.Art = 'board.archiviert';
            """);
        Assert.That(ereignisse, Is.LessThan(0));
    }

    [Test]
    public async Task Wenn_der_Archivstand_zuerst_geschrieben_wird_dann_wird_die_laufende_Kartenanlage_abgewiesen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        await welt.GewaehreAsync(board, welt.Jb, (byte)Boardstufe.Bearbeiten);
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var archivGehalten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gibArchivFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sql = new SqlZugriff();
        var boards = new BoardRepository();
        var markiert = sql.MitVerbindungAsync(welt.Verbindung, db => db.InTransaktionAsync(async tx =>
        {
            Assert.That(await boards.SperreFuerArchivierungAsync(tx, board.Slug, frist.Token), Is.Not.Null);
            await boards.ArchivierungSetzenAsync(tx, board.Id, welt.Mi.Id, welt.Uhr.Jetzt, frist.Token);
            archivGehalten.SetResult();
            await gibArchivFrei.Task.WaitAsync(frist.Token);
            return true;
        }, frist.Token), frist.Token);

        await archivGehalten.Task.WaitAsync(frist.Token);
        var aufgaben = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid);
        var anfrage = new Aufgabenanfrage("Aufgabe nach dem Archivieren", board.Slug, [], null);
        var angelegt = aufgaben.AusfuehrenAsync(welt.Jb, anfrage, frist.Token);
        bool wartete;
        try
        {
            wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, angelegt);
        }
        finally
        {
            gibArchivFrei.TrySetResult();
        }

        Assert.That(await markiert, Is.True);
        Assert.That(await angelegt, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>());
        Assert.That(wartete, Is.True, "Anlegen muss vor der Bindung des Anlageorts auf den Archivstand warten.");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Platz;"), Is.Zero);
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Letzte FROM dbo.Nummernkreis;"), Is.EqualTo(0L));
    }

    [TestCase(false, typeof(Boardarchivergebnis.KeinRecht))]
    [TestCase(true, typeof(Boardarchivergebnis.BoardUnbekannt))]
    public async Task Wenn_Mira_vor_der_Boardsperre_ihr_Recht_verliert_dann_zaehlt_der_neue_Stand(bool istArchiviert, Type erwartet)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        var archiv = new Boardarchivierung(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        if (istArchiviert)
        {
            Assert.That(await archiv.ArchiviereAsync(welt.Mi, board.Slug, frist.Token), Is.TypeOf<Boardarchivergebnis.Archiviert>());
        }

        var sql = new SqlZugriff();
        var boards = new BoardRepository();
        var rechte = new RechteRepository(welt.Verbindung);
        var haeltBoard = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gibBoardFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entzug = sql.MitVerbindungAsync(welt.Verbindung, db => db.InTransaktionAsync(async tx =>
        {
            Assert.That(await boards.SperreFuerArchivierungAsync(tx, board.Slug, frist.Token), Is.Not.Null);
            await rechte.AendereAsync(tx, board.Id, welt.Mi.Id, Boardstufe.Bearbeiten, welt.Uhr.Jetzt, frist.Token);
            haeltBoard.SetResult();
            await gibBoardFrei.Task.WaitAsync(frist.Token);
            return true;
        }, frist.Token), frist.Token);

        await haeltBoard.Task.WaitAsync(frist.Token);
        Task<Boardarchivergebnis> aenderung;
        if (istArchiviert)
        {
            aenderung = archiv.HoleZurueckAsync(welt.Mi, board.Slug, frist.Token);
        }
        else
        {
            aenderung = archiv.ArchiviereAsync(welt.Mi, board.Slug, frist.Token);
        }
        bool wartete;
        try
        {
            wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, aenderung);
        }
        finally
        {
            gibBoardFrei.TrySetResult();
        }

        Assert.That(await entzug, Is.True);
        Assert.That(await aenderung, Is.TypeOf(erwartet));
        Assert.That(wartete, Is.True);
        var archivierte = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Board WHERE ArchiviertAm IS NOT NULL;");
        Assert.That(archivierte > 0, Is.EqualTo(istArchiviert));
    }

    [Test]
    public async Task Wenn_Archivieren_und_Zurueckholen_auf_dieselbe_Zeile_warten_dann_gewinnt_die_letzte_Aenderung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        var archiv = new Boardarchivierung(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var sql = new SqlZugriff();
        var gesperrt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var danachFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var halter = sql.MitVerbindungAsync(welt.Verbindung, db => db.InTransaktionAsync(async tx =>
        {
            var boards = new BoardRepository();
            Assert.That(await boards.SperreFuerArchivierungAsync(tx, board.Slug, frist.Token), Is.Not.Null);
            gesperrt.SetResult();
            await danachFrei.Task.WaitAsync(frist.Token);
            return true;
        }, frist.Token), frist.Token);

        await gesperrt.Task.WaitAsync(frist.Token);
        var archiviert = archiv.ArchiviereAsync(welt.Mi, board.Slug, frist.Token);
        Task<Boardarchivergebnis> zurueckgeholt;
        try
        {
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, archiviert), Is.True);
            zurueckgeholt = archiv.HoleZurueckAsync(welt.Superadmin, board.Slug, frist.Token);
            await WarteAufBeideArchivschreiberAsync(welt.Verbindung, frist.Token);
        }
        finally
        {
            danachFrei.TrySetResult();
        }

        Assert.That(await halter, Is.True);
        Assert.That(await archiviert, Is.TypeOf<Boardarchivergebnis.Archiviert>());
        Assert.That(await zurueckgeholt, Is.TypeOf<Boardarchivergebnis.Zurueckgeholt>());
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Board WHERE ArchiviertAm IS NULL;"), Is.EqualTo(1));
        var historie = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(Art, ':', BenutzerId), '|') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE Art IN ('board.archiviert', 'board.zurueckgeholt');
            """);
        Assert.That(historie, Is.EqualTo($"board.archiviert:{welt.Mi.Id}|board.zurueckgeholt:{welt.Superadmin.Id}"));
    }

    private static async Task WarteAufBeideArchivschreiberAsync(string verbindung, CancellationToken ct)
    {
        const string abfrage = """
            SELECT COUNT(*)
              FROM sys.dm_exec_requests
             WHERE database_id = DB_ID()
               AND blocking_session_id <> 0
               AND wait_type LIKE 'LCK[_]M[_]%';
            """;
        while (await Datenbank.ZaehleAsync(verbindung, abfrage) < 2)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), ct);
        }
    }
}

using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards.Nummernkreiszuordnung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boardkopie;

[TestFixture]
public sealed class BoardkopiesperreTests
{
    [TestCase("entziehen", typeof(Kopierergebnis.VorlageUnbekannt))]
    [TestCase("herabstufen", typeof(Kopierergebnis.RechtFehlt))]
    [TestCase("loeschen", typeof(Kopierergebnis.VorlageUnbekannt))]
    public async Task Wenn_sich_die_Vorlage_vor_Erwerb_der_Sperre_aendert_dann_zaehlt_der_neue_Stand(string zug, Type ausgang)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        var quelle = new SqlZugriff();
        var rechte = new RechteRepository(welt.Verbindung);
        var interactor = new BoardDuplizieren(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var haeltSperre = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gibFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aenderung = quelle.MitVerbindungAsync(welt.Verbindung, db => db.InTransaktionAsync(async tx =>
        {
            Assert.That(await rechte.SperreBoardAsync(tx, vorlage.Id, default), Is.True);
            haeltSperre.SetResult();
            await gibFrei.Task.WaitAsync(TimeSpan.FromSeconds(15));
            return await AendereVorlageAsync(tx, zug, vorlage.Id, welt.Mi.Id);
        }, default), default);

        await haeltSperre.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var kopie = interactor.AusfuehrenAsync(welt.Mi, vorlage.Slug, "Projekt Alpha");
        bool wartete;
        try
        {
            wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, kopie);
        }
        finally
        {
            gibFrei.TrySetResult();
        }

        Assert.That(await aenderung, Is.EqualTo(1));
        Assert.That(await kopie, Is.TypeOf(ausgang));
        Assert.That(wartete, Is.True, "Duplizieren muss auf die Vorlagenzeile warten.");
        var kreise = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Nummernkreis;");
        Assert.That(kreise, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Kopie_die_Vorlage_haelt_dann_wartet_die_Kreiszuordnung_aber_nicht_der_Leser()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('global', 'TEAM', 0);
            INSERT INTO dbo.BoardInfo (BoardId, Text, Version, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ({vorlage.Id}, N'Regeln', 1, SYSDATETIMEOFFSET(), {welt.Mi.Id});
            """);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.TR_BoardkopieProbe ON dbo.BoardInfo AFTER INSERT
            AS
            BEGIN
                SET NOCOUNT ON;
                DECLARE @Ergebnis INT;
                EXEC @Ergebnis = sys.sp_getapplock @Resource = N'BoardkopieProbe', @LockMode = N'Shared', @LockTimeout = 15000;
                IF @Ergebnis < 0
                    THROW 51000, 'Der Kopierhalt wurde nicht freigegeben.', 1;
            END;
            """);
        var kopieren = new BoardDuplizieren(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var umstellen = new BoardNummernkreisSetzen(welt.Verbindung, welt.Uhr);
        await using var halteverbindung = new SqlConnection(welt.Verbindung);
        await halteverbindung.OpenAsync();
        await using var haltebefehl = halteverbindung.CreateCommand();
        haltebefehl.CommandText = """
            DECLARE @Ergebnis INT;
            EXEC @Ergebnis = sys.sp_getapplock @Resource = N'BoardkopieProbe', @LockMode = N'Exclusive', @LockOwner = N'Session';
            SELECT @Ergebnis;
            """;
        Assert.That(await haltebefehl.ExecuteScalarAsync(), Is.EqualTo(0));

        var kopie = kopieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, "Projekt Alpha");
        Task<Nummernkreiszuordnung>? zuordnung = null;
        try
        {
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, kopie), Is.True, "Die Kopie wartet im Info-Schritt.");
            zuordnung = umstellen.AusfuehrenAsync(welt.Superadmin, vorlage.Slug, "TEAM");
            await WarteAufZweiGesperrteAnfragenAsync(welt.Verbindung);
            var rechte = new RechteRepository(welt.Verbindung);
            var lesung = rechte.FindeSichtbaresAsync(welt.Mi, vorlage.Slug, default);
            var sicht = await lesung.WaitAsync(TimeSpan.FromSeconds(4));
            Assert.That(sicht!.Nummernkreis.Kennung, Is.EqualTo(vorlage.Slug));
            Assert.That(zuordnung.IsCompleted, Is.False);
        }
        finally
        {
            haltebefehl.CommandText = """
                EXEC sys.sp_releaseapplock @Resource = N'BoardkopieProbe', @LockOwner = N'Session';
                """;
            await haltebefehl.ExecuteNonQueryAsync();
        }

        var ausgang = await kopie;
        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        var angelegt = ((Kopierergebnis.Dupliziert)ausgang).Board;
        Assert.That(angelegt.Nummernkreis.Kennung, Is.EqualTo("projekt-alpha"));
        Assert.That((await zuordnung!).Ausgang, Is.EqualTo(Kreiszuordnungsausgang.Gesetzt));
    }

    [Test]
    public async Task Wenn_dupliziert_und_Recht_auf_mehreren_Boards_entzogen_wird_dann_bleibt_keine_halbe_Kopie()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        var andereVorlage = await welt.MiLegtAnAsync("Zweite Vorlage");
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var opfer = 0;
        for (var lauf = 0; lauf < 50; lauf++)
        {
            await welt.GewaehreAsync(vorlage, welt.Jb, 1);
            await welt.GewaehreAsync(andereVorlage, welt.Jb, 1);
            var titel = $"Kopie {lauf}";
            var sperre = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var kopieren = NachStartAsync(sperre.Task, () => duplizieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, titel));
            var entziehen = NachStartAsync(sperre.Task, () => EntzieheRechteAsync(welt));
            sperre.SetResult();

            var ausgang = await BeobachteKopieAsync(kopieren);
            await entziehen;

            if (ausgang is Kopierergebnis.Dupliziert dupliziert)
            {
                var boardId = dupliziert.Board.Id;
                var spalten = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE BoardId = {boardId};");
                var rechte = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BoardId = {boardId};");
                var ereignisse = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardEreignis WHERE BoardId = {boardId};");
                Assert.That(new[] { spalten, rechte, ereignisse }, Is.EqualTo(new[] { 3, 1, 1 }));
            }
            else
            {
                opfer++;
                var kreise = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Nummernkreis WHERE Kennung = 'kopie-{lauf}';");
                Assert.That(kreise, Is.Zero, "Kein Nummernkreis aus einem zurückgerollten SQL-1205-Versuch.");
            }
        }

        var boards = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Board;");
        Assert.That(boards, Is.EqualTo(52 - opfer));
        TestContext.Out.WriteLine($"50 Paare, SQL-1205-Opfer der Kopie: {opfer}");
    }

    private static Task<int> AendereVorlageAsync(SqlTransaktion tx, string zug, int boardId, int benutzerId)
    {
        var sql = zug switch
        {
            "entziehen" => "DELETE FROM dbo.BoardRecht WHERE BoardId = @BoardId AND BenutzerId = @BenutzerId;",
            "herabstufen" => "UPDATE dbo.BoardRecht SET Stufe = 1 WHERE BoardId = @BoardId AND BenutzerId = @BenutzerId;",
            "loeschen" => "UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = @BoardId;",
            _ => throw new ArgumentOutOfRangeException(nameof(zug))
        };
        return tx.FuehreAusAsync(sql, [new("@BoardId", boardId), new("@BenutzerId", benutzerId)], default);
    }

    private static async Task WarteAufZweiGesperrteAnfragenAsync(string verbindung)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        while (!frist.IsCancellationRequested)
        {
            var anzahl = await Datenbank.ZaehleAsync(verbindung, """
                SELECT COUNT(*)
                  FROM sys.dm_exec_requests
                 WHERE database_id = DB_ID()
                   AND blocking_session_id <> 0;
                """);
            var wartenBeide = anzahl == 2;
            if (wartenBeide)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }

        Assert.Fail("Die Kopie und die Kreiszuordnung warteten nicht gleichzeitig.");
    }

    private static Task<Rechteentzug> EntzieheRechteAsync(Boardwelt welt)
    {
        var verbindung = welt.Verbindung;
        var benutzer = new BenutzeranzeigeRepository(verbindung);
        var entziehen = new AlleRechteEntziehen();
        return new SqlZugriff().MitVerbindungAsync(verbindung, db => db.InTransaktionAsync(async tx =>
        {
            Assert.That(await benutzer.SperreAktivenAsync(tx, welt.Jb.Id, default), Is.True);
            return await entziehen.EntziehenAsync(tx, welt.Jb.Id, welt.Superadmin, Boardwelt.Zehn, default);
        }, default), default);
    }

    private static async Task<T> NachStartAsync<T>(Task start, Func<Task<T>> schritt)
    {
        await start;
        return await schritt();
    }

    private static async Task<Kopierergebnis?> BeobachteKopieAsync(Task<Kopierergebnis> kopie)
    {
        try
        {
            var ausgang = await kopie;
            Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
            return ausgang;
        }
        catch (SqlException fehler) when (fehler.Number == 1205)
        {
            return null;
        }
    }
}

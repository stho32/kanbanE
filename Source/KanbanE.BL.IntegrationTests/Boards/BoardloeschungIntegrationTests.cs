using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Loeschung;
using KanbanE.BL.Boards.Nummernkreiszuordnung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardloeschungIntegrationTests
{
    [Test]
    public async Task Wenn_nur_archivierte_und_geloeschte_Nachbarboards_bleiben_dann_zaehlen_nur_nicht_geloeschte_Plaetze()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var ziel = await welt.MiLegtAnAsync("Altsystem");
        var archiv = await welt.MiLegtAnAsync("Archiv");
        var uralt = await welt.MiLegtAnAsync("Uralt");
        var leer = await welt.MiLegtAnAsync("Leer");
        var erste = Guid.NewGuid();
        var zweite = Guid.NewGuid();
        const string spalte = "Zu erledigen";
        await welt.PlatziereAsync(ziel, spalte, 1024, erste);
        await welt.PlatziereAsync(ziel, spalte, 2048, zweite);
        await welt.PlatziereAsync(archiv, spalte, 1024, erste);
        await welt.PlatziereAsync(uralt, spalte, 1024, zweite);
        var keinVerteiler = new LeererEreignisverteiler();
        var loeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, keinVerteiler);
        var archivieren = new Boardarchivierung(welt.Verbindung, welt.Uhr, keinVerteiler);
        Assert.That(await loeschen.AusfuehrenAsync(welt.Mi, uralt.Slug, default), Is.TypeOf<Boardloeschergebnis.Geloescht>());
        Assert.That(await archivieren.ArchiviereAsync(welt.Mi, archiv.Slug, default), Is.TypeOf<Boardarchivergebnis.Archiviert>());
        var plaetzeVorher = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Platz;");

        var folgen = new LoeschfolgenLesen(welt.Verbindung);
        Assert.That(await folgen.AusfuehrenAsync(welt.Mi, leer.Slug, default),
            Is.EqualTo(new Boardloeschergebnis.FolgenGelesen(new Loeschfolgen(0, 0))));
        Assert.That(await folgen.AusfuehrenAsync(welt.Mi, ziel.Slug, default),
            Is.EqualTo(new Boardloeschergebnis.FolgenGelesen(new Loeschfolgen(2, 1))));
        Assert.That(await loeschen.AusfuehrenAsync(welt.Mi, ziel.Slug, default),
            Is.EqualTo(new Boardloeschergebnis.Geloescht(ziel.Id, ziel.Slug, ziel.Titel, new Loeschfolgen(2, 1))));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Platz;"), Is.EqualTo(plaetzeVorher));
    }

    [Test]
    public async Task Wenn_ein_archiviertes_Board_geloescht_wird_dann_bleiben_Archivvermerk_und_Historie_und_der_Weckruf_folgt_dem_Commit()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        var archivieren = new Boardarchivierung(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var archiviertAm = welt.Uhr.Jetzt.AddMinutes(1);
        welt.Uhr.Jetzt = archiviertAm;
        Assert.That(await archivieren.ArchiviereAsync(welt.Mi, board.Slug, default), Is.TypeOf<Boardarchivergebnis.Archiviert>());
        welt.Uhr.Jetzt = archiviertAm.AddMinutes(1);
        var verteiler = new Loeschbeobachter(welt.Verbindung);
        var loeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, verteiler);

        Assert.That(await loeschen.AusfuehrenAsync(welt.Superadmin, board.Slug, default), Is.TypeOf<Boardloeschergebnis.Geloescht>());
        Assert.That(await loeschen.AusfuehrenAsync(welt.Mi, board.Slug, default), Is.TypeOf<Boardloeschergebnis.BoardUnbekannt>());

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT ArchiviertAm FROM dbo.Board;"), Is.EqualTo(archiviertAm));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT ArchiviertVonBenutzerId FROM dbo.Board;"), Is.EqualTo(welt.Mi.Id));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT GeaendertAm FROM dbo.Board;"), Is.EqualTo(welt.Uhr.Jetzt));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT GeaendertVonBenutzerId FROM dbo.Board;"), Is.EqualTo(welt.Superadmin.Id));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT CONCAT(AlterWert, N'|', NeuerWert)
              FROM dbo.BoardEreignis
             WHERE Art = 'board.geloescht';
            """), Is.EqualTo("""{"slug":"altsystem","titel":"Altsystem","archiviert":true}|{"karten":0,"nurHier":0}"""));
        Assert.That(verteiler.Gemeldet.Select(eintrag => (eintrag.Art, eintrag.Zeitpunkt)),
            Is.EqualTo(new[] { ("board.geloescht", welt.Uhr.Jetzt) }));
    }

    [Test]
    public async Task Wenn_ein_Key_den_Interactor_erreicht_dann_wird_keine_Datenbank_geoeffnet()
    {
        var key = new AngemeldeterBenutzer(1, "mi", "mi", true, "probe", false, null, Zugangsart.Key);
        var verteiler = new LeererEreignisverteiler();
        const string ungueltigeVerbindung = "keine Verbindungszeichenfolge";

        var loeschen = new BoardLoeschen(ungueltigeVerbindung, TimeProvider.System, verteiler);
        var folgen = new LoeschfolgenLesen(ungueltigeVerbindung);

        Assert.That(await loeschen.AusfuehrenAsync(key, "altsystem", default), Is.TypeOf<Boardloeschergebnis.SitzungErforderlich>());
        Assert.That(await folgen.AusfuehrenAsync(key, "altsystem", default), Is.TypeOf<Boardloeschergebnis.SitzungErforderlich>());
    }

    [Test]
    public async Task Wenn_Mira_nach_ihrem_Board_geloescht_wird_dann_verwaist_nur_ihr_aktives_Board()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var altsystem = await welt.MiLegtAnAsync("Altsystem");
        var bau = await welt.MiLegtAnAsync("Bau");
        var verteiler = new LeererEreignisverteiler();
        var boardLoeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, verteiler);
        Assert.That(await boardLoeschen.AusfuehrenAsync(welt.Mi, altsystem.Slug, default),
            Is.TypeOf<Boardloeschergebnis.Geloescht>());
        var rechteVorher = await RechteDerMiraAsync(welt, altsystem.Id);
        Assert.That(rechteVorher, Is.EqualTo(1));
        var benutzerLoeschen = new BenutzerLoeschen(welt.Verbindung, welt.Uhr, verteiler, new Fehlversuchsbremse(welt.Uhr));

        var ergebnis = await benutzerLoeschen.LoescheAsync(welt.Superadmin, welt.Mi.Kuerzel, default);

        Assert.That(ergebnis, Is.TypeOf<Loeschergebnis.Geloescht>());
        var geloescht = (Loeschergebnis.Geloescht)ergebnis;
        var verwaist = new List<int>();
        foreach (var board in geloescht.VerwaisteBoards)
        {
            verwaist.Add(board.Id);
        }

        Assert.That(verwaist, Is.EqualTo(new[] { bau.Id }));
        Assert.That(await RechteDerMiraAsync(welt, altsystem.Id), Is.EqualTo(rechteVorher));
        Assert.That(await RechteDerMiraAsync(welt, bau.Id), Is.Zero);
        var protokoll = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT JSON_QUERY(NeuerWert, '$.verwaisteBoardIds')
              FROM dbo.BenutzerEreignis
             WHERE Art = 'benutzer.geloescht';
            """);
        Assert.That(protokoll, Is.EqualTo($"[{bau.Id}]"));
        var kreis = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT Kennung
              FROM dbo.Nummernkreis
             WHERE Kennung = 'altsystem';
            """);
        Assert.That(kreis, Is.EqualTo("altsystem"));
    }

    [Test]
    public async Task Wenn_ein_verwaistes_Board_geloescht_wird_dann_verschwindet_es_auch_aus_den_Verwaltungslisten()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var altsystem = await welt.MiLegtAnAsync("Altsystem");
        var bau = await welt.MiLegtAnAsync("Bau");
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('global', 'PROBE', 0);
            """);
        var zuordnung = new BoardNummernkreisSetzen(welt.Verbindung, welt.Uhr);
        foreach (var board in new[] { altsystem, bau })
        {
            var zugeordnet = await zuordnung.AusfuehrenAsync(welt.Superadmin, board.Slug, "PROBE");
            Assert.That(zugeordnet.Ausgang, Is.EqualTo(Kreiszuordnungsausgang.Gesetzt));
        }

        var verteiler = new LeererEreignisverteiler();
        var benutzerLoeschen = new BenutzerLoeschen(welt.Verbindung, welt.Uhr, verteiler, new Fehlversuchsbremse(welt.Uhr));
        Assert.That(await benutzerLoeschen.LoescheAsync(welt.Superadmin, welt.Mi.Kuerzel, default),
            Is.TypeOf<Loeschergebnis.Geloescht>());
        await PruefeVerwaltungslistenAsync(welt, ["altsystem", "bau"]);
        var boardLoeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, verteiler);

        Assert.That(await boardLoeschen.AusfuehrenAsync(welt.Superadmin, altsystem.Slug, default),
            Is.TypeOf<Boardloeschergebnis.Geloescht>());

        await PruefeVerwaltungslistenAsync(welt, ["bau"]);
    }

    private static async Task PruefeVerwaltungslistenAsync(Boardwelt welt, string[] adressen)
    {
        var verwaiste = new VerwaisteBoardsRepository(welt.Verbindung);
        var verwaisteBoards = await verwaiste.LiesAsync([welt.Mi.Id], default);
        var verwaisteAdressen = new List<string>();
        foreach (var board in verwaisteBoards.Von(welt.Mi.Id))
        {
            verwaisteAdressen.Add(board.Slug);
        }
        Assert.That(verwaisteAdressen, Is.EquivalentTo(adressen));

        var kreisliste = new NummernkreisListeLesen(welt.Verbindung);
        var liste = await kreisliste.AusfuehrenAsync(welt.Superadmin, 1);
        var kreis = liste.Kreise.Single(eintrag => eintrag.Praefix == "PROBE");
        Assert.That(kreis.BoardZahl, Is.EqualTo(adressen.Length));
        Assert.That(kreis.Boards.Select(board => board.Slug), Is.EquivalentTo(adressen));
    }

    [Test]
    public async Task Wenn_ein_aktives_Board_geloescht_wird_dann_aendert_nur_die_Boardzeile_sich_und_die_Ereignisse_tragen_die_Folgen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var altsystem = await welt.MiLegtAnAsync("Altsystem");
        var bau = await welt.MiLegtAnAsync("Bau");
        var erste = Guid.NewGuid();
        var gemeinsame = Guid.NewGuid();
        var dritte = Guid.NewGuid();
        await welt.PlatziereAsync(altsystem, "Zu erledigen", 1024, erste);
        await welt.PlatziereAsync(altsystem, "Zu erledigen", 2048, gemeinsame);
        await welt.PlatziereAsync(altsystem, "Zu erledigen", 3072, dritte);
        await welt.PlatziereAsync(bau, "Zu erledigen", 1024, gemeinsame);
        var tabellenVorher = await LiesKindtabellenAsync(welt);
        var boardVorher = await LiesBoardzeileOhneLoeschspurAsync(welt, altsystem.Id);
        var frueher = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis;");
        var aufgabenereignisseVorher = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis;");
        welt.Uhr.Jetzt = Boardwelt.Zehn.AddMinutes(7);
        var loeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        var ergebnis = await loeschen.AusfuehrenAsync(welt.Mi, altsystem.Slug, default);

        Assert.That(ergebnis, Is.EqualTo(new Boardloeschergebnis.Geloescht(altsystem.Id, altsystem.Slug, altsystem.Titel, new Loeschfolgen(3, 2))));
        Assert.That(await LiesKindtabellenAsync(welt), Is.EqualTo(tabellenVorher));
        Assert.That(await LiesBoardzeileOhneLoeschspurAsync(welt, altsystem.Id), Is.EqualTo(boardVorher));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT GeloeschtAm FROM dbo.Board WHERE Id = {altsystem.Id};"), Is.EqualTo(welt.Uhr.Jetzt));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT GeaendertAm FROM dbo.Board WHERE Id = {altsystem.Id};"), Is.EqualTo(welt.Uhr.Jetzt));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT GeaendertVonBenutzerId FROM dbo.Board WHERE Id = {altsystem.Id};"), Is.EqualTo(welt.Mi.Id));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis;"), Is.EqualTo(frueher + 1));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT CONCAT(BenutzerId, N'|', AlterWert, N'|', NeuerWert)
              FROM dbo.BoardEreignis
             WHERE Art = 'board.geloescht'
               AND BoardId = {altsystem.Id}
               AND Zeitpunkt = '{welt.Uhr.Jetzt:yyyy-MM-dd HH:mm:ss.fffffffzzz}';
            """), Is.EqualTo($$"""{{welt.Mi.Id}}|{"slug":"altsystem","titel":"Altsystem","archiviert":false}|{"karten":3,"nurHier":2}"""));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis;"), Is.EqualTo(aufgabenereignisseVorher + 3));
        foreach (var (aufgabe, verbleibend) in new[] { (erste, 0), (gemeinsame, 1), (dritte, 0) })
        {
            Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
                SELECT CONCAT(BoardId, N'|', NeuerWert)
                  FROM dbo.AufgabeEreignis
                 WHERE Art = 'aufgabe.board-entfernt'
                   AND AufgabeId = '{aufgabe}';
                """), Is.EqualTo($$"""{{altsystem.Id}}|{"verbleibend":{{verbleibend}}}"""), aufgabe.ToString());
        }
    }

    private static async Task<string> LiesKindtabellenAsync(Boardwelt welt) => (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
        SELECT CONCAT(
           (SELECT BoardId, SpalteId, Position, AufgabeId FROM dbo.Platz ORDER BY BoardId, SpalteId, Position FOR JSON PATH), '|',
           (SELECT BoardId, BenutzerId, Stufe, StufeSeit FROM dbo.BoardRecht ORDER BY BoardId, BenutzerId FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
           (SELECT Id, BoardId, Name, Position, EntferntAm FROM dbo.Spalte ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
           (SELECT BoardId, Text, Version FROM dbo.BoardInfo ORDER BY BoardId FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
           (SELECT BenutzerId, BoardId, ZuletztAm FROM dbo.BoardNutzung ORDER BY BenutzerId, BoardId FOR JSON PATH), '|',
           (SELECT Id, NummernkreisId, Nummer, Titel, Version FROM dbo.Aufgabe ORDER BY Id FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
           (SELECT Id, Art, Kennung, Letzte FROM dbo.Nummernkreis ORDER BY Id FOR JSON PATH));
        """))!;

    private static async Task<string> LiesBoardzeileOhneLoeschspurAsync(Boardwelt welt, int boardId) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT (SELECT Id, Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, ArchiviertAm, ArchiviertVonBenutzerId
                      FROM dbo.Board
                     WHERE Id = {boardId}
                       FOR JSON PATH, INCLUDE_NULL_VALUES);
            """))!;

    [Test]
    public async Task Wenn_das_Schreiben_der_Aufgabenereignisse_scheitert_dann_bleibt_das_Board_unveraendert_und_nichts_wird_geweckt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        await welt.PlatziereAsync(board, "Zu erledigen", 1024, Guid.NewGuid());
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            EXEC(N'CREATE TRIGGER dbo.TR_Loeschabbruch ON dbo.AufgabeEreignis AFTER INSERT
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE Art = ''aufgabe.board-entfernt'')
                    THROW 50001, N''Abbruch der Probe'', 1;
            END;');
            """);
        var verteiler = new Loeschbeobachter(welt.Verbindung);
        var loeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, verteiler);

        Assert.CatchAsync(async () => await loeschen.AusfuehrenAsync(welt.Mi, board.Slug, default));

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT GeloeschtAm FROM dbo.Board WHERE Slug = 'altsystem';"), Is.EqualTo(DBNull.Value));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.geloescht';"), Is.Zero);
        Assert.That(verteiler.Gemeldet, Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_Board_tausend_Plaetze_hat_dann_entstehen_alle_Aufgabenereignisse_in_einer_Anweisung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        const int platzanzahl = 1000;
        await welt.PlatziereVieleAsync(board, "Zu erledigen", platzanzahl);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TABLE dbo.Loeschprobe (Anzahl INT NOT NULL);

            EXEC(N'CREATE TRIGGER dbo.TR_Loeschprobe ON dbo.AufgabeEreignis AFTER INSERT
            AS
            BEGIN
                SET NOCOUNT ON;

                INSERT INTO dbo.Loeschprobe (Anzahl)
                     SELECT COUNT(*)
                       FROM inserted
                      WHERE Art = ''aufgabe.board-entfernt'';
            END;');
            """);
        var loeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        var ergebnis = await loeschen.AusfuehrenAsync(welt.Mi, board.Slug, default);

        Assert.That(ergebnis, Is.EqualTo(new Boardloeschergebnis.Geloescht(board.Id, board.Slug, board.Titel,
            new Loeschfolgen(platzanzahl, platzanzahl))));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Loeschprobe;"), Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Anzahl FROM dbo.Loeschprobe;"), Is.EqualTo(platzanzahl));
    }

    private static Task<int> RechteDerMiraAsync(Boardwelt welt, int boardId) => Datenbank.ZaehleAsync(welt.Verbindung, $"""
        SELECT COUNT(*)
          FROM dbo.BoardRecht
         WHERE BoardId = {boardId}
           AND BenutzerId = {welt.Mi.Id};
        """);

    [Test]
    public async Task Wenn_die_Kartenanlage_zuerst_die_Boardzeile_haelt_dann_zaehlt_das_Loeschen_die_neue_Karte_mit()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        await welt.GewaehreAsync(board, welt.Jb, (byte)Boardstufe.Bearbeiten);
        await LegeDreiAufgabenAnAsync(welt, board);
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
        var anfrage = new Aufgabenanfrage("Neue Karte", board.Slug, [], null);
        var angelegt = aufgaben.AusfuehrenAsync(welt.Jb, anfrage, frist.Token);
        await ortGehalten.Task.WaitAsync(frist.Token);
        var loeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, verteiler);
        var geloescht = loeschen.AusfuehrenAsync(welt.Mi, board.Slug, frist.Token);
        bool wartete;
        try
        {
            wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, geloescht);
        }
        finally
        {
            gibOrtFrei.TrySetResult();
        }

        Assert.That(await angelegt, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        Assert.That(await geloescht,
            Is.EqualTo(new Boardloeschergebnis.Geloescht(board.Id, board.Slug, board.Titel, new Loeschfolgen(4, 4))));
        Assert.That(wartete, Is.True);
    }

    [Test]
    public async Task Wenn_die_Loeschmarke_zuerst_geschrieben_wird_dann_entsteht_keine_Karte_und_keine_Nummer_wird_vergeben()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        await welt.GewaehreAsync(board, welt.Jb, (byte)Boardstufe.Bearbeiten);
        await LegeDreiAufgabenAnAsync(welt, board);
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var boardGehalten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gibBoardFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sql = new SqlZugriff();
        var boards = new BoardRepository();
        var markiert = sql.MitVerbindungAsync(welt.Verbindung, db => db.InTransaktionAsync(async tx =>
        {
            Assert.That(await boards.SperreFuerArchivierungAsync(tx, board.Slug, frist.Token), Is.Not.Null);
            await boards.LoeschungSetzenAsync(tx, board.Id, welt.Mi.Id, welt.Uhr.Jetzt, frist.Token);
            boardGehalten.SetResult();
            await gibBoardFrei.Task.WaitAsync(frist.Token);
            return true;
        }, frist.Token), frist.Token);

        await boardGehalten.Task.WaitAsync(frist.Token);
        var aufgaben = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid);
        var angelegt = aufgaben.AusfuehrenAsync(welt.Jb, new Aufgabenanfrage("Neue Karte", board.Slug, [], null), frist.Token);
        bool wartete;
        try
        {
            wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, angelegt);
        }
        finally
        {
            gibBoardFrei.TrySetResult();
        }

        Assert.That(await markiert, Is.True);
        Assert.That(await angelegt, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>());
        Assert.That(wartete, Is.True);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Platz;"), Is.EqualTo(3));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;"), Is.EqualTo(3));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Letzte FROM dbo.Nummernkreis;"), Is.EqualTo(3L));
    }

    private static async Task LegeDreiAufgabenAnAsync(Boardwelt welt, Board board)
    {
        var aufgaben = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid);
        for (var nummer = 1; nummer <= 3; nummer++)
        {
            var anfrage = new Aufgabenanfrage($"Karte {nummer}", board.Slug, [], null);
            Assert.That(await aufgaben.AusfuehrenAsync(welt.Mi, anfrage, default),
                Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        }
    }

    [TestCase(false, typeof(Boardloeschergebnis.KeinRecht))]
    [TestCase(true, typeof(Boardloeschergebnis.BoardUnbekannt))]
    public async Task Wenn_Miras_Recht_vor_Freigabe_der_Boardzeile_sinkt_dann_hat_das_Loeschen_keine_Wirkung(bool ganzEntzogen, Type ausgang)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var haeltBoard = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gibBoardFrei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sql = new SqlZugriff();
        var boards = new BoardRepository();
        var rechte = new RechteRepository(welt.Verbindung);
        var entzogen = sql.MitVerbindungAsync(welt.Verbindung, db => db.InTransaktionAsync(async tx =>
        {
            Assert.That(await boards.SperreFuerArchivierungAsync(tx, board.Slug, frist.Token), Is.Not.Null);
            if (ganzEntzogen)
            {
                await rechte.LoescheAsync(tx, board.Id, welt.Mi.Id, frist.Token);
            }
            else
            {
                await rechte.AendereAsync(tx, board.Id, welt.Mi.Id, Boardstufe.Bearbeiten, welt.Uhr.Jetzt, frist.Token);
            }
            haeltBoard.SetResult();
            await gibBoardFrei.Task.WaitAsync(frist.Token);
            return true;
        }, frist.Token), frist.Token);

        await haeltBoard.Task.WaitAsync(frist.Token);
        var verteiler = new Loeschbeobachter(welt.Verbindung);
        var loeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, verteiler);
        var ergebnis = loeschen.AusfuehrenAsync(welt.Mi, board.Slug, frist.Token);
        bool wartete;
        try
        {
            wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, ergebnis);
        }
        finally
        {
            gibBoardFrei.TrySetResult();
        }

        Assert.That(await entzogen, Is.True);
        Assert.That(await ergebnis, Is.TypeOf(ausgang));
        Assert.That(wartete, Is.True);
        Assert.That(verteiler.Gemeldet, Is.Empty);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Board WHERE GeloeschtAm IS NOT NULL;"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.geloescht';"), Is.Zero);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_zwei_Verwalter_zugleich_loeschen_oder_archivieren_dann_gewinnt_einmal_Loeschen(bool zweitesLoeschen)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Altsystem");
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        using var uhr = new UhrUnterBoardsperre(welt.Uhr.Jetzt, frist.Token);
        var verteiler = new Loeschbeobachter(welt.Verbindung);
        var ersterWeg = new BoardLoeschen(welt.Verbindung, uhr, verteiler);
        var erster = Task.Run(() => ersterWeg.AusfuehrenAsync(welt.Mi, board.Slug, frist.Token), frist.Token);
        await uhr.WarteBisDieLoeschungDieZeileHaeltAsync();
        Task<object> zweiter;
        if (zweitesLoeschen)
        {
            var loeschen = new BoardLoeschen(welt.Verbindung, welt.Uhr, verteiler);
            zweiter = AlsObjektAsync(loeschen.AusfuehrenAsync(welt.Superadmin, board.Slug, frist.Token));
        }
        else
        {
            var archivieren = new Boardarchivierung(welt.Verbindung, welt.Uhr, verteiler);
            zweiter = AlsObjektAsync(archivieren.ArchiviereAsync(welt.Superadmin, board.Slug, frist.Token));
        }

        bool wartete;
        try
        {
            wartete = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiter);
        }
        finally
        {
            uhr.GibFrei();
        }

        var zweitesErgebnis = await zweiter;
        Assert.That(await erster, Is.TypeOf<Boardloeschergebnis.Geloescht>());
        Assert.That(zweitesErgebnis, Is.InstanceOf(zweitesLoeschen
            ? typeof(Boardloeschergebnis.BoardUnbekannt)
            : typeof(Boardarchivergebnis.BoardUnbekannt)));
        Assert.That(wartete, Is.True);
        Assert.That(verteiler.Gemeldet.Select(eintrag => eintrag.Art), Is.EqualTo(new[] { "board.geloescht" }));
    }

    private static async Task<object> AlsObjektAsync<T>(Task<T> ergebnis) where T : class => await ergebnis;

    private sealed class UhrUnterBoardsperre(DateTimeOffset jetzt, CancellationToken frist) : TimeProvider, IDisposable
    {
        private readonly TaskCompletionSource _sperreErreicht = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ManualResetEventSlim _freigabe = new(false);

        public override DateTimeOffset GetUtcNow()
        {
            _sperreErreicht.TrySetResult();
            _freigabe.Wait(frist);
            return jetzt;
        }

        public Task WarteBisDieLoeschungDieZeileHaeltAsync() => _sperreErreicht.Task.WaitAsync(frist);

        public void GibFrei() => _freigabe.Set();

        public void Dispose() => _freigabe.Dispose();
    }

    private sealed class Loeschbeobachter(string verbindung) : IEreignisverteiler
    {
        public List<GeschriebenesEreignis> Gemeldet { get; } = [];

        public async Task MeldenAsync(GeschriebenesEreignis ereignis)
        {
            Assert.That(await Datenbank.ZaehleAsync(verbindung, """
                SELECT COUNT(*)
                  FROM dbo.Board
                 WHERE GeloeschtAm IS NOT NULL;
                """), Is.EqualTo(1));
            Gemeldet.Add(ereignis);
        }
    }
}

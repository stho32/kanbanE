using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Anwendungen;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Anwendungen;

// Die Welt der Anwendungsbindungen (R00132): das Register mit `gw`, `kd` und `tr`, das Board „Entwicklung“ der Administratorin `mi` und der Superadmin; `jb` spielt je Fall den Eingeladenen,
// den Bearbeiter oder den, der nichts sieht. Die Tests stellen Zustände direkt in den Tabellen her, damit Leser und Schreiber einander nicht voraussetzen.
internal sealed class Bindungswelt : IAsyncDisposable
{
    private Bindungswelt(Boardwelt welt, Board board, int gw, int kd, int tr)
    {
        Welt = welt;
        Board = board;
        Gw = gw;
        Kd = kd;
        Tr = tr;
        Zugang = new Anwendungsbindungszugang(welt.Verbindung);
        Verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        Binden = new AnwendungBinden(Zugang, welt.Uhr, Verteiler);
        Loesen = new AnwendungLoesen(Zugang, welt.Uhr, Verteiler);
        Lesen = new Anwendungsbindungen(welt.Verbindung);
    }

    public Anwendungsbindungszugang Zugang { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public AnwendungBinden Binden { get; }

    public AnwendungLoesen Loesen { get; }

    public Anwendungsbindungen Lesen { get; }

    public async Task<Einstellungszugriff.Erlaubt> ErlaubtAsync(string slug, AngemeldeterBenutzer? benutzer = null) =>
        (Einstellungszugriff.Erlaubt)await Zugang.PruefeAsync(benutzer ?? Mi, slug, default);

    public async Task<Anwendungsbindungsergebnis> BindeAsync(string slug, string kuerzel, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Mi;
        return await Binden.AusfuehrenAsync(wer, await ErlaubtAsync(slug, wer), kuerzel, default);
    }

    public async Task<Anwendungsbindungsergebnis> LoeseAsync(string slug, string kuerzel, AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Mi;
        return await Loesen.AusfuehrenAsync(wer, await ErlaubtAsync(slug, wer), kuerzel, default);
    }

    public Boardwelt Welt { get; }

    public Board Board { get; }

    public int Gw { get; }

    public int Kd { get; }

    public int Tr { get; }

    public string Verbindung => Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Welt.Mi;

    public AngemeldeterBenutzer Jb => Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Welt.Superadmin;

    public static async Task<Bindungswelt> WeltAsync()
    {
        var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var gw = await RegistriereAsync(welt, "gw", "gitreviewA");
        var kd = await RegistriereAsync(welt, "kd", "kanbanD");
        var tr = await RegistriereAsync(welt, "tr", "transcriptreviewA");
        return new Bindungswelt(welt, board, gw, kd, tr);
    }

    public static async Task<int> RegistriereAsync(Boardwelt welt, string kuerzel, string name) =>
        (int)(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            DECLARE @Anwendungen TABLE (Id INT NOT NULL);

            INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
                 OUTPUT INSERTED.Id INTO @Anwendungen
                 VALUES ('{kuerzel}', N'{name.Replace("'", "''")}', SYSDATETIMEOFFSET(), {welt.Superadmin.Id});

            SELECT Id
              FROM @Anwendungen;
            """))!;

    public Task<int> RegistriereAsync(string kuerzel, string name) => RegistriereAsync(Welt, kuerzel, name);

    // Eine Bindung über die Testumgebung (nicht über den Weg): Zustand herstellen, ohne den Schreiber vorauszusetzen.
    public Task BindeVonHandAsync(int boardId, int anwendungId, int? vonBenutzerId = null) =>
        Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.BoardAnwendung (BoardId, AnwendungId, GebundenAm, GebundenVonBenutzerId)
                 VALUES ({boardId}, {anwendungId}, SYSDATETIMEOFFSET(), {vonBenutzerId ?? Mi.Id});
            """);

    public Task BindeVonHandAsync(int anwendungId) => BindeVonHandAsync(Board.Id, anwendungId);

    public async Task<Board> LegeBoardAnAsync(string titel, params int[] anwendungen)
    {
        var board = await Welt.MiLegtAnAsync(titel);
        foreach (var anwendung in anwendungen)
        {
            await BindeVonHandAsync(board.Id, anwendung);
        }

        return board;
    }

    public Task ArchiviereVonHandAsync(int boardId) =>
        Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {Mi.Id} WHERE Id = {boardId};");

    public Task LoescheVonHandAsync(int boardId) =>
        Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {boardId};");

    // Die gebundenen Anwendungs-Ids eines Boards, aufsteigend, als ein Text.
    public async Task<string> GebundenAsync(int? boardId = null) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT ISNULL(STRING_AGG(CONVERT(VARCHAR(12), AnwendungId), ',') WITHIN GROUP (ORDER BY AnwendungId), 'keine')
              FROM dbo.BoardAnwendung
             WHERE BoardId = {boardId ?? Board.Id};
            """))!;

    // Alle Zeilen der Tabelle mit allen Spalten (Audit eingeschlossen) als ein Text, auch für „byte-gleich“.
    public async Task<string> ZustandAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT ISNULL(STRING_AGG(CONCAT(BoardId, '|', AnwendungId, '|', GebundenAm, '|', GebundenVonBenutzerId) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY BoardId, AnwendungId), N'keine Zeilen')
              FROM dbo.BoardAnwendung;
            """))!;

    // Die Zahl der Zeilen aller Tabellen, gezählt über sys.tables (nicht über eine Liste), für „nichts geschrieben“.
    public async Task<string> ZeilenallerTabellenAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT STRING_AGG(CONCAT(t.name, ':', p.rows), ',') WITHIN GROUP (ORDER BY t.name)
              FROM sys.tables t
              JOIN sys.partitions p ON p.object_id = t.object_id
                                   AND p.index_id IN (0, 1);
            """))!;

    public async Task<List<(string Art, string? Alt, string? Neu)>> EreignisseAsync(string art, int? boardId = null)
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"SELECT Art, AlterWert, NeuerWert FROM dbo.BoardEreignis WHERE BoardId = {boardId ?? Board.Id} AND Art = @Art ORDER BY Nr;";
        befehl.Parameters.AddWithValue("@Art", art);
        await using var leser = await befehl.ExecuteReaderAsync();
        var zeilen = new List<(string, string?, string?)>();
        while (await leser.ReadAsync())
        {
            zeilen.Add((leser.GetString(0), leser.IsDBNull(1) ? null : leser.GetString(1), leser.IsDBNull(2) ? null : leser.GetString(2)));
        }

        return zeilen;
    }

    public Task<int> EreignisseGesamtAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis;");

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}

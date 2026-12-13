using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Termine;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Termine;

// Die Welt der Termine eines Boards (R00129): mi, jb und der Superadmin mit dem Board „Entwicklung“; die Tests stellen Zustände direkt in der Tabelle her, damit Leser und Schreiber
// einander nicht voraussetzen, und führen die Handlungen über die Interactors aus.
internal sealed class Termine : IAsyncDisposable
{
    private Termine(Boardwelt welt, Board board)
    {
        Welt = welt;
        Board = board;
        Zugang = new Terminzugang(welt.Verbindung);
        Verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        Anlegen = new TerminAnlegen(Zugang, welt.Uhr, Verteiler);
        Aendern = new TerminAendern(Zugang, welt.Uhr, Verteiler);
        Entfernen = new TerminEntfernen(Zugang, welt.Uhr, Verteiler);
        Lesen = new Boardtermine(welt.Verbindung);
    }

    public Boardwelt Welt { get; }

    public Board Board { get; }

    public Terminzugang Zugang { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public TerminAnlegen Anlegen { get; }

    public TerminAendern Aendern { get; }

    public TerminEntfernen Entfernen { get; }

    public Boardtermine Lesen { get; }

    public string Verbindung => Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Welt.Mi;

    public static async Task<Termine> WeltAsync()
    {
        var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        return new Termine(welt, board);
    }

    public Task FuegeEinAsync(string name, string datum, string farbe, string linie, string staerke, int? boardId = null, int version = 1) =>
        Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.BoardTermin (BoardId, Name, Datum, Farbe, Linie, Staerke, Version, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ({boardId ?? Board.Id}, N'{name.Replace("'", "''")}', '{datum}', '{farbe}', '{linie}', '{staerke}', {version}, SYSDATETIMEOFFSET(), {Welt.Mi.Id}, SYSDATETIMEOFFSET(), {Welt.Mi.Id});
            """);

    // Füllt das Board mit n Terminen („Termin 1“ …) ohne die Wege der Anwendung.
    public async Task FuelleAsync(int anzahl, int? boardId = null)
    {
        for (var nr = 1; nr <= anzahl; nr++)
        {
            await FuegeEinAsync($"Termin {nr}", "2026-12-15", "blue", "gepunktet", "mittel", boardId);
        }
    }

    public async Task<Einstellungszugriff.Erlaubt> ErlaubtAsync(string slug, AngemeldeterBenutzer? benutzer = null)
    {
        var zugriff = await Zugang.PruefeAsync(benutzer ?? Mi, slug, default);
        return (Einstellungszugriff.Erlaubt)zugriff;
    }

    public async Task<Terminergebnis> LegeAnAsync(string slug, string? name, string? datum = "2026-12-15", string? farbe = "red", string? linie = "gestrichelt", string? staerke = "dick",
        AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Mi;
        return await Anlegen.AusfuehrenAsync(wer, await ErlaubtAsync(slug, wer), name, datum, farbe, linie, staerke, default);
    }

    public async Task<Terminergebnis> AendereAsync(string slug, int id, string? name, string? datum, string? farbe, string? linie, string? staerke, long? version,
        AngemeldeterBenutzer? benutzer = null)
    {
        var wer = benutzer ?? Mi;
        return await Aendern.AusfuehrenAsync(wer, await ErlaubtAsync(slug, wer), id, name, datum, farbe, linie, staerke, version, default);
    }

    // Der Stand 1 ist der eines frisch gesetzten Termins.
    public async Task<Terminergebnis> EntferneAsync(string slug, int id, AngemeldeterBenutzer? benutzer = null, long? version = 1)
    {
        var wer = benutzer ?? Mi;
        return await Entfernen.AusfuehrenAsync(wer, await ErlaubtAsync(slug, wer), id, version, default);
    }

    public async Task<int> IdVonAsync(string name, int? boardId = null) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Id FROM dbo.BoardTermin WHERE BoardId = {boardId ?? Board.Id} AND Name = N'{name.Replace("'", "''")}';"))!;

    // Alle Zeilen der Tabelle mit allen Spalten (Audit eingeschlossen) als ein Text, auch für „byte-gleich“.
    public async Task<string> ZustandAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT ISNULL(STRING_AGG(CONCAT(Id, '|', BoardId, '|', Name, '|', CONVERT(VARCHAR(10), Datum, 23), '|', Farbe, '|', Linie, '|', Staerke, '|', Version, '|', AngelegtAm, '|',
                                            AngelegtVonBenutzerId, '|', GeaendertAm, '|', GeaendertVonBenutzerId) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY Id), N'keine Zeilen')
              FROM dbo.BoardTermin;
            """))!;

    // Die Zahl der Zeilen aller Tabellen, gezählt über sys.tables (nicht über eine Liste), für „nichts geschrieben“.
    public async Task<string> ZeilenallerTabellenAsync() =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, """
            SELECT STRING_AGG(CONCAT(t.name, ':', p.rows), ',') WITHIN GROUP (ORDER BY t.name)
              FROM sys.tables t
              JOIN sys.partitions p ON p.object_id = t.object_id
                                   AND p.index_id IN (0, 1);
            """))!;

    public Task<int> ZeilenAsync(int? boardId = null) =>
        Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardTermin WHERE BoardId = {boardId ?? Board.Id};");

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

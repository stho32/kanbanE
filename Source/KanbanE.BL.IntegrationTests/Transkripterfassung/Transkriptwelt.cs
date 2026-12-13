using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.IntegrationTests.Boards.Spalten;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Transkripterfassung;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Transkripterfassung;

// Die Welt der Wahl „Transkripte erfassen“ je Board (R00135): „Entwicklung“ (Mi: Administratorin, Jb nicht eingeladen), der Zugang, beide Handlungen, die Vorgabe der Instanz und ein aufzeichnender Verteiler.
internal sealed class Transkriptwelt : IAsyncDisposable
{
    private Transkriptwelt(Spaltenwelt spalten)
    {
        Spalten = spalten;
        Zugang = new Transkriptzugang(spalten.Verbindung);
        Verteiler = spalten.Verteiler;
        Setzen = new BoardTranskriptSetzen(spalten.Verbindung, Zugang, spalten.Welt.Uhr, Verteiler);
        Zuruecksetzen = new BoardTranskriptZuruecksetzen(spalten.Verbindung, Zugang, spalten.Welt.Uhr, Verteiler);
        Vorgabe = new TranskriptvorgabeSetzen(spalten.Verbindung, spalten.Welt.Uhr, Logger.None);
        Lesen = new BoardTranskriptLesen(spalten.Verbindung);
    }

    public Spaltenwelt Spalten { get; }

    public Boardwelt Welt => Spalten.Welt;

    public Board Board => Spalten.Board;

    public string Verbindung => Spalten.Verbindung;

    public Transkriptzugang Zugang { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public BoardTranskriptSetzen Setzen { get; }

    public BoardTranskriptZuruecksetzen Zuruecksetzen { get; }

    public TranskriptvorgabeSetzen Vorgabe { get; }

    public BoardTranskriptLesen Lesen { get; }

    public AngemeldeterBenutzer Mi => Welt.Mi;

    public static async Task<Transkriptwelt> MitBoardAsync()
    {
        var spalten = await Spaltenwelt.MitBoardAsync();
        spalten.Verteiler.Meldungen.Clear();
        return new Transkriptwelt(spalten);
    }

    public async Task<Einstellungszugriff.Erlaubt> ErlaubtAsync(AngemeldeterBenutzer benutzer) =>
        (Einstellungszugriff.Erlaubt)await Zugang.PruefeAsync(benutzer, Board.Slug, default);

    public async Task<Transkriptergebnis> WaehleAsync(bool erfassen, AngemeldeterBenutzer? benutzer = null, BoardTranskriptSetzen? handlung = null)
    {
        var wer = benutzer ?? Mi;
        return await (handlung ?? Setzen).AusfuehrenAsync(wer, await ErlaubtAsync(wer), new Transkriptwahl.An(erfassen), default);
    }

    public async Task<Transkriptergebnis> SetzeZurueckAsync(AngemeldeterBenutzer? benutzer = null, BoardTranskriptZuruecksetzen? handlung = null)
    {
        var wer = benutzer ?? Mi;
        return await (handlung ?? Zuruecksetzen).AusfuehrenAsync(wer, await ErlaubtAsync(wer), default);
    }

    public Task<int> ZeilenAsync() => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardTranskriptwert WHERE BoardId = {Board.Id};");

    public Task<int> VerlaufAsync() => Datenbank.ZaehleAsync(Verbindung, $"SELECT COUNT(*) FROM dbo.BoardEreignis WHERE BoardId = {Board.Id} AND Art = 'board.transkripte-gesetzt';");

    // Alle Wechsel nach der Nummer abNr in der Reihenfolge ihrer Nummer als „alt>neu;…“, damit eine lückenlose Kette zu sehen ist.
    public async Task<string> VerlaufswerteAsync(long abNr = 0) =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(ISNULL(AlterWert, N'-'), N'>', ISNULL(NeuerWert, N'-')), N';') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE BoardId = {Board.Id}
               AND Nr > {abNr}
               AND Art = 'board.transkripte-gesetzt';
            """) ?? string.Empty;

    // Die höchste Nummer im Verlauf des Boards, damit ein Lauf nur seine eigenen Wechsel liest.
    public async Task<long> LetzteNummerAsync() =>
        Convert.ToInt64(await Datenbank.LiesWertAsync(Verbindung, $"SELECT ISNULL(MAX(Nr), 0) FROM dbo.BoardEreignis WHERE BoardId = {Board.Id};"));

    // Die Zeile als „wert|setzer|zeit“ (alle Spalten), für „nichts geschrieben“; ohne Zeile „keine“.
    public async Task<string> ZeileAsync() =>
        (string?)await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(Erfassen, '|', GesetztVonBenutzerId, '|', CONVERT(VARCHAR(40), GesetztAm, 126))
              FROM dbo.BoardTranskriptwert
             WHERE BoardId = {Board.Id};
            """) ?? "keine";

    // Die Boardzeile als Prüfsumme aller Spalten: die Handlungen schreiben sie nie.
    public async Task<int> BoardzeilePruefsummeAsync() =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT CHECKSUM(*) FROM dbo.Board WHERE Id = {Board.Id};"))!;

    public async Task<WirksamerTranskriptwert> GiltAsync() =>
        (await Lesen.LiesAsync(Mi, Board.Slug))!;

    public ValueTask DisposeAsync() => Spalten.DisposeAsync();
}

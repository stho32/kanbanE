using System.Globalization;
using KanbanE.BL.Aufgaben.Verlauf;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Aufgaben.Liste;
using KanbanE.BL.IntegrationTests.Spaltenwechsel;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Verlauf;

// Testwelt des Verlaufs (I0113, Angriffsmatrix I0113) und der Testseeder B1821: die Welt der Spaltenwechsel (E „Entwicklung“ gehört mi, P „Personal“ und G dem Superadmin, Ar archiviert, Gl gelöscht;
// ei sieht nur E, fr nur P und G, ke nichts) mit den Plätzen und Zeilen, die kein Weg der Anwendung herstellt: Aufgaben bekommen per INSERT einen Platz und Zugänge auf einem zweiten Board
// (ein Weg der Anwendung setzt keine Aufgabe auf ein zweites Board), Feldereignisse und Bewegungen mit gewählten Zeitpunkten, Handelnden und Nachträgen. Die Aufgaben legt die Anwendung an
// (angelegt und Anlegezugang zur Zeit der Uhr: 28.11.2026, 10:00 UTC).
internal sealed class Verlaufswelt : IAsyncDisposable
{
    public const string GeschriebenAm = Wechselwelt.GeschriebenAm;

    private Verlaufswelt(Wechselwelt w) => W = w;

    public Wechselwelt W { get; }
    public Aufgabenlistenwelt Welt => W.Welt;
    public string Verbindung => W.Verbindung;

    public static async Task<Verlaufswelt> AnlegenAsync() => new(await Wechselwelt.AnlegenAsync());

    public Task<Guid> LegeAnAsync(Board board, string titel) => Welt.LegeAnAsync(board, titel);

    public int Spalte(Board board, string name) => W.Spalte(board, name);

    // B1821: ein Platz der Aufgabe auf einem zweiten Board — dasselbe, was ein Zugang schreibt, ohne den Weg der Anwendung (der kennt keinen).
    public Task PlatziereZusaetzlichAsync(Guid aufgabe, Board board, string spalte) =>
        Datenbank.FuehreAusAsync(Verbindung, $"INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId) VALUES ({board.Id}, {Spalte(board, spalte)}, 8192, '{aufgabe}');");

    public Task FuegeZugangAsync(Guid aufgabe, Board board, string spalte, string zeitpunkt, AngemeldeterBenutzer benutzer, int? personId = null, bool nachgetragen = false) =>
        W.FuegeWechselEinAsync(board, aufgabe, null, Spalte(board, spalte), zeitpunkt, benutzer, personId, nachgetragen);

    public Task FuegeBewegungAsync(Guid aufgabe, Board board, string von, string nach, string zeitpunkt, AngemeldeterBenutzer benutzer, int? personId = null, bool nachgetragen = false) =>
        W.FuegeWechselEinAsync(board, aufgabe, Spalte(board, von), Spalte(board, nach), zeitpunkt, benutzer, personId, nachgetragen);

    // Ein Ereignis der Aufgabe von Hand: Art, Werte und Board frei gewählt; GeschriebenAm fest danach.
    public Task FuegeFeldAsync(Guid aufgabe, string art, string zeitpunkt, string? alt, string? neu, AngemeldeterBenutzer benutzer, int? personId = null, int? boardId = null, bool nachgetragen = false) =>
        Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, AufgabeId, BoardId, AlterWert, NeuerWert)
                 VALUES ('{zeitpunkt}', '{GeschriebenAm}', {(nachgetragen ? 1 : 0)}, {benutzer.Id}, {Ganzzahl(personId)}, N'{art}', '{aufgabe}', {Ganzzahl(boardId)}, {Text(alt)}, {Text(neu)});
            """);

    public Task GibRechtAsync(Board board, AngemeldeterBenutzer benutzer, Boardstufe stufe) =>
        Datenbank.FuehreAusAsync(Verbindung, $"INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit) VALUES ({board.Id}, {benutzer.Id}, {(byte)stufe}, SYSDATETIMEOFFSET());");

    public Task EntzieheRechtAsync(Board board, AngemeldeterBenutzer benutzer) =>
        Datenbank.FuehreAusAsync(Verbindung, $"DELETE FROM dbo.BoardRecht WHERE BoardId = {board.Id} AND BenutzerId = {benutzer.Id};");

    public Task ArchiviereAsync(Board board) =>
        Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = {Welt.Sa.Id} WHERE Id = {board.Id};");

    public Task HoleZurueckAsync(Board board) =>
        Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET ArchiviertAm = NULL, ArchiviertVonBenutzerId = NULL WHERE Id = {board.Id};");

    public Task LoescheAsync(Board board) =>
        Datenbank.FuehreAusAsync(Verbindung, $"UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {board.Id};");

    public async Task<(Verlauflesung Lesung, long GelieferteZeilen, long Abfragen)> LiesGezaehltAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, int limit = 50, Verlaufsschranke? nach = null) =>
        await new SqlZugriff().MitVerbindungAsync(Verbindung, async sql =>
        {
            sql.ZaehleGelieferteZeilen();
            var lesung = await new AufgabenverlaufRepository().LiesAsync(sql, benutzer, aufgabe, new Verlaufswahl(limit, nach), CancellationToken.None);
            return (lesung, sql.GelieferteZeilen(), sql.GelieferteAbfragen());
        }, CancellationToken.None);

    public async Task<Verlauflesung> LiesAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, int limit = 50, Verlaufsschranke? nach = null) =>
        (await LiesGezaehltAsync(benutzer, aufgabe, limit, nach)).Lesung;

    // Alle Seiten nacheinander; keine Nummer darf doppelt kommen.
    public async Task<IReadOnlyList<Verlaufszeile>> AlleAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, int limit)
    {
        var alle = new List<Verlaufszeile>();
        Verlaufsschranke? nach = null;
        for (var seite = 0; seite < 1000; seite++)
        {
            var lesung = await LiesAsync(benutzer, aufgabe, limit, nach);
            Assert.That(lesung.Zeilen.Count, Is.LessThanOrEqualTo(limit));
            alle.AddRange(lesung.Zeilen);
            if (lesung.Weiter is null)
            {
                break;
            }

            nach = lesung.Weiter;
        }

        Assert.That(alle.Select(zeile => zeile.Nr), Is.Unique, "kein Eintrag doppelt");
        return alle;
    }

    // Nur für die Messung B1804: die logischen Lesezugriffe der letzten Ausführungen der Verlaufsabfrage aus dem Abfragespeicher des Servers.
    public async Task<string> LiesLogischeLesezugriffeAsync()
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CASE WHEN t.text LIKE N'%Seitenkopf%' THEN N'Seite' ELSE N'Zählung' END, qs.execution_count, qs.last_logical_reads, qs.max_logical_reads
              FROM sys.dm_exec_query_stats qs
             CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) t
             WHERE t.text LIKE N'%SichtbareBoards%' AND t.text LIKE N'%Spaltenwechsel%' AND t.text NOT LIKE N'%dm_exec_query_stats%'
             ORDER BY 1;
            """;
        var zeilen = new List<string>();
        await using (var leser = await befehl.ExecuteReaderAsync())
        while (await leser.ReadAsync())
        {
            zeilen.Add($"{leser.GetString(0)}: Ausführungen {leser.GetInt64(1)}, logische Lesezugriffe zuletzt {leser.GetInt64(2)}, höchstens {leser.GetInt64(3)}");
        }

        return zeilen.Count == 0 ? "kein Eintrag im Abfragespeicher" : string.Join("; ", zeilen);
    }

    private static string Ganzzahl(int? wert) => wert is int zahl ? zahl.ToString(CultureInfo.InvariantCulture) : "NULL";

    private static string Text(string? wert) => wert is null ? "NULL" : $"N'{wert.Replace("'", "''", StringComparison.Ordinal)}'";

    public ValueTask DisposeAsync() => W.DisposeAsync();
}

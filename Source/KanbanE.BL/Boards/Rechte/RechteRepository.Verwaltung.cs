using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Rechte;

public sealed partial class RechteRepository
{
    private const string SperreBoardzeile = """
        SELECT Id
          FROM dbo.Board WITH (UPDLOCK, ROWLOCK)
         WHERE Id = @BoardId
           AND GeloeschtAm IS NULL;
        """;

    private const string SperreRechtzeile = """
        SELECT BenutzerId, Stufe, StufeSeit
          FROM dbo.BoardRecht WITH (UPDLOCK, ROWLOCK)
         WHERE BoardId = @BoardId
           AND BenutzerId = @BenutzerId;
        """;

    private const string ZaehleAdministratorzeilen = """
        SELECT COUNT(*)
          FROM dbo.BoardRecht
         WHERE BoardId = @BoardId
           AND Stufe = @Administrator;
        """;

    private const string FuegeRechtEin = """
        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
             VALUES (@BoardId, @BenutzerId, @Stufe, @StufeSeit);
        """;

    private const string AendereStufe = """
        UPDATE dbo.BoardRecht
           SET Stufe = @Stufe,
               StufeSeit = @StufeSeit
         WHERE BoardId = @BoardId
           AND BenutzerId = @BenutzerId;
        """;

    private const string LoescheRecht = """
        DELETE
          FROM dbo.BoardRecht
         WHERE BoardId = @BoardId
           AND BenutzerId = @BenutzerId;
        """;

    private const string LiesRechtzeilenDesBoards = """
        SELECT BenutzerId, Stufe, StufeSeit
          FROM dbo.BoardRecht
         WHERE BoardId = @BoardId;
        """;

    internal async Task<bool> SperreBoardAsync(SqlTransaktion transaktion, int boardId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId)];
        var boards = await transaktion.LiesAsync(SperreBoardzeile, parameter, leser => leser.GetInt32(0), ct);
        return boards.Count == 1;
    }

    internal async Task<Rechtzeile?> SperreZeileAsync(SqlTransaktion transaktion, int boardId, int benutzerId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@BenutzerId", benutzerId)];
        var zeilen = await transaktion.LiesAsync(SperreRechtzeile, parameter, LiesRechtzeile, ct);
        return zeilen.SingleOrDefault();
    }

    // Nur unter der Sperre der Board-Zeile aussagekräftig: jede Änderung eines Rechts nimmt dieselbe Sperre.
    internal async Task<int> ZaehleAdministratorenAsync(SqlTransaktion transaktion, int boardId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Administrator", (byte)Boardstufe.Administrator)];
        var anzahl = await transaktion.LiesAsync(ZaehleAdministratorzeilen, parameter, leser => leser.GetInt32(0), ct);
        return anzahl.Single();
    }

    internal Task FuegeEinAsync(SqlTransaktion transaktion, int boardId, int benutzerId, Boardstufe stufe, DateTimeOffset seit,
        CancellationToken ct) =>
        SchreibeGenauEineZeileAsync(transaktion, FuegeRechtEin, Schreibparameter(boardId, benutzerId, stufe, seit), ct);

    internal Task AendereAsync(SqlTransaktion transaktion, int boardId, int benutzerId, Boardstufe stufe, DateTimeOffset seit,
        CancellationToken ct) =>
        SchreibeGenauEineZeileAsync(transaktion, AendereStufe, Schreibparameter(boardId, benutzerId, stufe, seit), ct);

    internal Task LoescheAsync(SqlTransaktion transaktion, int boardId, int benutzerId, CancellationToken ct) =>
        SchreibeGenauEineZeileAsync(transaktion, LoescheRecht, [new("@BoardId", boardId), new("@BenutzerId", benutzerId)], ct);

    internal Task<Rechtzeilen> LiesZeilenAsync(int boardId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId)];
        return _sql.MitVerbindungAsync(verbindung, sql => LiesZeilenGezaehltAsync(sql, parameter, ct), ct);
    }

    private static async Task<Rechtzeilen> LiesZeilenGezaehltAsync(SqlVerbindung sql, Abfrageparameter[] parameter, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var zeilen = await sql.LiesAsync(LiesRechtzeilenDesBoards, parameter, LiesRechtzeile, ct);
        return new Rechtzeilen(zeilen, new Lesemass(sql.GelieferteAbfragen(), sql.GelieferteZeilen()));
    }

    private static Rechtzeile LiesRechtzeile(SqlDataReader leser) =>
        new(leser.GetInt32(0), (Boardstufe)leser.GetByte(1), leser.GetDateTimeOffset(2));

    private static Abfrageparameter[] Schreibparameter(int boardId, int benutzerId, Boardstufe stufe, DateTimeOffset seit) =>
        [.. Parameter(boardId, benutzerId, stufe), new("@StufeSeit", seit)];

    private static async Task SchreibeGenauEineZeileAsync(SqlTransaktion transaktion, string sql, Abfrageparameter[] parameter,
        CancellationToken ct)
    {
        var geschrieben = await transaktion.FuehreAusAsync(sql, parameter, ct);
        if (geschrieben != 1)
        {
            throw new InvalidOperationException($"Ein Recht sollte genau eine Zeile ändern, es waren {geschrieben}.");
        }
    }
}

using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Rechte;

public sealed class RechteRepository(string verbindung)
{
    private const string GewaehreRecht = """
        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe)
             VALUES (@BoardId, @BenutzerId, @Stufe);
        """;

    private const string LiesAusreichendeRechte = """
        SELECT Stufe
          FROM dbo.BoardRecht
         WHERE BoardId = @BoardId
           AND BenutzerId = @BenutzerId
           AND Stufe >= @Stufe;
        """;

    private readonly SqlZugriff _sql = new();

    public async Task<bool> DarfAsync(AngemeldeterBenutzer benutzer, int boardId, Boardstufe stufe, CancellationToken ct = default)
    {
        if (benutzer.IstSuperadmin)
        {
            return true;
        }

        var parameter = Parameter(boardId, benutzer.Id, stufe);
        var rechte = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(LiesAusreichendeRechte, parameter, leser => leser.GetByte(0), ct), ct);
        return rechte.Count > 0;
    }

    internal async Task GewaehrenAsync(SqlTransaktion transaktion, int boardId, AngemeldeterBenutzer benutzer,
        Boardstufe stufe, CancellationToken ct)
    {
        if (benutzer.IstSuperadmin)
        {
            return;
        }

        var parameter = Parameter(boardId, benutzer.Id, stufe);
        await transaktion.FuehreAusAsync(GewaehreRecht, parameter, ct);
    }

    private static Abfrageparameter[] Parameter(int boardId, int benutzerId, Boardstufe stufe) =>
        [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Stufe", (byte)stufe)];
}

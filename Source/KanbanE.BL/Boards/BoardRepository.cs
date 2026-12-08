using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards;

internal sealed class BoardRepository
{
    private const string LegeBoardAn = """
        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                               GeaendertAm, GeaendertVonBenutzerId)
             OUTPUT INSERTED.Id
             VALUES (@Slug, @Titel, @KreisId, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;

    private const string LegeStandardspaltenAn = """
        INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId,
                                GeaendertAm, GeaendertVonBenutzerId)
             OUTPUT INSERTED.Id, INSERTED.Name, INSERTED.Position
             VALUES (@BoardId, N'Zu erledigen', 1, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId),
                    (@BoardId, N'In Arbeit', 2, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId),
                    (@BoardId, N'Erledigt', 3, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;

    private const string SetzeNummernkreis = """
        UPDATE dbo.Board
           SET StandardNummernkreisId = @KreisId,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @BoardId;
        """;

    private const string SperreTitel = """
        SELECT Titel
          FROM dbo.Board WITH (UPDLOCK, ROWLOCK)
         WHERE Id = @BoardId
           AND GeloeschtAm IS NULL;
        """;

    private const string SetzeTitel = """
        UPDATE dbo.Board
           SET Titel = @Titel,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @BoardId;
        """;

    public async Task<string?> SperreTitelAsync(SqlTransaktion transaktion, int boardId, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId)];
        var titel = await transaktion.LiesAsync(SperreTitel, parameter, leser => leser.GetString(0), ct);
        return titel.SingleOrDefault();
    }

    public Task<int> TitelSetzenAsync(SqlTransaktion transaktion, int boardId, string titel, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Titel", titel), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        return transaktion.FuehreAusAsync(SetzeTitel, parameter, ct);
    }

    public Task<int> NummernkreisSetzenAsync(SqlTransaktion transaktion, int boardId, int kreisId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@KreisId", kreisId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        return transaktion.FuehreAusAsync(SetzeNummernkreis, parameter, ct);
    }

    public async Task<int> BoardEinfuegenAsync(SqlTransaktion transaktion, Boardtitel titel, int kreisId,
        int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Slug", titel.Slug), new("@Titel", titel.Titel), new("@KreisId", kreisId),
            new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)
        ];
        try
        {
            var ids = await transaktion.LiesAsync(LegeBoardAn, parameter, leser => leser.GetInt32(0), ct);
            return ids.Single();
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, "UQ_Board_Slug"))
        {
            throw new SchluesselBereitsVergebenException(fehler);
        }
    }

    public async Task<Boardspalten> StandardspaltenEinfuegenAsync(SqlTransaktion transaktion, int boardId,
        int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var spalten = await transaktion.LiesAsync(LegeStandardspaltenAn, parameter, LiesSpalte, ct);
        return new Boardspalten(spalten);
    }

    private static Boardspalte LiesSpalte(SqlDataReader leser) => new(leser.GetInt32(0), leser.GetString(1), leser.GetInt32(2));
}

using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Nutzung;

internal sealed class BoardnutzungRepository(string verbindung)
{
    private const string MerkeUnterSperre = """
        UPDATE dbo.BoardNutzung WITH (UPDLOCK, SERIALIZABLE)
           SET ZuletztAm = @ZuletztAm
         WHERE BenutzerId = @BenutzerId
           AND BoardId = @BoardId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)
                 VALUES (@BenutzerId, @BoardId, @ZuletztAm);
        END;
        """;

    private static readonly string LiesZuletztBenutzte = $$"""
        SELECT b.Slug, b.Titel
          FROM dbo.BoardNutzung n
          JOIN dbo.Board b ON b.Id = n.BoardId
         WHERE n.BenutzerId = @BenutzerId
           AND {{Boardzustand.Aktiv("b")}}
           AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
         ORDER BY n.ZuletztAm DESC, b.Id DESC
        OFFSET @Ueberspringen ROWS
         FETCH NEXT @BoardsMitFortsetzung ROWS ONLY;
        """;

    private readonly SqlZugriff _sql = new();

    public async Task MerkeAsync(SqlTransaktion transaktion, int benutzerId, int boardId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BenutzerId", benutzerId), new("@BoardId", boardId), new("@ZuletztAm", zeitpunkt)];
        await transaktion.FuehreAusAsync(MerkeUnterSperre, parameter, ct);
    }

    public async Task<Nutzungsseite> ZuletztBenutzteAsync(AngemeldeterBenutzer benutzer, int seite, int proSeite, CancellationToken ct)
    {
        var ueberspringen = (long)(seite - 1) * proSeite;
        Abfrageparameter[] parameter =
        [
            .. Sichtbarkeitsfilter.Parameter(benutzer), new("@Ueberspringen", ueberspringen), new("@BoardsMitFortsetzung", proSeite + 1)
        ];
        var boards = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(LiesZuletztBenutzte, parameter, LiesNutzungszeile, ct), ct);
        var hatWeitere = boards.Count > proSeite;
        return new Nutzungsseite(boards.Take(proSeite).ToList(), hatWeitere, boards.Count);
    }

    private static Nutzungszeile LiesNutzungszeile(SqlDataReader leser) => new(leser.GetString(0), leser.GetString(1));
}

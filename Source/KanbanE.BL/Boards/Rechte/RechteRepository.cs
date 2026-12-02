using System.Text.RegularExpressions;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Rechte;

public sealed partial class RechteRepository(string verbindung)
{
    private const string GewaehreRecht = """
        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
             VALUES (@BoardId, @BenutzerId, @Stufe, @StufeSeit);
        """;

    private const string LiesAusreichendeRechte = """
        SELECT Stufe
          FROM dbo.BoardRecht
         WHERE BoardId = @BoardId
           AND BenutzerId = @BenutzerId
           AND Stufe >= @Stufe;
        """;

    private const string LiesSichtbaresBoard = $$"""
        SELECT b.Id, b.Slug, b.Titel, r.Stufe
          FROM dbo.Board b
          LEFT JOIN dbo.BoardRecht r ON r.BoardId = b.Id
                                    AND r.BenutzerId = @BenutzerId
         WHERE b.Slug = CONVERT(VARCHAR(40), @Slug)
           AND b.GeloeschtAm IS NULL
           AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}};
        """;

    private readonly SqlZugriff _sql = new();

    internal async Task<SichtbaresBoard?> FindeSichtbaresAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var kannEinSlugSein = SlugForm().IsMatch(slug);
        if (!kannEinSlugSein)
        {
            return null;
        }

        Abfrageparameter[] parameter = [new("@Slug", slug), .. Sichtbarkeitsfilter.Parameter(benutzer)];
        var boards = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(LiesSichtbaresBoard, parameter, LiesBoard, ct), ct);
        return boards.SingleOrDefault();
    }

    private static SichtbaresBoard LiesBoard(SqlDataReader leser)
    {
        var recht = Boardstufe.Administrator;
        var hatRechtezeile = !leser.IsDBNull(3);
        if (hatRechtezeile)
        {
            recht = (Boardstufe)leser.GetByte(3);
        }

        return new SichtbaresBoard(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), recht);
    }

    [GeneratedRegex(@"\A[a-z0-9-]{1,40}\z", RegexOptions.CultureInvariant)]
    private static partial Regex SlugForm();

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

    internal static bool Darf(AngemeldeterBenutzer benutzer, SichtbaresBoard board, Boardstufe stufe) =>
        benutzer.IstSuperadmin || board.Recht >= stufe;

    internal async Task GewaehrenAsync(SqlTransaktion transaktion, int boardId, AngemeldeterBenutzer benutzer,
        Boardstufe stufe, DateTimeOffset jetzt, CancellationToken ct)
    {
        if (benutzer.IstSuperadmin)
        {
            return;
        }

        Abfrageparameter[] parameter = [.. Parameter(boardId, benutzer.Id, stufe), new("@StufeSeit", jetzt)];
        await transaktion.FuehreAusAsync(GewaehreRecht, parameter, ct);
    }

    private static Abfrageparameter[] Parameter(int boardId, int benutzerId, Boardstufe stufe) =>
        [new("@BoardId", boardId), new("@BenutzerId", benutzerId), new("@Stufe", (byte)stufe)];
}

using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Suche;

internal sealed class BoardsuchRepository(string verbindung)
{
    private const string Auswahlspalten = "SELECT b.Slug, b.Titel";
    internal const string Treffer = """
           AND (CHARINDEX(@Suchtext, b.Titel COLLATE Latin1_General_100_CI_AI_SC) > 0
             OR CHARINDEX(@Suchtext, CONVERT(NVARCHAR(40), b.Slug) COLLATE Latin1_General_100_CI_AI_SC) > 0)
        """;

    internal const string Trefferfolge = """
                  CASE
                      WHEN CHARINDEX(@Suchtext, b.Titel COLLATE Latin1_General_100_CI_AI_SC) = 1
                        OR CHARINDEX(@Suchtext, CONVERT(NVARCHAR(40), b.Slug) COLLATE Latin1_General_100_CI_AI_SC) = 1
                      THEN 0
                      ELSE 1
                  END,
                  b.Titel COLLATE Latin1_General_100_CI_AI_SC,
                  b.Id
        """;

    private const string TrefferUndReihenfolge = Treffer + "\nORDER BY " + Trefferfolge + "\n" + """
        OFFSET @Ueberspringen ROWS
         FETCH NEXT @BoardsMitFortsetzung ROWS ONLY;
        """;

    private static readonly string SucheFuerSuperadmin = Auswahlspalten + "\n" + Sichtbarkeitsfilter.QuelleFuerSuperadmin + "\n" + TrefferUndReihenfolge;
    private static readonly string SucheMitBoardrecht = Auswahlspalten + "\n" + Sichtbarkeitsfilter.QuelleMitBoardrecht + "\n" + TrefferUndReihenfolge;
    private readonly SqlZugriff _sql = new();

    public async Task<Trefferseite> SucheAsync(AngemeldeterBenutzer benutzer, string suchtext, int seite, int proSeite, CancellationToken ct)
    {
        var abfrage = SucheMitBoardrecht;
        if (benutzer.IstSuperadmin)
        {
            abfrage = SucheFuerSuperadmin;
        }

        var ueberspringen = (long)(seite - 1) * proSeite;
        Abfrageparameter[] parameter =
        [
            .. Sichtbarkeitsfilter.Parameter(benutzer), new("@Suchtext", suchtext),
            new("@Ueberspringen", ueberspringen), new("@BoardsMitFortsetzung", proSeite + 1)
        ];
        return await _sql.MitVerbindungAsync(verbindung,
            sql => LiesMitZeilenzahlAsync(sql, abfrage, parameter, proSeite, ct), ct);
    }

    private static async Task<Trefferseite> LiesMitZeilenzahlAsync(SqlVerbindung sql, string abfrage, Abfrageparameter[] parameter,
        int proSeite, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var zeilen = await sql.LiesAsync(abfrage, parameter, LiesTreffer, ct);
        return new Trefferseite(zeilen, proSeite, sql.GelieferteZeilen());
    }

    private static Boardtreffer LiesTreffer(SqlDataReader leser) => new(leser.GetString(0), leser.GetString(1));
}

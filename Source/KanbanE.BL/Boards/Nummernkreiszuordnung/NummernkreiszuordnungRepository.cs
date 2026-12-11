using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Nummernkreiszuordnung;

// Das Topic Boards schreibt Board.StandardNummernkreisId allein; Nummernkreis wird hier nur gelesen (ADR-0061 Entscheidung 6).
internal sealed class NummernkreiszuordnungRepository
{
    // Die Board-Zeile zuerst und gesperrt: zwei gleichzeitige Umstellungen laufen hintereinander, die jüngere sieht den Kreis der älteren als „alt“.
    private static readonly string SperreBoard = $$"""
        SELECT b.Id, b.Slug, b.StandardNummernkreisId
          FROM dbo.Board b WITH (UPDLOCK, ROWLOCK)
         WHERE b.Slug = CONVERT(VARCHAR(40), @Slug)
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private const string LiesGlobalenKreis = """
        SELECT k.Id, k.Art, k.Kennung, k.Letzte
          FROM dbo.Nummernkreis k
         WHERE k.Art = 'global'
           AND k.Kennung COLLATE Latin1_General_100_BIN2_UTF8 = CONVERT(VARCHAR(8), @Praefix) COLLATE Latin1_General_100_BIN2_UTF8;
        """;

    private const string LiesEigenenKreis = """
        SELECT k.Id, k.Art, k.Kennung, k.Letzte
          FROM dbo.Nummernkreis k
         WHERE k.Art = 'eigen'
           AND k.Kennung = @Slug;
        """;

    private static readonly string LiesGlobaleKreiseMitBoardzahl = $$"""
        SELECT k.Id, k.Kennung, k.Letzte,
               (
                   SELECT COUNT(*)
                     FROM dbo.Board b
                    WHERE b.StandardNummernkreisId = k.Id
                      AND {{Boardzustand.NichtGeloescht("b")}}
               ) AS BoardZahl
          FROM dbo.Nummernkreis k
         WHERE k.Art = 'global'
         ORDER BY k.Kennung COLLATE Latin1_General_100_BIN2_UTF8;
        """;

    // Eine Abfrage für die Seite der Boards aller Kreise: die Arbeit hängt nicht von der Zahl der Kreise oder Boards ab.
    private static readonly string LiesBoardseiteJeKreis = $$"""
        SELECT x.KreisId, x.Slug, x.Titel
          FROM
               (
                   SELECT b.StandardNummernkreisId AS KreisId, b.Slug, b.Titel,
                          ROW_NUMBER() OVER (PARTITION BY b.StandardNummernkreisId ORDER BY b.Titel, b.Id) AS Rang
                     FROM dbo.Board b
                     JOIN dbo.Nummernkreis k ON k.Id = b.StandardNummernkreisId
                    WHERE k.Art = 'global'
                      AND {{Boardzustand.NichtGeloescht("b")}}
               ) x
         WHERE x.Rang > @Von
           AND x.Rang <= @Bis
         ORDER BY x.KreisId, x.Rang;
        """;

    public async Task<Zuordnungsboard?> SperreBoardAsync(SqlTransaktion transaktion, string slug, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Slug", slug)];
        var boards = await transaktion.LiesAsync(SperreBoard, parameter,
            leser => new Zuordnungsboard(leser.GetInt32(0), leser.GetString(1), leser.GetInt32(2)), ct);
        return boards.SingleOrDefault();
    }

    public async Task<Zuordnungsziel?> LiesGlobalenAsync(SqlTransaktion transaktion, string praefix, CancellationToken ct)
    {
        var istGueltig = Nummernkreispraefix.IstGueltig(praefix);
        if (!istGueltig)
        {
            return null;
        }

        Abfrageparameter[] parameter = [new("@Praefix", praefix)];
        var ziele = await transaktion.LiesAsync(LiesGlobalenKreis, parameter, LiesZiel, ct);
        return ziele.SingleOrDefault();
    }

    public async Task<Zuordnungsziel?> LiesEigenenAsync(SqlTransaktion transaktion, string slug, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Slug", slug)];
        var ziele = await transaktion.LiesAsync(LiesEigenenKreis, parameter, LiesZiel, ct);
        return ziele.SingleOrDefault();
    }

    public async Task<IReadOnlyList<Nummernkreiszeile>> LiesGlobaleMitBoardsAsync(SqlVerbindung verbindung, int boardseite, int boardsJeSeite, CancellationToken ct)
    {
        var kreise = await verbindung.LiesAsync(LiesGlobaleKreiseMitBoardzahl, [],
            leser => (Id: leser.GetInt32(0), Praefix: leser.GetString(1), Letzte: leser.GetInt64(2), BoardZahl: leser.GetInt32(3)), ct);
        Abfrageparameter[] parameter = [new("@Von", (boardseite - 1) * boardsJeSeite), new("@Bis", boardseite * boardsJeSeite)];
        var boards = await verbindung.LiesAsync(LiesBoardseiteJeKreis, parameter,
            leser => (KreisId: leser.GetInt32(0), Board: new Kreisboard(leser.GetString(1), leser.GetString(2))), ct);
        var boardsJeKreis = boards.ToLookup(zeile => zeile.KreisId, zeile => zeile.Board);
        return [.. kreise.Select(kreis => new Nummernkreiszeile(kreis.Praefix, kreis.Letzte, kreis.BoardZahl, [.. boardsJeKreis[kreis.Id]]))];
    }

    private static Zuordnungsziel LiesZiel(SqlDataReader leser)
    {
        var sicht = new Nummernkreissicht(Nummernkreisarten.Aus(leser.GetString(1)), leser.GetString(2), leser.GetInt64(3) + 1);
        return new Zuordnungsziel(leser.GetInt32(0), sicht);
    }
}

using System.Data.Common;
using System.Text.Json;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Klassenvorgabe.Boardklassen;

// Der eine SQL-Baustein „wirksame Klassen von Boards“ (ADR-0082 Entscheidung 3, N1): für jedes Board der Liste die Quelle aus der Spalte der Wahlzeile und die Zeilen,
// die für es gelten — die eigenen mit Wahlzeile, sonst die Vorgabe der Instanz — in einer Anweisung (unter RCSI in sich gleich alt). Alle Leser der wirksamen Klassen
// (Board-Antwort, Prüfung beim Ändern, wählbare Klassen, Klasse der Aufgabe) lesen hier, nie dbo.Klassenvorgabe oder dbo.BoardKlasse selbst.
// Als Text für eine CTE-Liste (`WITH <Baustein> SELECT …`), weil Aufgabenfelder und Klassenprüfung ihn in ihre eigene Anweisung einsetzen; kein View (das Haus hat keine).
internal static class WirksameKlassen
{
    public const string Parametername = "@Boards";

    // Spalten: Ordnung (Stelle des Boards in der Liste), BoardId, Quelle, KlasseId, Schluessel, Bezeichnung, Farbe, Position — ohne Klasse (NULL) bei leerer Liste.
    public const string Baustein = """
        Boardliste AS
        (
            SELECT CAST(j.[key] AS INT) AS Ordnung, CAST(j.[value] AS INT) AS BoardId
              FROM OPENJSON(@Boards) j
        ),
        Wirksam AS
        (
            SELECT b.Ordnung, b.BoardId, w.Quelle AS Quelle, k.Id AS KlasseId, k.Schluessel AS Schluessel,
                   bk.Bezeichnung AS Bezeichnung, bk.Farbe AS Farbe, bk.Position AS Position
              FROM Boardliste              b
              JOIN dbo.BoardKlassenwahl    w  ON w.BoardId = b.BoardId
              LEFT JOIN dbo.BoardKlasse    bk ON bk.BoardId = b.BoardId
              LEFT JOIN dbo.Klasse         k  ON k.Id = bk.KlasseId
            UNION ALL
            SELECT b.Ordnung, b.BoardId, 'vorgabe', k.Id, k.Schluessel, v.Bezeichnung, v.Farbe, v.Position
              FROM Boardliste              b
              LEFT JOIN dbo.Klassenvorgabe v ON 1 = 1
              LEFT JOIN dbo.Klasse         k ON k.Id = v.KlasseId
             WHERE NOT EXISTS
                   (
                       SELECT 1
                         FROM dbo.BoardKlassenwahl w
                        WHERE w.BoardId = b.BoardId
                   )
        )
        """;

    private const string LiesAlle = $"""
        WITH {Baustein}
        SELECT Ordnung, BoardId, Quelle, KlasseId, Schluessel, Bezeichnung, Farbe, Position
          FROM Wirksam
         ORDER BY Ordnung, Position;
        """;

    // Die Frage „kennt der Aufrufer diese Klasse“ für den Filter der Aufgabenliste (ADR-0097 Entscheidung 6, Angriffsmatrix I0035 D6): bekannt ist ein Schlüssel nur, wenn die
    // Vorgabe der Instanz ihn führt oder ein aktives Board, das der Aufrufer sieht (Parameter von Sichtbarkeitsfilter.Parameter). Ein Schlüssel in dbo.Klasse, den nur ein
    // verborgenes Board eingeführt hat, antwortet wie einer, den es nirgends gibt. Der Wert steht im Parameter; der Text kennt nur dessen Namen.
    public static string Bekannt(string schluesselParameter) => $$"""
        EXISTS
            (
                SELECT 1
                  FROM dbo.Klasse k
                 WHERE k.Schluessel = {{schluesselParameter}}
                   AND (EXISTS (SELECT 1 FROM dbo.Klassenvorgabe kv WHERE kv.KlasseId = k.Id)
                        OR EXISTS
                           (
                               SELECT 1
                                 FROM dbo.BoardKlasse bk
                                 JOIN dbo.Board       b ON b.Id = bk.BoardId
                                WHERE bk.KlasseId = k.Id
                                  AND {{Boardzustand.Aktiv("b")}}
                                  AND {{Sichtbarkeitsfilter.BoardBIstSichtbar}}
                           ))
            )
        """;

    // Ohne Board (der Superadmin an einer Aufgabe ohne Platz) gilt wie bisher die Vorgabe: Board 0 gibt es nicht und hat keine Wahlzeile.
    public static Abfrageparameter[] Parameter(IEnumerable<int> boards)
    {
        var liste = boards.ToList();
        var hatBoards = liste.Count > 0;
        if (!hatBoards)
        {
            liste.Add(0);
        }

        return [new(Parametername, JsonSerializer.Serialize(liste))];
    }

    public static Task<IReadOnlyList<WirksameListe>> LiesAsync(SqlVerbindung sql, IReadOnlyList<int> boards, CancellationToken ct) =>
        LiesAnAsync(boards, async () => await sql.LiesAsync(LiesAlle, Parameter(boards), LiesZeile, ct));

    public static Task<IReadOnlyList<WirksameListe>> LiesAsync(SqlTransaktion tx, IReadOnlyList<int> boards, CancellationToken ct) =>
        LiesAnAsync(boards, async () => await tx.LiesAsync(LiesAlle, Parameter(boards), LiesZeile, ct));

    private static async Task<IReadOnlyList<WirksameListe>> LiesAnAsync(IReadOnlyList<int> boards, Func<Task<List<Wirkungszeile>>> lies)
    {
        var hatBoards = boards.Count > 0;
        if (!hatBoards)
        {
            return [];
        }

        var zeilen = await lies();
        return Gruppiere(zeilen);
    }

    private static IReadOnlyList<WirksameListe> Gruppiere(List<Wirkungszeile> zeilen)
    {
        var listen = new List<WirksameListe>();
        foreach (var gruppe in zeilen.GroupBy(zeile => zeile.Ordnung))
        {
            var erste = gruppe.First();
            var klassen = gruppe.Where(zeile => zeile.KlasseId is not null)
                .Select(zeile => new WirksameKlasse(zeile.KlasseId!.Value, zeile.Schluessel!, zeile.Bezeichnung!, zeile.Farbe!))
                .ToList();
            listen.Add(new WirksameListe(erste.BoardId, QuelleAus(erste.Quelle), klassen));
        }

        return listen;
    }

    private static Wirkungszeile LiesZeile(DbDataReader leser)
    {
        var hatKlasse = !leser.IsDBNull(3);
        return new Wirkungszeile(leser.GetInt32(0), leser.GetInt32(1), leser.GetString(2),
            hatKlasse ? leser.GetInt32(3) : null, hatKlasse ? leser.GetString(4) : null, hatKlasse ? leser.GetString(5) : null,
            hatKlasse ? leser.GetString(6) : null);
    }

    private static Klassenquelle QuelleAus(string wort) => Klassenquellen.Lies(wort) ?? throw new InvalidOperationException("Die Quelle der Klassen in der Datenbank ist unbekannt.");

    private sealed record Wirkungszeile(int Ordnung, int BoardId, string Quelle, int? KlasseId, string? Schluessel, string? Bezeichnung, string? Farbe);
}

// Die wirksame Liste eines Boards mit ihrer Quelle; die Klassen tragen die Identität (KlasseId) für Prüfung und Verlauf.
internal sealed record WirksameListe(int BoardId, Klassenquelle Quelle, IReadOnlyList<WirksameKlasse> Klassen);

internal sealed record WirksameKlasse(int KlasseId, string Schluessel, string Bezeichnung, string Farbe);

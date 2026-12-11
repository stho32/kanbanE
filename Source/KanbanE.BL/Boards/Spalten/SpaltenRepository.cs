using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Spalten;

// Die einzige Änderungsstelle von dbo.Spalte nach dem Anlegen eines Boards (BoardRepository legt die Spalten mit dem Board an). Position ist
// nach jedem Schreiben dicht 1…n; die Folge schreibt eine mengenorientierte Anweisung, deren Zahl nicht von der Spaltenzahl abhängt.
internal sealed class SpaltenRepository
{
    private static readonly string SperreBoardzeile = $$"""
        SELECT Id
          FROM dbo.Board b WITH (UPDLOCK, ROWLOCK)
         WHERE Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private const string LiesAktive = """
        SELECT Id, Name, Position
          FROM dbo.Spalte
         WHERE BoardId = @BoardId
           AND EntferntAm IS NULL
         ORDER BY Position;
        """;

    private const string FuegeAmEndeEin = """
        INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             OUTPUT INSERTED.Id
             SELECT @BoardId, @Name, ISNULL(MAX(Position), 0) + 1, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId
               FROM dbo.Spalte
              WHERE BoardId = @BoardId
                AND EntferntAm IS NULL;
        """;

    private const string SetzeName = """
        UPDATE dbo.Spalte
           SET Name = @Name,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    // Alle Positionen aus der Folge in einer Anweisung; „key“ von OPENJSON ist der Index der Folge. Nur geänderte Zeilen werden geschrieben.
    private const string SetzeFolge = """
        UPDATE s
           SET Position = f.Rang,
               GeaendertAm = CASE
                                 WHEN s.Id = @BewegteId
                                 THEN @Jetzt
                                 ELSE s.GeaendertAm
                             END,
               GeaendertVonBenutzerId = CASE
                                            WHEN s.Id = @BewegteId
                                            THEN @BenutzerId
                                            ELSE s.GeaendertVonBenutzerId
                                        END
          FROM dbo.Spalte s
          JOIN (SELECT CAST(j.[key] AS INT) + 1 AS Rang, CAST(j.value AS INT) AS Id
                  FROM OPENJSON(@Folge) j) f ON f.Id = s.Id
         WHERE s.BoardId = @BoardId
           AND s.EntferntAm IS NULL
           AND s.Position <> f.Rang;
        """;

    // X auf der Spaltenzeile, nicht U: U verträgt die Lesesperre (HOLDLOCK) der Schreiber von Karten, das Entfernen würde nicht warten (ADR-0078 Entscheidung 5).
    private const string SperreSpalteZumEntfernen = """
        SELECT Id, Name
          FROM dbo.Spalte WITH (XLOCK, ROWLOCK, HOLDLOCK)
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    private const string MarkiereEntfernt = """
        UPDATE dbo.Spalte
           SET EntferntAm = @Jetzt,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @SpalteId
           AND BoardId = @BoardId
           AND EntferntAm IS NULL;
        """;

    internal async Task<bool> SperreBoardAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var boards = await tx.LiesAsync(SperreBoardzeile, [new("@BoardId", boardId)], leser => leser.GetInt32(0), ct);
        return boards.Count == 1;
    }

    internal async Task<IReadOnlyList<Aktivespalte>> LiesAktiveAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        await tx.LiesAsync(LiesAktive, [new("@BoardId", boardId)], LiesSpalte, ct);

    internal async Task<int> FuegeAmEndeEinAsync(SqlTransaktion tx, int boardId, string name, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@Name", name), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var ids = await tx.LiesAsync(FuegeAmEndeEin, parameter, leser => leser.GetInt32(0), ct);
        return ids.Single();
    }

    internal async Task BenenneAsync(SqlTransaktion tx, int boardId, int spalteId, string name, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
            [new("@BoardId", boardId), new("@SpalteId", spalteId), new("@Name", name), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var geaendert = await tx.FuehreAusAsync(SetzeName, parameter, ct);
        Erwarte(geaendert, "Das Umbenennen");
    }

    internal async Task SetzeFolgeAsync(SqlTransaktion tx, int boardId, Spaltenfolge folge, int bewegteId, int benutzerId, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BoardId", boardId), new("@Folge", System.Text.Json.JsonSerializer.Serialize(folge.Ids)), new("@BewegteId", bewegteId),
            new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)
        ];
        await tx.FuehreAusAsync(SetzeFolge, parameter, ct);
    }

    internal async Task<string?> SperreZumEntfernenAsync(SqlTransaktion tx, int boardId, int spalteId, CancellationToken ct)
    {
        var namen = await tx.LiesAsync(SperreSpalteZumEntfernen, [new("@BoardId", boardId), new("@SpalteId", spalteId)], leser => leser.GetString(1), ct);
        return namen.SingleOrDefault();
    }

    internal async Task MarkiereEntferntAsync(SqlTransaktion tx, int boardId, int spalteId, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@BoardId", boardId), new("@SpalteId", spalteId), new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)];
        var geaendert = await tx.FuehreAusAsync(MarkiereEntfernt, parameter, ct);
        Erwarte(geaendert, "Das Entfernen");
    }

    internal async Task<int> ZaehleAsync(SqlTransaktion tx, Spaltenverweis verweis, int spalteId, CancellationToken ct)
    {
        var zahlen = await tx.LiesAsync(verweis.Zaehlanweisung, [new("@SpalteId", spalteId)], leser => leser.GetInt32(0), ct);
        return zahlen.Single();
    }

    private static void Erwarte(int geaendert, string handlung)
    {
        if (geaendert != 1)
        {
            throw new InvalidOperationException($"{handlung} sollte genau eine Spalte ändern, es waren {geaendert}.");
        }
    }

    private static Aktivespalte LiesSpalte(SqlDataReader leser) => new(leser.GetInt32(0), leser.GetString(1), leser.GetInt32(2));
}

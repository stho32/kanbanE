using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Berichtsbasis;

// Die eine Lesestelle der Berichtsbasis (ADR-0085 Entscheidung 4): wer wissen will, ab wann ein Board-Bericht rechnet und welche Spalte als erledigt zählt, fragt hier — Burndown,
// Durchsatz und Fever-Chart, die Einrichtungsseite und der Lese-Weg. Kein Bericht speichert eine Kopie von RechnenAb oder ErledigtSpalteId. Eine einzige Anweisung: die Zeile der Einstellung
// (LEFT JOIN, fehlt sie, gilt „keine Wahl“), die abgeleitete Abschlussspalte und der Name der wirksamen Spalte; die Zahl der Anweisungen hängt nicht von der Zahl der Spalten ab.
public sealed class Boardberichtsbasis(string verbindung)
{
    private const string LiesStand = """
        SELECT bb.RechnenAb, w.Id, w.Name, bb.ErledigtSpalteId, a.Id
          FROM dbo.Board b
          CROSS APPLY (SELECT TOP (1) s.Id
                         FROM dbo.Spalte s
                        WHERE s.BoardId = b.Id
                          AND s.EntferntAm IS NULL
                        ORDER BY s.Position DESC) a
          LEFT JOIN dbo.BoardBerichtsbasis bb ON bb.BoardId = b.Id
          JOIN dbo.Spalte w ON w.Id = ISNULL(bb.ErledigtSpalteId, a.Id)
         WHERE b.Id = @BoardId;
        """;

    private readonly SqlZugriff _sql = new();

    // null: das Board gibt es nicht (oder es hat keine aktive Spalte). Das Recht, das Board zu sehen, prüft der Aufrufer.
    public async Task<Berichtsbasisstand?> LiesAsync(int boardId, CancellationToken ct = default)
    {
        var staende = await _sql.MitVerbindungAsync(verbindung, sql => sql.LiesAsync(LiesStand, [new("@BoardId", boardId)], Lies, ct), ct);
        return staende.SingleOrDefault();
    }

    internal static async Task<Berichtsbasisstand?> LiesAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var staende = await tx.LiesAsync(LiesStand, [new("@BoardId", boardId)], Lies, ct);
        return staende.SingleOrDefault();
    }

    private static Berichtsbasisstand Lies(Microsoft.Data.SqlClient.SqlDataReader leser)
    {
        DateOnly? rechnenAb = null;
        if (!leser.IsDBNull(0))
        {
            rechnenAb = DateOnly.FromDateTime(leser.GetDateTime(0));
        }

        var istGesetzt = !leser.IsDBNull(3);
        return new Berichtsbasisstand(rechnenAb, leser.GetInt32(1), leser.GetString(2), istGesetzt, leser.GetInt32(4));
    }
}

using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Bis I0129 legt nur die Testumgebung eine vorhandene Aufgabe zusätzlich auf ein zweites Board.
internal static class Zweitplatz
{
    private const string PlatziereAuch = """
        INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
             SELECT b.Id, s.Id, 1048576, @AufgabeId
               FROM dbo.Board  b
               JOIN dbo.Spalte s ON s.BoardId = b.Id
              WHERE b.Slug = @Slug
                AND s.Name = @Spalte;
        """;

    // Der Platz über die Folge der Platzierung (dbo.PlatzOben), wie die Anwendung ihn vergibt: ein fester Wert kollidiert mit PK_Platz, sobald das Board schon einen Platz an
    // dieser Stelle hat (Angriffsmatrix I0260, Entscheidung 3).
    private const string PlatziereObenAuch = """
        INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
             SELECT b.Id, s.Id, NEXT VALUE FOR dbo.PlatzOben, @AufgabeId
               FROM dbo.Board  b
               JOIN dbo.Spalte s ON s.BoardId = b.Id
              WHERE b.Slug = @Slug
                AND s.Name = @Spalte;
        """;

    private const string VerlasseBoard = """
        DELETE p
          FROM dbo.Platz p
          JOIN dbo.Board b ON b.Id = p.BoardId
         WHERE p.AufgabeId = @AufgabeId
           AND b.Slug = @Slug;
        """;

    public static async Task PlatziereObenAuchAsync(string verbindungszeichenfolge, Guid aufgabe, string slug, string spalte) =>
        await FuehreAusAsync(verbindungszeichenfolge, PlatziereObenAuch, aufgabe, slug, spalte, $"zweiter Platz auf {slug} über dbo.PlatzOben");

    // Verschieben zwischen Boards kennt die API noch nicht (bis I0129): die Aufgabe verlässt das Board und liegt danach nur auf dem Ziel.
    public static async Task VerschiebeAsync(string verbindungszeichenfolge, Guid aufgabe, string vonSlug, string nachSlug, string nachSpalte)
    {
        await FuehreAusAsync(verbindungszeichenfolge, PlatziereObenAuch, aufgabe, nachSlug, nachSpalte, $"Platz auf {nachSlug}");
        await FuehreAusAsync(verbindungszeichenfolge, VerlasseBoard, aufgabe, vonSlug, null, $"Platz auf {vonSlug} entfernt");
    }

    private static async Task FuehreAusAsync(string verbindungszeichenfolge, string sql, Guid aufgabe, string slug, string? spalte, string beschreibung)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Slug", slug);
        if (spalte is not null)
        {
            befehl.Parameters.AddWithValue("@Spalte", spalte);
        }

        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1), beschreibung);
    }

    public static async Task PlatziereAuchAsync(string verbindungszeichenfolge, Guid aufgabe, string slug, string spalte)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = PlatziereAuch;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Spalte", spalte);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1), $"zweiter Platz auf {slug}");
    }

}

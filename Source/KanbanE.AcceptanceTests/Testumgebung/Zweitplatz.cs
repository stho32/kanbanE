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

using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Fremdtext in Namen, die die Anwendung so nicht anlegen lässt: die Testumgebung setzt Spalten- und Boardnamen direkt.
internal static class Spaltenbenennung
{
    private const string BenenneSpalte = """
        UPDATE s
           SET s.Name = @Neu
          FROM dbo.Spalte s
          JOIN dbo.Board  b ON b.Id = s.BoardId
         WHERE b.Slug = @Slug
           AND s.Name = @Bisher;
        """;

    private const string BenenneBoard = """
        UPDATE dbo.Board
           SET Titel = @Neu
         WHERE Slug = @Slug;
        """;

    public static async Task BenenneBoardAsync(string verbindungszeichenfolge, string slug, string neu)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = BenenneBoard;
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Neu", neu);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1));
    }

    public static async Task BenenneAsync(string verbindungszeichenfolge, string slug, string bisher, string neu)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = BenenneSpalte;
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Bisher", bisher);
        befehl.Parameters.AddWithValue("@Neu", neu);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1));
    }
}

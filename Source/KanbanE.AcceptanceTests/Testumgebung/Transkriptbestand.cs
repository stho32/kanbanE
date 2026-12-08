using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Hilfe der Testumgebung für das Gegeben „Das Board hat den eigenen Wert …“: bis I0082 („Transkripte erfassen“ je Board) gibt es keinen Weg der Anwendung, ihn zu setzen.
// Die Hilfe schreibt die Zeile direkt und wird mit I0082 durch dessen Weg ersetzt (R00098, PO 2026-12-08).
internal static class Transkriptbestand
{
    public static async Task SetzeBoardwertAsync(string verbindungszeichenfolge, string slug, bool erfassen)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 SELECT bo.Id, @Erfassen, SYSDATETIMEOFFSET(), be.Id
                   FROM dbo.Board    bo
                  CROSS JOIN dbo.Benutzer be
                  WHERE bo.Slug = @Slug
                    AND be.IstSuperadmin = 1;
            """;
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Erfassen", erfassen);
        var geschrieben = await befehl.ExecuteNonQueryAsync();
        Assert.That(geschrieben, Is.EqualTo(1), "die Hilfe hat genau eine Zeile für das Board geschrieben");
    }

    // „Zustand unverändert“: die ganze Zeile der Vorgabe, Zeichen für Zeichen vergleichbar.
    public static async Task<string> VorgabezeileAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT(Id, '|', Erfassen, '|', ISNULL(FORMAT(GesetztAm, 'O'), 'leer'), '|', ISNULL(CONVERT(VARCHAR(20), GesetztVonBenutzerId), 'leer'))
              FROM dbo.Transkriptvorgabe;
            """;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }

    public static async Task<int> SuperadminIdAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Id FROM dbo.Benutzer WHERE IstSuperadmin = 1;";
        return (int)(await befehl.ExecuteScalarAsync())!;
    }
}

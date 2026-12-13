using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest die Verlaufszeilen und Bindungen eines Boards direkt aus der Test-Datenbank (Angriffsmatrix I0078 F, G). Nur Testumgebung.
internal static class Bindungsbestand
{
    // Die Ereignisse der Anwendungsbindung als Text „Art|alt|neu“, in der Reihenfolge ihres Entstehens.
    public static async Task<string> EreignisseAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT STRING_AGG(CONCAT(Art, '|', ISNULL(AlterWert, ''), '|', ISNULL(NeuerWert, '')) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE Art LIKE 'board.anwendung-%';
            """;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }
}

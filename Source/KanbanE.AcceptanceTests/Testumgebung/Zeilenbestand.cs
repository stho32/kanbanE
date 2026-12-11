using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// „Nichts geschrieben“: die Zahl der Zeilen aller Tabellen, gezählt über sys.tables (nicht über eine Liste), und die Zeilen der Spalten samt Audit.
internal static class Zeilenbestand
{
    public static async Task<string> AllerTabellenAsync(string verbindungszeichenfolge)
    {
        const string sql = """
            SELECT STRING_AGG(CONCAT(t.name, ':', p.rows), N',') WITHIN GROUP (ORDER BY t.name)
              FROM sys.tables t
              JOIN sys.partitions p ON p.object_id = t.object_id
                                   AND p.index_id IN (0, 1);
            """;
        return await LiesAsync(verbindungszeichenfolge, sql);
    }

    public static async Task<string> DerSpaltenAsync(string verbindungszeichenfolge)
    {
        const string sql = """
            SELECT STRING_AGG(CONCAT(Id, ',', BoardId, ',', Name, ',', Position, ',', GeaendertAm, ',', GeaendertVonBenutzerId, ',', ISNULL(CONVERT(NVARCHAR(40), EntferntAm), N'-')), N';')
                   WITHIN GROUP (ORDER BY Id)
              FROM dbo.Spalte;
            """;
        return await LiesAsync(verbindungszeichenfolge, sql);
    }

    private static async Task<string> LiesAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }
}

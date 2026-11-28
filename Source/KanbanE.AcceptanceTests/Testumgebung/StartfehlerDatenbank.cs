using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class StartfehlerDatenbank
{
    public static async Task LegeJournalOhneDauerMsAnAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            CREATE TABLE dbo.Schemamigration
            (
                Id            INT            NOT NULL PRIMARY KEY,
                Name          NVARCHAR(200)  NOT NULL,
                Pruefsumme    CHAR(64)       NOT NULL,
                EingespieltAm DATETIMEOFFSET NOT NULL
            );
            """;
        await befehl.ExecuteNonQueryAsync();
    }

    public static async Task<int> ZaehleTabellenAsync(string verbindungszeichenfolge)
    {
        return await LiesAnzahlAsync(verbindungszeichenfolge, """
            SELECT COUNT(*)
              FROM sys.tables;
            """);
    }

    public static async Task<int> ZaehleJournalzeilenAsync(string verbindungszeichenfolge)
    {
        return await LiesAnzahlAsync(verbindungszeichenfolge, """
            SELECT COUNT(*)
              FROM dbo.Schemamigration;
            """);
    }

    private static async Task<int> LiesAnzahlAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        var anzahl = await befehl.ExecuteScalarAsync();
        if (anzahl is not int zahl)
        {
            throw new InvalidOperationException("Zählung fehlt.");
        }

        return zahl;
    }
}

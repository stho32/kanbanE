using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal static class Datenbank
{
    public static async Task FuehreAusAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        await befehl.ExecuteNonQueryAsync();
    }

    public static async Task<object?> LiesWertAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return await befehl.ExecuteScalarAsync();
    }

    public static async Task<int> ZaehleAsync(string verbindungszeichenfolge, string sql)
    {
        return (int)(await LiesWertAsync(verbindungszeichenfolge, sql) ?? 0);
    }
}

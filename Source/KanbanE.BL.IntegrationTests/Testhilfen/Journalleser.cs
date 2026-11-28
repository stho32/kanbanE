using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal static class Journalleser
{
    public static async Task<List<Journalzeile>> LiesAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT Id, Name, Pruefsumme, EingespieltAm
              FROM dbo.Schemamigration
             ORDER BY Id
            """;

        var zeilen = new List<Journalzeile>();
        try
        {
            await using var leser = await befehl.ExecuteReaderAsync();
            while (await leser.ReadAsync())
            {
                zeilen.Add(new Journalzeile(
                    leser.GetInt32(0),
                    leser.GetString(1),
                    leser.GetString(2),
                    leser.GetFieldValue<DateTimeOffset>(3)));
            }
        }
        catch (SqlException ausnahme) when (ausnahme.Number == 208)
        {
            return zeilen;
        }

        return zeilen;
    }
}

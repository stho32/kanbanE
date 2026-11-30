using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

internal static class Datenbankkatalog
{
    internal static async Task<(DateTime Serverzeit, IReadOnlyList<TestdatenbankEintrag> Datenbanken)> LesenAsync()
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT GETDATE();

            SELECT name, create_date
              FROM sys.databases;
            """;
        await using var zeilen = await befehl.ExecuteReaderAsync();
        await zeilen.ReadAsync();
        var serverzeit = zeilen.GetDateTime(0);
        await zeilen.NextResultAsync();
        var datenbanken = new List<TestdatenbankEintrag>();
        while (await zeilen.ReadAsync())
        {
            var name = zeilen.GetString(0);
            var istTestdatenbank = name.StartsWith(Testdatenbank.Praefix, StringComparison.Ordinal);
            if (istTestdatenbank)
            {
                datenbanken.Add(new TestdatenbankEintrag(name, zeilen.GetDateTime(1)));
            }
        }

        return (serverzeit, datenbanken);
    }
}

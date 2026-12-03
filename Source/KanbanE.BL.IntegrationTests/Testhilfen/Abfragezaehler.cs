using System.Collections.Immutable;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

// Zählt, wie oft SQL-Abfragen eines Musters in der eigenen Test-Datenbank gelaufen sind (Plan-Cache des Servers, je Datenbank): der
// „Abfragezähler“ der Angriffsmatrix I0201 auf Linie L1. Gemessen wird vorher und nachher; der Unterschied zählt.
internal sealed class Abfragezaehler(string verbindungszeichenfolge)
{
    public const string Kuerzelabfrage = "%DATALENGTH(@Kuerzel)%";
    public const string Register = "%Anwendungskuerzelregister%";
    public const string Herkunft = "%COUNT(DISTINCT AufgabeId)%";
    public const string Aufgabentexte = "%LOWER(a.Titel)%";
    public const string Infobereiche = "%LOWER(Text)%";

    private static readonly ImmutableArray<string> Muster = [Kuerzelabfrage, Register, Herkunft, Aufgabentexte, Infobereiche];

    private const string Zaehle = """
        SELECT COALESCE(SUM(qs.execution_count), 0)
          FROM sys.dm_exec_query_stats qs
         CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) t
         CROSS APPLY sys.dm_exec_plan_attributes(qs.plan_handle) pa
         WHERE pa.attribute = N'dbid'
           AND CONVERT(INT, pa.value) = DB_ID()
           AND t.text LIKE @Muster
           AND t.text NOT LIKE N'%dm_exec_query_stats%';
        """;

    public async Task<IReadOnlyDictionary<string, long>> MesseAsync()
    {
        var stand = new Dictionary<string, long>();
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        foreach (var muster in Muster)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = Zaehle;
            befehl.Parameters.AddWithValue("@Muster", muster);
            stand[muster] = Convert.ToInt64(await befehl.ExecuteScalarAsync());
        }

        return stand;
    }

    public static IReadOnlyDictionary<string, long> Unterschied(IReadOnlyDictionary<string, long> vorher, IReadOnlyDictionary<string, long> nachher) =>
        Muster.ToDictionary(muster => muster, muster => nachher[muster] - vorher[muster]);
}

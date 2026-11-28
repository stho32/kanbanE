using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

public sealed class SqlTransaktion
{
    private readonly SqlConnection _verbindung;
    private readonly SqlTransaction _transaktion;

    internal SqlTransaktion(SqlConnection verbindung, SqlTransaction transaktion)
    {
        _verbindung = verbindung;
        _transaktion = transaktion;
    }

    public async Task<int> FuehreAusAsync(string sql, IReadOnlyCollection<Abfrageparameter> parameter, CancellationToken ct)
    {
        await using var befehl = _verbindung.CreateCommand();
        befehl.Transaction = _transaktion;
        befehl.CommandText = sql;
        foreach (var eintrag in parameter)
        {
            befehl.Parameters.AddWithValue(eintrag.Name, eintrag.Wert);
        }

        return await befehl.ExecuteNonQueryAsync(ct);
    }
}

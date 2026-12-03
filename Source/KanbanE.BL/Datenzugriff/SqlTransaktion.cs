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
        await using var befehl = ErzeugeBefehl(sql, parameter);
        return await befehl.ExecuteNonQueryAsync(ct);
    }

    internal async Task<List<T>> LiesAsync<T>(string sql, IReadOnlyCollection<Abfrageparameter> parameter,
        Func<SqlDataReader, T> liesZeile, CancellationToken ct, int? befehlsfristInSekunden = null)
    {
        await using var befehl = ErzeugeBefehl(sql, parameter);
        if (befehlsfristInSekunden is int sekunden)
        {
            befehl.CommandTimeout = sekunden;
        }

        await using var leser = await befehl.ExecuteReaderAsync(ct);
        var zeilen = new List<T>();
        while (await leser.ReadAsync(ct))
        {
            zeilen.Add(liesZeile(leser));
        }

        return zeilen;
    }

    private SqlCommand ErzeugeBefehl(string sql, IReadOnlyCollection<Abfrageparameter> parameter)
    {
        var befehl = _verbindung.CreateCommand();
        befehl.Transaction = _transaktion;
        befehl.CommandText = sql;
        foreach (var eintrag in parameter)
        {
            befehl.Parameters.AddWithValue(eintrag.Name, eintrag.Wert);
        }

        return befehl;
    }
}

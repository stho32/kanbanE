using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

public sealed class SqlVerbindung : IAsyncDisposable
{
    private readonly SqlConnection _verbindung;
    private readonly string _verbindungszeichenfolge;

    internal SqlVerbindung(string verbindungszeichenfolge)
    {
        _verbindung = new SqlConnection(verbindungszeichenfolge);
        _verbindungszeichenfolge = verbindungszeichenfolge;
    }

    public async Task OeffnenAsync(CancellationToken ct)
    {
        await _verbindung.OpenAsync(ct);
    }

    internal void ZaehleGelieferteZeilen()
    {
        _verbindung.StatisticsEnabled = true;
    }

    internal long GelieferteZeilen()
    {
        var zaehler = _verbindung.RetrieveStatistics()["SelectRows"];
        if (zaehler is not long zeilen)
        {
            throw new InvalidOperationException("SqlClient liefert keinen Zähler der gelieferten Zeilen.");
        }

        return zeilen;
    }

    internal long GelieferteAbfragen()
    {
        var zaehler = _verbindung.RetrieveStatistics()["SelectCount"];
        if (zaehler is not long abfragen)
        {
            throw new InvalidOperationException("SqlClient liefert keinen Zähler der Abfragen.");
        }

        return abfragen;
    }

    // Jeder Befehl, auch Beginn und Ende einer Transaktion, ist eine Rundreise zum Server.
    internal long Serverrundreisen()
    {
        var zaehler = _verbindung.RetrieveStatistics()["ServerRoundtrips"];
        if (zaehler is not long rundreisen)
        {
            throw new InvalidOperationException("SqlClient liefert keinen Zähler der Rundreisen zum Server.");
        }

        return rundreisen;
    }

    public async Task<List<T>> LiesAsync<T>(string sql, IReadOnlyCollection<Abfrageparameter> parameter,
        Func<SqlDataReader, T> liesZeile, CancellationToken ct, int? befehlsfristInSekunden = null)
    {
        await using var befehl = ErzeugeBefehl(sql, parameter);
        if (befehlsfristInSekunden is int frist)
        {
            befehl.CommandTimeout = frist;
        }

        await using var leser = await befehl.ExecuteReaderAsync(ct);

        var zeilen = new List<T>();
        while (await leser.ReadAsync(ct))
        {
            zeilen.Add(liesZeile(leser));
        }

        return zeilen;
    }

    public async Task<int> FuehreAusAsync(string sql, IReadOnlyCollection<Abfrageparameter> parameter, CancellationToken ct)
    {
        await using var befehl = ErzeugeBefehl(sql, parameter);
        return await befehl.ExecuteNonQueryAsync(ct);
    }

    public async Task<T> InTransaktionAsync<T>(Func<SqlTransaktion, Task<T>> aktion, CancellationToken ct)
    {
        await using var transaktion = (SqlTransaction)await _verbindung.BeginTransactionAsync(ct);
        try
        {
            var ergebnis = await aktion(new SqlTransaktion(_verbindung, transaktion));
            await transaktion.CommitAsync(ct);
            return ergebnis;
        }
        catch
        {
            var istTransaktionNochOffen = transaktion.Connection is not null;
            if (istTransaktionNochOffen)
            {
                await transaktion.RollbackAsync(CancellationToken.None);
            }

            throw;
        }
    }

    internal string Fehlergrund(Exception fehler)
    {
        return SqlFehlertext.ErsteZeileOhneZugangsdaten(fehler, _verbindungszeichenfolge);
    }

    private SqlCommand ErzeugeBefehl(string sql, IReadOnlyCollection<Abfrageparameter> parameter)
    {
        var befehl = _verbindung.CreateCommand();
        befehl.CommandText = sql;
        foreach (var eintrag in parameter)
        {
            befehl.Parameters.AddWithValue(eintrag.Name, eintrag.Wert);
        }

        return befehl;
    }

    public async ValueTask DisposeAsync()
    {
        await _verbindung.DisposeAsync();
    }
}

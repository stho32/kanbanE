using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Hält die Tabelle dbo.Board gesperrt, bis die Sperre freigegeben wird: Jede Antwort, die dbo.Board anfasst, wartet so nachweislich auf die Datenbank.
// Seit ADR-0031 lesen Abfragen ohne Hinweis den bestätigten Stand und warten auf keine Zeilen- oder Tabellensperre mehr: Für sie hält
// HalteSchemaAsync die Schemasperre (Sch-M), auf die auch ein Leser unter Zeilenversionen wartet. Schreibende Antworten warten auf HalteAsync.
internal sealed class Boardsperre : IAsyncDisposable
{
    private readonly SqlConnection _verbindung;
    private readonly SqlTransaction _transaktion;

    private Boardsperre(SqlConnection verbindung, SqlTransaction transaktion)
    {
        _verbindung = verbindung;
        _transaktion = transaktion;
    }

    public static async Task<Boardsperre> HalteAsync(string verbindungszeichenfolge)
    {
        var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        var transaktion = (SqlTransaction)await verbindung.BeginTransactionAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.Transaction = transaktion;
        befehl.CommandText = "SELECT COUNT(*) FROM dbo.Board WITH (TABLOCKX, HOLDLOCK)";
        await befehl.ExecuteScalarAsync();
        return new Boardsperre(verbindung, transaktion);
    }

    public static async Task<Boardsperre> HalteSchemaAsync(string verbindungszeichenfolge)
    {
        var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        var transaktion = (SqlTransaction)await verbindung.BeginTransactionAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.Transaction = transaktion;
        befehl.CommandText = "ALTER TABLE dbo.Board WITH CHECK CHECK CONSTRAINT ALL";
        await befehl.ExecuteNonQueryAsync();
        return new Boardsperre(verbindung, transaktion);
    }

    public async ValueTask DisposeAsync()
    {
        await _transaktion.RollbackAsync();
        await _transaktion.DisposeAsync();
        await _verbindung.DisposeAsync();
    }
}

using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Zählt die Kanten der Abhängigkeiten und ihre Historienzeilen direkt in der Test-Datenbank, um „nichts geschrieben“ und „genau eine Zeile“ zu belegen (R00166, Angriffsmatrix I0109).
internal static class Kantenbestand
{
    public static Task<long> ZaehleAsync(string verbindungszeichenfolge, params string[] tabellen) =>
        LiesAsync(verbindungszeichenfolge, string.Join(" + ", tabellen.Select(tabelle => $"(SELECT COUNT_BIG(*) FROM {tabelle})")));

    public static Task<long> ZaehleWoAsync(string verbindungszeichenfolge, string tabelle, string bedingung) =>
        LiesAsync(verbindungszeichenfolge, $"(SELECT COUNT_BIG(*) FROM {tabelle} WHERE {bedingung})");

    // Sitzungen dieser Datenbank, die gerade auf eine Sperre warten (sys.dm_exec_requests, wait_type LCK_…): die Messgröße von K11.
    public static Task<long> SperrWartendeAsync(string verbindungszeichenfolge) =>
        LiesAsync(verbindungszeichenfolge, "(SELECT COUNT_BIG(*) FROM sys.dm_exec_requests WHERE database_id = DB_ID() AND wait_type LIKE 'LCK%')");

    // Hält die Wächterzeile der Abhängigkeiten auf einer eigenen Verbindung und Transaktion, bis sie freigegeben wird (K11, K3).
    public static async Task<Sperrhalter> HaeltDieSperreAsync(string verbindungszeichenfolge)
    {
        var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        var transaktion = verbindung.BeginTransaction();
        await using var befehl = verbindung.CreateCommand();
        befehl.Transaction = transaktion;
        befehl.CommandText = "SELECT Id FROM dbo.AbhaengigkeitSperre WITH (UPDLOCK, HOLDLOCK) WHERE Id = 1;";
        await befehl.ExecuteScalarAsync();
        return new Sperrhalter(verbindung, transaktion);
    }

    private static async Task<long> LiesAsync(string verbindungszeichenfolge, string ausdruck)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = new SqlCommand($"SELECT {ausdruck};", verbindung);
        return Convert.ToInt64(await befehl.ExecuteScalarAsync());
    }
}

internal sealed class Sperrhalter(SqlConnection verbindung, SqlTransaction transaktion) : IAsyncDisposable
{
    public Task GibFreiAsync() => transaktion.CommitAsync();

    public async ValueTask DisposeAsync()
    {
        await transaktion.DisposeAsync();
        await verbindung.DisposeAsync();
    }
}

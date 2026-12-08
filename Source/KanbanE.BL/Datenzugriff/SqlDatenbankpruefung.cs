using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Datenzugriff;

// `SELECT 1` über eine eigene Verbindung: nur das beweist, dass Anmeldung und Netz tragen (ADR-0058).
internal sealed class SqlDatenbankpruefung(string verbindungszeichenfolge) : IDatenbankpruefung
{
    private const int Fristinsekunden = 3;

    private readonly string _verbindungszeichenfolge = MitFristen(verbindungszeichenfolge);

    public async Task PruefeAsync(CancellationToken ct)
    {
        await using var verbindung = new SqlConnection(_verbindungszeichenfolge);
        await verbindung.OpenAsync(ct);
        await using var befehl = BaueBefehl(verbindung);
        await befehl.ExecuteScalarAsync(ct);
    }

    // Verbindungszeit 3 s ohne Wiederholung, auch wenn die Zeichenfolge 15 s oder 1 s und Wiederholungen nennt.
    internal static string MitFristen(string verbindungszeichenfolge)
    {
        var aufbau = new SqlConnectionStringBuilder(verbindungszeichenfolge) { ConnectTimeout = Fristinsekunden, ConnectRetryCount = 0 };
        return aufbau.ConnectionString;
    }

    internal static SqlCommand BaueBefehl(SqlConnection verbindung)
    {
        var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT 1";
        befehl.CommandTimeout = Fristinsekunden;
        return befehl;
    }
}

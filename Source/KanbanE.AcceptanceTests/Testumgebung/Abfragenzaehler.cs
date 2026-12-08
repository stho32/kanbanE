using System.Data;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Zählt jede Abfrage, die der Server auf den Aufgaben-Tabellen (`dbo.Aufgabe…`) einer Test-Datenbank tatsächlich ausführt: eine Extended-Events-Sitzung auf
// genau dieser Datenbank hält jeden abgeschlossenen Aufruf und Stapel fest, auch wenn sein Plan nie in den Plan-Cache gelangt (`OPTION (RECOMPILE)`) oder
// schon wieder daraus verdrängt ist (Code-Review B4). Der Zähler liest über `master`, seine eigenen Abfragen laufen also nie in der Test-Datenbank.
// Die Sitzung gehört dem Zähler: `DisposeAsync` entfernt sie; Reste abgestürzter Läufe (Sitzung ohne Datenbank) räumt der nächste Start weg.
internal sealed class Abfragenzaehler : IAsyncDisposable
{
    private const string Fachlich = "%dbo.Aufgabe%";
    private readonly string _textmuster;

    // Die Ereignisse der Sitzung kommen erst nach der Zustellfrist im Ziel an; deshalb schreibt `StandAsync` eine Marke in die Test-Datenbank und liest erst,
    // wenn die Marke da ist (ein Speicherbereich: alles davor ist dann auch da).
    private static readonly TimeSpan Lesefrist = TimeSpan.FromSeconds(15);

    private readonly string _datenbankname;
    private readonly string _testdatenbank;
    private readonly string _sitzung;

    private Abfragenzaehler(string testdatenbankVerbindung, string datenbankname, string textmuster)
    {
        _textmuster = textmuster;
        _testdatenbank = testdatenbankVerbindung;
        _datenbankname = datenbankname;
        _sitzung = datenbankname;
    }

    // `textmuster` ist ein LIKE-Muster auf den Text der Abfrage; Vorgabe sind die Aufgaben-Tabellen.
    public static async Task<Abfragenzaehler> StarteAsync(string testdatenbankVerbindung, string textmuster = Fachlich)
    {
        var datenbankname = new SqlConnectionStringBuilder(testdatenbankVerbindung).InitialCatalog;
        var zaehler = new Abfragenzaehler(testdatenbankVerbindung, datenbankname, textmuster);
        await zaehler.RaeumeVerwaisteSitzungenAsync();
        await zaehler.LegeSitzungAnAsync();
        return zaehler;
    }

    // Die Zahl der bisher ausgeführten Aufrufe und Stapel, deren Text `dbo.Aufgabe…` nennt; die Differenz zweier Stände sind die Abfragen dazwischen.
    public async Task<long> StandAsync()
    {
        var marke = "xe-marke-" + Guid.NewGuid().ToString("N");
        await using (var verbindung = new SqlConnection(_testdatenbank))
        {
            await verbindung.OpenAsync();
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = $"SELECT N'{marke}'";
            await befehl.ExecuteScalarAsync();
        }

        var ende = DateTime.UtcNow + Lesefrist;
        while (true)
        {
            var (gesehen, anzahl) = await LiesAsync(marke);
            if (gesehen)
            {
                return anzahl;
            }

            if (DateTime.UtcNow > ende)
            {
                throw new TimeoutException($"Die Marke {marke} kam binnen {Lesefrist.TotalSeconds:0} s nicht in der Ereignissitzung an.");
            }

            await Task.Delay(100);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await LoescheSitzungAsync(verbindung, _sitzung);
    }

    private async Task<(bool Marke, long Anzahl)> LiesAsync(string marke)
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            WITH ziel AS
            (
                SELECT CAST(t.target_data AS XML) AS daten
                  FROM sys.dm_xe_sessions s
                  JOIN sys.dm_xe_session_targets t ON t.event_session_address = s.address
                 WHERE s.name = @sitzung
                   AND t.target_name = N'ring_buffer'
            ),
            texte AS
            (
                SELECT e.n.value('(data[@name="statement" or @name="batch_text"]/value)[1]', 'NVARCHAR(MAX)') AS text
                  FROM ziel
                 CROSS APPLY ziel.daten.nodes('/RingBufferTarget/event') e(n)
            )
            SELECT ISNULL(SUM(CASE WHEN text LIKE N'%' + @marke + N'%' THEN 1 ELSE 0 END), 0),
                   ISNULL(SUM(CASE WHEN text LIKE @fachlich THEN 1 ELSE 0 END), 0)
              FROM texte;
            """;
        befehl.Parameters.Add("@sitzung", SqlDbType.NVarChar, 128).Value = _sitzung;
        befehl.Parameters.Add("@marke", SqlDbType.NVarChar, 100).Value = marke;
        befehl.Parameters.Add("@fachlich", SqlDbType.NVarChar, 100).Value = _textmuster;
        await using var leser = await befehl.ExecuteReaderAsync();
        await leser.ReadAsync();
        return (Convert.ToInt64(leser.GetValue(0)) > 0, Convert.ToInt64(leser.GetValue(1)));
    }

    private async Task LegeSitzungAnAsync()
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            DECLARE @id INT = DB_ID(@datenbank);
            DECLARE @sql NVARCHAR(MAX) = N'CREATE EVENT SESSION ' + QUOTENAME(@sitzung) + N' ON SERVER
                ADD EVENT sqlserver.rpc_completed (SET collect_statement = (1) WHERE sqlserver.database_id = ' + CAST(@id AS NVARCHAR(10)) + N'),
                ADD EVENT sqlserver.sql_batch_completed (WHERE sqlserver.database_id = ' + CAST(@id AS NVARCHAR(10)) + N')
                ADD TARGET package0.ring_buffer (SET max_events_limit = 0, max_memory = 51200)
                WITH (MAX_DISPATCH_LATENCY = 1 SECONDS, MEMORY_PARTITION_MODE = NONE, EVENT_RETENTION_MODE = NO_EVENT_LOSS, STARTUP_STATE = OFF)';
            EXEC (@sql);
            SET @sql = N'ALTER EVENT SESSION ' + QUOTENAME(@sitzung) + N' ON SERVER STATE = START';
            EXEC (@sql);
            """;
        befehl.Parameters.Add("@datenbank", SqlDbType.NVarChar, 128).Value = _datenbankname;
        befehl.Parameters.Add("@sitzung", SqlDbType.NVarChar, 128).Value = _sitzung;
        await befehl.ExecuteNonQueryAsync();
    }

    private async Task RaeumeVerwaisteSitzungenAsync()
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var suche = verbindung.CreateCommand();
        suche.CommandText = "SELECT name FROM sys.server_event_sessions WHERE name LIKE @muster AND DB_ID(name) IS NULL";
        suche.Parameters.Add("@muster", SqlDbType.NVarChar, 128).Value = Testdatenbank.Praefix.Replace("_", "[_]", StringComparison.Ordinal) + "%";
        var verwaist = new List<string>();
        await using (var leser = await suche.ExecuteReaderAsync())
        {
            while (await leser.ReadAsync())
            {
                verwaist.Add(leser.GetString(0));
            }
        }

        foreach (var name in verwaist)
        {
            await LoescheSitzungAsync(verbindung, name);
        }
    }

    // Eigener Dispose und fremder Start können dieselbe Sitzung gleichzeitig löschen: Wer zu spät kommt, bekommt 15151 („Sitzung existiert nicht“) — die
    // Sitzung ist dann weg, das Ziel erreicht (Code-Review B6). Jeder andere Fehler bleibt ein Fehler.
    internal static async Task LoescheSitzungAsync(SqlConnection verbindung, string sitzung)
    {
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"DROP EVENT SESSION [{sitzung.Replace("]", "]]", StringComparison.Ordinal)}] ON SERVER;";
        try
        {
            await befehl.ExecuteNonQueryAsync();
        }
        catch (SqlException fehler) when (fehler.Number == SitzungExistiertNicht)
        {
        }
    }

    private const int SitzungExistiertNicht = 15151;
}

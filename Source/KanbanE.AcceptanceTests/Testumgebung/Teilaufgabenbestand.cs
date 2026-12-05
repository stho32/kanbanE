using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest Teilaufgaben und den Stand der Aufgabe direkt aus der Test-Datenbank, um „nichts geschrieben“ und „Stand unverändert“ zu belegen;
// viele Teilaufgaben stellt die Testumgebung in einem Zug her (der Schreibweg selbst ist anderswo geprüft).
internal static class Teilaufgabenbestand
{
    private const string LiesZeilen = """
        SELECT STRING_AGG(CAST(CONCAT(t.Position, N'|', LOWER(CONVERT(VARCHAR(36), t.Id)), N'|', t.Text, N'|', t.Erledigt, N'|', t.Version) AS NVARCHAR(MAX)), N'~')
               WITHIN GROUP (ORDER BY t.Position)
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.AufgabeId = @AufgabeId;
        """;

    // Alle Zeilen aller Aufgaben, die Historienzeilen zu Teilaufgaben und der Stand der Aufgabe: „unverändert“ ist ein Vergleich dieser Zeichenkette.
    private const string LiesAlles = """
        SELECT CONCAT(
                   (
                       SELECT STRING_AGG(CAST(CONCAT(t.AufgabeId, N'|', t.Id, N'|', t.Position, N'|', t.Text, N'|', t.Erledigt, N'|', t.Version) AS NVARCHAR(MAX)), N'~')
                              WITHIN GROUP (ORDER BY t.Id)
                         FROM dbo.AufgabeTeilaufgabe t
                   ), N'#',
                   (
                       SELECT COUNT(*)
                         FROM dbo.AufgabeEreignis e
                        WHERE e.Art LIKE N'teilaufgabe.%'
                   ), N'#',
                   (
                       SELECT STRING_AGG(CAST(CONCAT(a.Id, N'|', a.Version, N'|', FORMAT(a.GeaendertAm, 'O')) AS NVARCHAR(MAX)), N'~')
                              WITHIN GROUP (ORDER BY a.Id)
                         FROM dbo.Aufgabe a
                   ));
        """;

    private const string LiesHistorie = """
        SELECT STRING_AGG(CAST(CONCAT(e.Art, N'|', ISNULL(e.AlterWert, N'-'), N'|', ISNULL(e.NeuerWert, N'-')) AS NVARCHAR(MAX)), N'~') WITHIN GROUP (ORDER BY e.Nr)
          FROM dbo.AufgabeEreignis e
         WHERE e.AufgabeId = @AufgabeId
           AND e.Art LIKE N'teilaufgabe.%';
        """;

    private const string Gib = """
        INSERT INTO dbo.AufgabeTeilaufgabe (Id, AufgabeId, Position, Text, AngelegtAm, AngelegtVonBenutzerId, AngelegtVonPersonId,
                                            GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
             SELECT NEWID(), @AufgabeId, z.n, CONCAT(@Praefix, z.n), SYSDATETIMEOFFSET(), b.Id, b.PersonId, SYSDATETIMEOFFSET(), b.Id, b.PersonId
               FROM (
                        SELECT TOP (@Anzahl)
                               ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
                          FROM sys.all_objects
                    )            z
              CROSS JOIN dbo.Benutzer b
              WHERE b.Anmeldename = @Anmeldename;
        """;

    public static async Task<string> ZeilenAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (await LiesAsync(verbindungszeichenfolge, LiesZeilen, aufgabe)) as string ?? "";

    // Art|alter Wert|neuer Wert je Teilaufgabenereignis der Aufgabe in der Reihenfolge der Nummern.
    public static async Task<string> HistorieAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (await LiesAsync(verbindungszeichenfolge, LiesHistorie, aufgabe)) as string ?? "";

    // Zählt, wie oft Anweisungen auf die Tabellen der Aufgaben (`dbo.Aufgabe…`) in dieser Datenbank gelaufen sind (Zähler des Plan-Caches, der Instanz-weit
    // geführt, hier auf die eigene Test-Datenbank beschränkt); die Differenz zweier Messungen sind die fachlichen Abfragen dazwischen. Die Messung selbst und die
    // Sitzungsprüfung (andere Tabellen) zählen nicht mit.
    private const string ZaehleAusfuehrungen = """
        SELECT ISNULL(SUM(CAST(q.execution_count AS BIGINT)), 0)
          FROM sys.dm_exec_query_stats q
         CROSS APPLY sys.dm_exec_sql_text(q.sql_handle) t
         CROSS APPLY (SELECT TOP (1) CAST(a.value AS INT) AS Datenbank FROM sys.dm_exec_plan_attributes(q.plan_handle) a WHERE a.attribute = N'dbid') d
         WHERE d.Datenbank = DB_ID()
           AND t.text LIKE N'%dbo.Aufgabe%'
           AND t.text NOT LIKE N'%dm_exec_query_stats%';
        """;

    // Der Plan-Cache gehört der ganzen Instanz: legen oder löschen andere Läufe gerade eine Test-Datenbank an (Fehler 952 „in transition“), wiederholt sich die
    // Messung; nach einer Frist gilt der Fehler.
    public static async Task<long> FachlicheAbfragenAsync(string verbindungszeichenfolge)
    {
        const int InUebergang = 952;
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (true)
        {
            try
            {
                await using var verbindung = new SqlConnection(verbindungszeichenfolge);
                await verbindung.OpenAsync();
                await using var befehl = verbindung.CreateCommand();
                befehl.CommandText = ZaehleAusfuehrungen;
                return (long)(await befehl.ExecuteScalarAsync())!;
            }
            catch (SqlException fehler) when (fehler.Number == InUebergang && DateTime.UtcNow < frist)
            {
                await Task.Delay(250);
            }
        }
    }

    public static async Task<string> AllesAsync(string verbindungszeichenfolge) =>
        (await LiesAsync(verbindungszeichenfolge, LiesAlles, null)) as string ?? "";

    public static async Task GibAsync(string verbindungszeichenfolge, Guid aufgabe, string anmeldename, string praefix, int anzahl)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = Gib;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@Praefix", praefix);
        befehl.Parameters.AddWithValue("@Anzahl", anzahl);
        await befehl.ExecuteNonQueryAsync();
    }

    private static async Task<object?> LiesAsync(string verbindungszeichenfolge, string sql, Guid? aufgabe)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        if (aufgabe is Guid wert)
        {
            befehl.Parameters.AddWithValue("@AufgabeId", wert);
        }

        var ergebnis = await befehl.ExecuteScalarAsync();
        if (ergebnis is DBNull)
        {
            return null;
        }

        return ergebnis;
    }
}

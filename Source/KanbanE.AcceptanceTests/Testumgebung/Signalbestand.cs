using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest Stand, getragene Signale und Historienzeilen einer Aufgabe direkt aus der Test-Datenbank, um „nichts geschrieben“ zu belegen
// (R00050); viele getragene Signale stellt die Testumgebung her (Identitäten ohne Einrichtung, wie nach Einrichten, Setzen, Entfernen).
internal static class Signalbestand
{
    private const string LiesBestand = """
        SELECT CONCAT(a.Version, '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeSignal s
                           WHERE s.AufgabeId = a.Id
                      ), '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeEreignis e
                           WHERE e.AufgabeId = a.Id
                             AND e.Art = 'aufgabe.signal'
                      ))
          FROM dbo.Aufgabe a
         WHERE a.Id = @AufgabeId;
        """;

    private const string LiesHistorie = """
        SELECT STRING_AGG(CONCAT(ISNULL(e.NeuerWert, N'<null>'), '|', ISNULL(e.AlterWert, N'<null>'), '|', e.BenutzerId, '|', e.PersonId, '|',
                                 p.Kuerzel), N'~')
               WITHIN GROUP (ORDER BY e.Nr)
          FROM dbo.AufgabeEreignis e
          JOIN dbo.Person          p ON p.Id = e.PersonId
         WHERE e.AufgabeId = @AufgabeId
           AND e.Art = 'aufgabe.signal';
        """;

    private const string LiesIdentitaeten = """
        SELECT CONCAT((SELECT COUNT(*) FROM dbo.Signal), '|', (SELECT COUNT(*) FROM dbo.Signaleinrichtung));
        """;

    private const string GibSignal = """
        INSERT INTO dbo.Signal (Schluessel)
             VALUES (@Schluessel);

        INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId)
             VALUES (@AufgabeId, SCOPE_IDENTITY());
        """;

    // „Version|Signale|Historienzeilen“
    public static async Task<string> BestandAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (string)(await LiesAsync(verbindungszeichenfolge, LiesBestand, aufgabe))!;

    public static async Task<string> HistorieAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (await LiesAsync(verbindungszeichenfolge, LiesHistorie, aufgabe)) as string ?? "";

    // „Identitäten|Einrichtungen“
    public static async Task<string> IdentitaetenAsync(string verbindungszeichenfolge) =>
        (string)(await LiesAsync(verbindungszeichenfolge, LiesIdentitaeten, Guid.Empty))!;

    public static async Task<int> SignalIdAsync(string verbindungszeichenfolge, string schluessel)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Id FROM dbo.Signal WHERE Schluessel = @Schluessel;";
        befehl.Parameters.AddWithValue("@Schluessel", schluessel);
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

    public static async Task GibAsync(string verbindungszeichenfolge, Guid aufgabe, IEnumerable<string> schluessel)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        foreach (var eintrag in schluessel)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = GibSignal;
            befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
            befehl.Parameters.AddWithValue("@Schluessel", eintrag);
            await befehl.ExecuteNonQueryAsync();
        }
    }

    private static async Task<object?> LiesAsync(string verbindungszeichenfolge, string sql, Guid aufgabe)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        var wert = await befehl.ExecuteScalarAsync();
        if (wert is DBNull)
        {
            return null;
        }

        return wert;
    }
}

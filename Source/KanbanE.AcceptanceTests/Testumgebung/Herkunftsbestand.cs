using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest Stand, Herkünfte und Historienzeilen einer Aufgabe direkt aus der Test-Datenbank, um „nichts geschrieben“ zu belegen (R00047).
internal static class Herkunftsbestand
{
    private const string LiesBestand = """
        SELECT CONCAT(a.Version, '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeHerkunft h
                           WHERE h.AufgabeId = a.Id
                      ), '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeEreignis e
                           WHERE e.AufgabeId = a.Id
                             AND e.Art = 'aufgabe.herkunft'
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
           AND e.Art = 'aufgabe.herkunft';
        """;

    private const string GibHerkunft = """
        INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
             SELECT @AufgabeId, Id, @Verweis
               FROM dbo.Anwendung
              WHERE Kuerzel = @Kuerzel;
        """;

    // „Version|Herkünfte|Historienzeilen“
    public static async Task<string> BestandAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (string)(await LiesAsync(verbindungszeichenfolge, LiesBestand, aufgabe))!;

    public static async Task<string> HistorieAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (await LiesAsync(verbindungszeichenfolge, LiesHistorie, aufgabe)) as string ?? "";

    public static async Task<int> AnwendungIdAsync(string verbindungszeichenfolge, string kuerzel)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Id FROM dbo.Anwendung WHERE Kuerzel = @Kuerzel;";
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

    // Viele Herkünfte über die Testumgebung (Obergrenze, B0535): der Schreibweg selbst ist anderswo geprüft.
    public static async Task GibAsync(string verbindungszeichenfolge, Guid aufgabe, string kuerzel, IEnumerable<string> verweise)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        foreach (var verweis in verweise)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = GibHerkunft;
            befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
            befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
            befehl.Parameters.AddWithValue("@Verweis", verweis);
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

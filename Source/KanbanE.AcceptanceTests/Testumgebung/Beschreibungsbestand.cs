using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest Stand, Beschreibung und Historienzeilen einer Aufgabe direkt aus der Test-Datenbank, um „nichts geschrieben“ zu belegen.
internal static class Beschreibungsbestand
{
    private const string LiesBestand = """
        SELECT CONCAT(a.Version, '|', ISNULL(b.Text, N'<keine>'), '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeEreignis e
                           WHERE e.AufgabeId = a.Id
                             AND e.Art = 'aufgabe.beschreibung'
                      ))
          FROM dbo.Aufgabe                  a
          LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
         WHERE a.Id = @AufgabeId;
        """;

    private const string LiesHistorie = """
        SELECT STRING_AGG(CONCAT(e.NeuerWert, '|', ISNULL(e.AlterWert, N'<null>'), '|', e.BenutzerId, '|', e.PersonId, '|', p.Kuerzel), N'~')
               WITHIN GROUP (ORDER BY e.Nr)
          FROM dbo.AufgabeEreignis e
          JOIN dbo.Person          p ON p.Id = e.PersonId
         WHERE e.AufgabeId = @AufgabeId
           AND e.Art = 'aufgabe.beschreibung';
        """;

    public static Task<string> BestandAsync(string verbindungszeichenfolge, Guid aufgabe) => LiesTextAsync(verbindungszeichenfolge, LiesBestand, aufgabe);

    public static Task<string> HistorieAsync(string verbindungszeichenfolge, Guid aufgabe) => LiesTextAsync(verbindungszeichenfolge, LiesHistorie, aufgabe);

    private static async Task<string> LiesTextAsync(string verbindungszeichenfolge, string sql, Guid aufgabe)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        var wert = await befehl.ExecuteScalarAsync();
        if (wert is string text)
        {
            return text;
        }

        return "";
    }
}

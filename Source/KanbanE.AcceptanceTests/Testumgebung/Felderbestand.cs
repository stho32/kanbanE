using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest Stand, Titel, Klasse, Labels und Fälligkeit einer Aufgabe und ihre Historienzeilen der Felder direkt aus der Test-Datenbank,
// um „nichts geschrieben“ zu belegen (R00045).
internal static class Felderbestand
{
    private const string LiesBestand = """
        SELECT CONCAT(a.Version, '|', a.Titel, '|', ISNULL(k.Schluessel COLLATE DATABASE_DEFAULT, '<keine>'), '|',
                      ISNULL(
                          (
                              SELECT STRING_AGG(l.Label, N',') WITHIN GROUP (ORDER BY l.Position)
                                FROM dbo.AufgabeLabel l
                               WHERE l.AufgabeId = a.Id
                          ), N'<keine>'), '|',
                      ISNULL(CONVERT(VARCHAR(10), a.Faellig, 23), '<keine>'), '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeEreignis e
                           WHERE e.AufgabeId = a.Id
                             AND e.Art IN ('aufgabe.titel', 'aufgabe.klasse', 'aufgabe.labels', 'aufgabe.faellig')
                      ))
          FROM dbo.Aufgabe     a
          LEFT JOIN dbo.Klasse k ON k.Id = a.KlasseId
         WHERE a.Id = @AufgabeId;
        """;

    private const string LiesHistorie = """
        SELECT STRING_AGG(CAST(CONCAT(e.Art, '|', ISNULL(e.AlterWert, N'<null>'), '|', ISNULL(e.NeuerWert, N'<null>'), '|', e.BenutzerId, '|',
                                      e.PersonId, '|', p.Kuerzel) AS NVARCHAR(MAX)), N'~')
               WITHIN GROUP (ORDER BY e.Nr)
          FROM dbo.AufgabeEreignis e
          JOIN dbo.Person          p ON p.Id = e.PersonId
         WHERE e.AufgabeId = @AufgabeId
           AND e.Art IN ('aufgabe.titel', 'aufgabe.klasse', 'aufgabe.labels', 'aufgabe.faellig');
        """;

    // Nur echte Wechsel zählen; der Zugang beim Anlegen hat keine Herkunftsspalte.
    private const string LiesSpaltenwechsel = """
        SELECT CONCAT(COUNT(*), '|', MAX(CAST(BoardId AS VARCHAR(12))))
          FROM dbo.Spaltenwechsel
         WHERE AufgabeId = @AufgabeId
           AND VonSpalteId IS NOT NULL;
        """;

    private const string LiesKlasseId = """
        SELECT Id
          FROM dbo.Klasse
         WHERE Schluessel = @Schluessel;
        """;

    public static Task<string> BestandAsync(string verbindungszeichenfolge, Guid aufgabe) => LiesTextAsync(verbindungszeichenfolge, LiesBestand, aufgabe);

    public static Task<string> HistorieAsync(string verbindungszeichenfolge, Guid aufgabe) => LiesTextAsync(verbindungszeichenfolge, LiesHistorie, aufgabe);

    public static Task<string> SpaltenwechselAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        LiesTextAsync(verbindungszeichenfolge, LiesSpaltenwechsel, aufgabe);

    public static async Task<int> KlasseIdAsync(string verbindungszeichenfolge, string schluessel)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LiesKlasseId;
        befehl.Parameters.AddWithValue("@Schluessel", schluessel);
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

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

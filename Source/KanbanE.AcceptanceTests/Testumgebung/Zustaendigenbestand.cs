using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest Stand, Zuständige und Historienzeilen einer Aufgabe direkt aus der Test-Datenbank, um „nichts geschrieben“ zu belegen (R00096);
// viele Zuständige stellt die Testumgebung her (Personen ohne Anmeldung, wie nach dem Anlegen über die Anwendung).
internal static class Zustaendigenbestand
{
    private const string LiesBestand = """
        SELECT CONCAT(a.Version, '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeZustaendige z
                           WHERE z.AufgabeId = a.Id
                      ), '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeEreignis e
                           WHERE e.AufgabeId = a.Id
                             AND e.Art = 'aufgabe.zustaendige'
                      ), '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeEreignis e
                           WHERE e.AufgabeId = a.Id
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
           AND e.Art = 'aufgabe.zustaendige';
        """;

    private const string LiesKuerzel = """
        SELECT STRING_AGG(p.Kuerzel, N',') WITHIN GROUP (ORDER BY p.Kuerzel)
          FROM dbo.AufgabeZustaendige z
          JOIN dbo.Person             p ON p.Id = z.PersonId
         WHERE z.AufgabeId = @AufgabeId;
        """;

    private const string LiesAnzahlPersonen = """
        SELECT COUNT(*)
          FROM dbo.Person;
        """;

    // „Version|Zuständige|Historienzeilen der Art|Historienzeilen aller Arten“
    public static async Task<string> BestandAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (string)(await LiesAsync(verbindungszeichenfolge, LiesBestand, aufgabe))!;

    // „neuer Wert|alter Wert|Benutzer|Person|Kürzel des Handelnden“, durch ~ getrennt.
    public static async Task<string> HistorieAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (await LiesAsync(verbindungszeichenfolge, LiesHistorie, aufgabe)) as string ?? "";

    // Kürzel der Zuständigen, sortiert, durch Komma getrennt.
    public static async Task<string> KuerzelAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (await LiesAsync(verbindungszeichenfolge, LiesKuerzel, aufgabe)) as string ?? "";

    public static async Task<int> PersonenAsync(string verbindungszeichenfolge) =>
        (int)(await LiesAsync(verbindungszeichenfolge, LiesAnzahlPersonen, Guid.Empty))!;

    public static async Task<int> PersonIdAsync(string verbindungszeichenfolge, string kuerzel)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Id FROM dbo.Person WHERE Kuerzel = @Kuerzel;";
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

    // Wie nach dem Löschen des Benutzers: die Person ist stillgelegt (die Anwendung stellt eine Person mit Anmeldung nicht still).
    public static async Task LegeStillAsync(string verbindungszeichenfolge, string kuerzel)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            UPDATE dbo.Person
               SET StillgelegtAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel = @Kuerzel
               AND StillgelegtAm IS NULL;
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1), kuerzel);
    }

    // Die ersten n Personen z001… (Kürzel „z“ + drei Ziffern) werden zuständig, ohne den Weg der Anwendung.
    public static async Task GibAsync(string verbindungszeichenfolge, Guid aufgabe, int anzahl)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            WITH zahlen AS
                 (
                     SELECT TOP (@Anzahl) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Zahl
                       FROM sys.all_objects
                 )
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 SELECT CONCAT(N'z', FORMAT(Zahl, '000')), CONCAT(N'Zuständige ', Zahl), 1, SYSDATETIMEOFFSET()
                   FROM zahlen
                  WHERE NOT EXISTS
                        (
                            SELECT 1
                              FROM dbo.Person p
                             WHERE p.Kuerzel = CONCAT(N'z', FORMAT(Zahl, '000'))
                        );

            INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
                 SELECT TOP (@Anzahl) @AufgabeId, Id
                   FROM dbo.Person
                  WHERE Kuerzel LIKE N'z[0-9][0-9][0-9]'
                  ORDER BY Kuerzel;
            """;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Anzahl", anzahl);
        await befehl.ExecuteNonQueryAsync();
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

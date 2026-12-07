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

    public static async Task<string> AllesAsync(string verbindungszeichenfolge) =>
        (await LiesAsync(verbindungszeichenfolge, LiesAlles, null)) as string ?? "";

    // Eine Teilaufgabe mit einem Text, den die heutige Regel abweist (ein Altbestand), am Schreibweg vorbei.
    public static async Task GibTextAsync(string verbindungszeichenfolge, Guid aufgabe, Guid kennung, string anmeldename, string text)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.AufgabeTeilaufgabe (Id, AufgabeId, Position, Text, AngelegtAm, AngelegtVonBenutzerId, AngelegtVonPersonId,
                                                GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
                 SELECT @Id, @AufgabeId, 1, @Text, SYSDATETIMEOFFSET(), b.Id, b.PersonId, SYSDATETIMEOFFSET(), b.Id, b.PersonId
                   FROM dbo.Benutzer b
                  WHERE b.Anmeldename = @Anmeldename;
            """;
        befehl.Parameters.AddWithValue("@Id", kennung);
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Text", text);
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        await befehl.ExecuteNonQueryAsync();
    }

    // Nimmt die Aufgabe vom Board (Testumgebung): so entsteht der Leser, der die neue Aufgabe sieht, ihre Quelle aber nicht (die Wege dafür kommen mit I0129).
    public static async Task NimmVomBoardAsync(string verbindungszeichenfolge, Guid aufgabe, string slug)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            DELETE p
              FROM dbo.Platz p
              JOIN dbo.Board b ON b.Id = p.BoardId
             WHERE p.AufgabeId = @AufgabeId
               AND b.Slug = @Slug;
            """;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Slug", slug);
        await befehl.ExecuteNonQueryAsync();
    }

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

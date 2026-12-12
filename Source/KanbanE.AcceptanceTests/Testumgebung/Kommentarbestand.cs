using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest Stand und Kommentare einer Aufgabe direkt aus der Test-Datenbank, um „nichts geschrieben“ und „Stand unverändert“ zu belegen;
// viele Kommentare stellt die Testumgebung in einem Zug her (der Schreibweg selbst ist anderswo geprüft).
internal static class Kommentarbestand
{
    // „Version|GeaendertAm|Kommentare“
    private const string LiesBestand = """
        SELECT CONCAT(a.Version, '|', FORMAT(a.GeaendertAm, 'O'), '|',
                      (
                          SELECT COUNT(*)
                            FROM dbo.AufgabeKommentar k
                           WHERE k.AufgabeId = a.Id
                      ))
          FROM dbo.Aufgabe a
         WHERE a.Id = @AufgabeId;
        """;

    // „Text|BenutzerId|PersonId“ je Kommentar in Eingangsreihenfolge
    private const string LiesZeilen = """
        SELECT STRING_AGG(CONCAT(k.Text, N'|', k.BenutzerId, N'|', k.PersonId), N'~') WITHIN GROUP (ORDER BY k.Id)
          FROM dbo.AufgabeKommentar k
         WHERE k.AufgabeId = @AufgabeId;
        """;

    private const string GibKommentare = """
        INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, BenutzerId, PersonId)
             SELECT @AufgabeId, CONCAT(@Praefix, z.n), SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), b.Id, b.PersonId
               FROM (
                        SELECT TOP (@Anzahl)
                               ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
                          FROM sys.all_objects
                    )            z
              CROSS JOIN dbo.Benutzer b
              WHERE b.Anmeldename = @Anmeldename
              ORDER BY z.n;
        """;

    public static async Task<string> BestandAsync(string verbindungszeichenfolge, Guid aufgabe) =>
        (string)(await LiesAsync(verbindungszeichenfolge, LiesBestand, aufgabe))!;

    public static async Task<string> ZeilenAsync(string verbindungszeichenfolge, Guid aufgabe)
    {
        var zeilen = await LiesAsync(verbindungszeichenfolge, LiesZeilen, aufgabe);
        if (zeilen is not string text)
        {
            return "";
        }

        return text;
    }

    public static async Task GibAsync(string verbindungszeichenfolge, Guid aufgabe, string anmeldename, string praefix, int anzahl)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = GibKommentare;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@Praefix", praefix);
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

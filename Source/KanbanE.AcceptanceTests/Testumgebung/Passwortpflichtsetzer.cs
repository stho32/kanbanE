using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Stand nach „Passwort neu setzen“ (I0020), bis dieser Weg besteht: Pflicht gesetzt und alle Sitzungen des Benutzers
// gelöscht, in einer Transaktion (Invariante aus ADR-0045). Nur Testumgebung, nie Produktionscode.
internal static class Passwortpflichtsetzer
{
    private const string SetzePflichtUndLoescheSitzungen = """
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;

        UPDATE dbo.Benutzer
           SET MussPasswortAendern = 1
         WHERE Anmeldename = @Anmeldename;

        DELETE s
          FROM dbo.Sitzung s
          JOIN dbo.Benutzer b ON b.Id = s.BenutzerId
         WHERE b.Anmeldename = @Anmeldename;

        COMMIT TRANSACTION;
        """;

    public static async Task SetzeAsync(string verbindungszeichenfolge, string anmeldename)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = SetzePflichtUndLoescheSitzungen;
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        await befehl.ExecuteNonQueryAsync();
    }
}

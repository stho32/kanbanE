using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Pflicht am Superadmin, den „Passwort neu setzen“ (I0020) ausnimmt: Pflicht gesetzt und alle Sitzungen des Benutzers
// gelöscht, in einer Transaktion (Invariante aus ADR-0045). Für gewöhnliche Benutzer gilt der echte Weg. Nur Testumgebung.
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

    // Bewusst verletzte Invariante: Pflicht gesetzt, Sitzungen bleiben. So erreicht die Tiefenverteidigung des Stroms
    // (Herzschlag liest die Pflicht) ihren Zweig, der im Betrieb nie vorkommt.
    private const string SetzePflichtOhneSitzungenZuLoeschen = """
        UPDATE dbo.Benutzer
           SET MussPasswortAendern = 1
         WHERE Anmeldename = @Anmeldename;
        """;

    public static Task SetzeBeiBestehenderSitzungAsync(string verbindungszeichenfolge, string anmeldename) =>
        FuehreAusAsync(verbindungszeichenfolge, anmeldename, SetzePflichtOhneSitzungenZuLoeschen);

    public static Task SetzeAsync(string verbindungszeichenfolge, string anmeldename) =>
        FuehreAusAsync(verbindungszeichenfolge, anmeldename, SetzePflichtUndLoescheSitzungen);

    private static async Task FuehreAusAsync(string verbindungszeichenfolge, string anmeldename, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        await befehl.ExecuteNonQueryAsync();
    }
}

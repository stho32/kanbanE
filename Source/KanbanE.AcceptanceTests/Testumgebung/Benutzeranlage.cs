using KanbanE.BL.Benutzer;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Benutzeranlage
{
    private const string LegeBenutzerAn = """
        INSERT INTO dbo.Benutzer (Anmeldename, Kuerzel, Name, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (@Anmeldename, @Kuerzel, @Name, @PasswortHash, 0, 0, SYSDATETIMEOFFSET())
        """;

    public static async Task LegeAnAsync(string verbindungszeichenfolge, string anmeldename, string passwort)
    {
        var hash = new Passwort(new Zufall()).Hashe(passwort);
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LegeBenutzerAn;
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@Kuerzel", anmeldename);
        befehl.Parameters.AddWithValue("@Name", anmeldename);
        befehl.Parameters.AddWithValue("@PasswortHash", hash.Wert);
        await befehl.ExecuteNonQueryAsync();
    }
}

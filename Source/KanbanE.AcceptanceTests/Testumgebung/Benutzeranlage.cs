using KanbanE.BL.Benutzer;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Benutzeranlage
{
    private const string LegePersonUndBenutzerAn = """
        DECLARE @PersonId INT;

        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (@Kuerzel, @Name, 1, SYSDATETIMEOFFSET());

            SET @PersonId = SCOPE_IDENTITY();

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (@PersonId, @Anmeldename, @PasswortHash, 0, 0, SYSDATETIMEOFFSET());
        """;

    public static Task LegeAnAsync(string verbindungszeichenfolge, string anmeldename, string passwort) =>
        LegeAnAsync(verbindungszeichenfolge, anmeldename, anmeldename, passwort);

    public static async Task LegeAnAsync(string verbindungszeichenfolge, string anmeldename, string kuerzel, string passwort)
    {
        var hash = new Passwort(new Zufall()).Hashe(passwort);
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LegePersonUndBenutzerAn;
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        befehl.Parameters.AddWithValue("@Name", anmeldename);
        befehl.Parameters.AddWithValue("@PasswortHash", hash.Wert);
        await befehl.ExecuteNonQueryAsync();
    }
}

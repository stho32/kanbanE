using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed record Verzeichniseintrag(string Kuerzel, string Name, string Anmeldename);

internal static class Verzeichnisanlage
{
    private const string LegePersonUndBenutzerAn = """
        DECLARE @PersonId INT;

        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (@Kuerzel, @Name, 1, SYSDATETIMEOFFSET());

            SET @PersonId = SCOPE_IDENTITY();

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (@PersonId, @Anmeldename, 'ohne-anmeldung', 0, 0, SYSDATETIMEOFFSET());
        """;

    public static async Task LegeAnAsync(string verbindungszeichenfolge, IEnumerable<Verzeichniseintrag> eintraege)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        foreach (var eintrag in eintraege)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = LegePersonUndBenutzerAn;
            befehl.Parameters.AddWithValue("@Kuerzel", eintrag.Kuerzel);
            befehl.Parameters.AddWithValue("@Name", eintrag.Name);
            befehl.Parameters.AddWithValue("@Anmeldename", eintrag.Anmeldename);
            await befehl.ExecuteNonQueryAsync();
        }
    }
}

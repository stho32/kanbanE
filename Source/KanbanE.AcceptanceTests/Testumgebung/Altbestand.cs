using KanbanE.BL.Benutzer;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Altbestand
{
    private const string MigrationDerPersonen = "_person.sql";

    private const string LegeSuperadminImStandVorDenPersonenAn = """
        INSERT INTO dbo.Benutzer (Anmeldename, Kuerzel, Name, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (N'superadmin', N'sa', N'Superadmin', @PasswortHash, 1, 0, SYSDATETIMEOFFSET())
        """;

    public static async Task RichteSuperadminImStandVorDenPersonenEinAsync(string verbindungszeichenfolge, string passwort)
    {
        var vorDenPersonen = new List<Migration>();
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            var istDieMigrationDerPersonen = migration.Name.EndsWith(MigrationDerPersonen, StringComparison.Ordinal);
            if (istDieMigrationDerPersonen)
            {
                break;
            }

            vorDenPersonen.Add(migration);
        }

        await new MigrationenEinspielen(new Migrationen(vorDenPersonen)).EinspielenAsync(verbindungszeichenfolge, DateTimeOffset.UtcNow);
        var hash = new Passwort(new Zufall()).Hashe(passwort);
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LegeSuperadminImStandVorDenPersonenAn;
        befehl.Parameters.AddWithValue("@PasswortHash", hash.Wert);
        await befehl.ExecuteNonQueryAsync();
    }
}

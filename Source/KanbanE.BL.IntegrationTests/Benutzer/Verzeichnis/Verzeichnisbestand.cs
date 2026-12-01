using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer.Verzeichnis;

internal sealed record Bestandsbenutzer(string Kuerzel, string Name, string Anmeldename, bool MussPasswortAendern = false);

internal static class Verzeichnisbestand
{
    public static readonly DateTimeOffset AngelegtAm = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    private const string LegePersonUndBenutzerAn = """
        DECLARE @PersonId INT;

        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (@Kuerzel, @Name, 1, @AngelegtAm);

            SET @PersonId = SCOPE_IDENTITY();

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (@PersonId, @Anmeldename, 'hash', 0, @MussPasswortAendern, @AngelegtAm);
        """;

    private const string LegeNurPersonAn = """
        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (@Kuerzel, @Name, 2, @AngelegtAm);
        """;

    public static async Task LegeAnAsync(Testdatenbank datenbank, IEnumerable<Bestandsbenutzer> benutzer)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        foreach (var eintrag in benutzer)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = LegePersonUndBenutzerAn;
            befehl.Parameters.AddWithValue("@Kuerzel", eintrag.Kuerzel);
            befehl.Parameters.AddWithValue("@Name", eintrag.Name);
            befehl.Parameters.AddWithValue("@Anmeldename", eintrag.Anmeldename);
            befehl.Parameters.AddWithValue("@MussPasswortAendern", eintrag.MussPasswortAendern);
            befehl.Parameters.AddWithValue("@AngelegtAm", AngelegtAm);
            await befehl.ExecuteNonQueryAsync();
        }
    }

    public static async Task LegeAgentenAnAsync(Testdatenbank datenbank, string kuerzel, string name)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LegeNurPersonAn;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        befehl.Parameters.AddWithValue("@Name", name);
        befehl.Parameters.AddWithValue("@AngelegtAm", AngelegtAm);
        await befehl.ExecuteNonQueryAsync();
    }

    public static IEnumerable<Bestandsbenutzer> Nummeriert(string namenspraefix, string kuerzelpraefix, int anzahl)
    {
        for (var nummer = 1; nummer <= anzahl; nummer++)
        {
            var zahl = nummer.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
            yield return new Bestandsbenutzer($"{kuerzelpraefix}{nummer}", $"{namenspraefix} {zahl}", $"{kuerzelpraefix}.login{nummer}");
        }
    }

    public static async Task<Testdatenbank> MitSuperadminAsync()
    {
        var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        await LegeAnAsync(datenbank, [new Bestandsbenutzer("sa", "Superadmin", "superadmin")]);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "UPDATE dbo.Benutzer SET IstSuperadmin = 1 WHERE Anmeldename = N'superadmin'");
        return datenbank;
    }
}

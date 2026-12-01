using System.Globalization;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Personen.Verzeichnis;

internal sealed record Bestandsperson(string Kuerzel, string Name, byte Art, string? Anmeldename = null);

internal static class Personenbestand
{
    public const byte Mensch = 1;
    public const byte Agent = 2;

    private const string LegePersonAn = """
        DECLARE @PersonId INT;

        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (@Kuerzel, @Name, @Art, SYSDATETIMEOFFSET());

            SET @PersonId = SCOPE_IDENTITY();

             IF @Anmeldename IS NOT NULL
                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                     VALUES (@PersonId, @Anmeldename, 'hash', 0, 0, SYSDATETIMEOFFSET());
        """;

    public static async Task<Testdatenbank> MitSaUndMiAsync()
    {
        var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        await LegeAnAsync(datenbank, [new Bestandsperson("sa", "Superadmin", Mensch, "superadmin"), new Bestandsperson("mi", "Mira Imhof", Mensch, "mi")]);
        return datenbank;
    }

    public static async Task<Testdatenbank> Mit45PersonenAsync()
    {
        var datenbank = await MitSaUndMiAsync();
        await LegeAnAsync(datenbank, [new Bestandsperson("arch", "Architekt", Agent), new Bestandsperson("entw", "Entwickler", Agent),
            new Bestandsperson("plan", "Planer", Agent)]);
        await LegeAnAsync(datenbank, Nummeriert("Person", "p", 40, Mensch));
        return datenbank;
    }

    public static async Task LegeAnAsync(Testdatenbank datenbank, IEnumerable<Bestandsperson> personen)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        foreach (var person in personen)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = LegePersonAn;
            befehl.Parameters.AddWithValue("@Kuerzel", person.Kuerzel);
            befehl.Parameters.AddWithValue("@Name", person.Name);
            befehl.Parameters.AddWithValue("@Art", person.Art);
            befehl.Parameters.AddWithValue("@Anmeldename", AnmeldenameOderDbNull(person.Anmeldename));
            await befehl.ExecuteNonQueryAsync();
        }
    }

    public static IEnumerable<Bestandsperson> Nummeriert(string namenspraefix, string kuerzelpraefix, int anzahl, byte art)
    {
        for (var nummer = 1; nummer <= anzahl; nummer++)
        {
            var zahl = nummer.ToString("00", CultureInfo.InvariantCulture);
            yield return new Bestandsperson($"{kuerzelpraefix}{nummer}", $"{namenspraefix} {zahl}", art);
        }
    }

    private static object AnmeldenameOderDbNull(string? anmeldename)
    {
        if (anmeldename is null)
        {
            return DBNull.Value;
        }

        return anmeldename;
    }
}

using System.Globalization;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed record Verzeichnisperson(string Kuerzel, string Name, string Art, string? Anmeldename = null);

internal static class Personenverzeichnisbestand
{
    private const string LegePersonAn = """
        DECLARE @PersonId INT;

        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (@Kuerzel, @Name, @Art, SYSDATETIMEOFFSET());

            SET @PersonId = SCOPE_IDENTITY();

             IF @Anmeldename IS NOT NULL
                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                     VALUES (@PersonId, @Anmeldename, 'ohne-anmeldung', 0, 0, SYSDATETIMEOFFSET());
        """;

    public static async Task LegeAnAsync(string verbindungszeichenfolge, IEnumerable<Verzeichnisperson> personen)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        foreach (var person in personen)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = LegePersonAn;
            befehl.Parameters.AddWithValue("@Kuerzel", person.Kuerzel);
            befehl.Parameters.AddWithValue("@Name", person.Name);
            befehl.Parameters.AddWithValue("@Art", ArtAlsZahl(person.Art));
            befehl.Parameters.AddWithValue("@Anmeldename", AnmeldenameOderDbNull(person.Anmeldename));
            await befehl.ExecuteNonQueryAsync();
        }
    }

    public static async Task BenenneAsync(string verbindungszeichenfolge, string kuerzel, string name)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            UPDATE dbo.Person
               SET Name = @Name
             WHERE Kuerzel = @Kuerzel;
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        befehl.Parameters.AddWithValue("@Name", name);
        await befehl.ExecuteNonQueryAsync();
    }

    public static async Task LegeBoardGeloeschtAsync(string verbindungszeichenfolge, string kurzname)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            UPDATE dbo.Board
               SET GeloeschtAm = SYSDATETIMEOFFSET()
             WHERE Slug = @Slug;
            """;
        befehl.Parameters.AddWithValue("@Slug", kurzname);
        var geaendert = await befehl.ExecuteNonQueryAsync();
        Assert.That(geaendert, Is.EqualTo(1), "das Board " + kurzname + " gibt es");
    }

    public static IEnumerable<Verzeichnisperson> Nummeriert(string namenspraefix, string kuerzelpraefix, int anzahl, string art)
    {
        for (var nummer = 1; nummer <= anzahl; nummer++)
        {
            var zahl = nummer.ToString("00", CultureInfo.InvariantCulture);
            yield return new Verzeichnisperson($"{kuerzelpraefix}{nummer}", $"{namenspraefix} {zahl}", art);
        }
    }

    public static async Task<int> AnzahlAsync(string verbindungszeichenfolge, string tabelle)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = tabelle switch
        {
            "Person" => "SELECT COUNT(*) FROM dbo.Person;",
            "Benutzer" => "SELECT COUNT(*) FROM dbo.Benutzer;",
            "Sitzung" => "SELECT COUNT(*) FROM dbo.Sitzung;",
            _ => throw new ArgumentOutOfRangeException(nameof(tabelle), tabelle, "Unbekannte Tabelle des Bestands.")
        };
        return (int)(await befehl.ExecuteScalarAsync() ?? 0);
    }

    private static byte ArtAlsZahl(string art) => art switch
    {
        "human" => 1,
        "agent" => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(art), art, "Unbekannte Art einer Testperson.")
    };

    private static object AnmeldenameOderDbNull(string? anmeldename)
    {
        if (anmeldename is null)
        {
            return DBNull.Value;
        }

        return anmeldename;
    }
}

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

    // Die sechs Personen von R00093: `sa`, `mi`, `jb` mit Anmeldung, `pk` ohne, `entw` als Agent und `al`, deren Benutzer gelöscht ist (ihre Person ist stillgelegt).
    public static async Task<Testdatenbank> MitDenSechsPersonenAsync()
    {
        var datenbank = await MitSaUndMiAsync();
        await LegeAnAsync(datenbank, [new Bestandsperson("jb", "Jonas Bauer", Mensch, "jbauer"), new Bestandsperson("pk", "Paula Koch", Mensch),
            new Bestandsperson("entw", "Entwickler", Agent), new Bestandsperson("al", "Alma Lind", Mensch, "alind")]);
        await LoescheBenutzerAsync(datenbank, "al");
        return datenbank;
    }

    // Die sechs Personen mit den Zuständen der Anmeldungen aus R00093: `sa` ist Superadmin, `jb` muss sein Passwort ändern, `al` ist gelöscht.
    public static async Task<Testdatenbank> MitDenSechsPersonenUndIhrenAnmeldungenAsync()
    {
        var datenbank = await MitDenSechsPersonenAsync();
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            UPDATE dbo.Benutzer SET IstSuperadmin = 1 WHERE Anmeldename = N'superadmin';
            UPDATE dbo.Benutzer SET MussPasswortAendern = 1 WHERE Anmeldename = N'jbauer';
            """;
        await befehl.ExecuteNonQueryAsync();
        return datenbank;
    }

    // Dazu zwei stillgelegte Personen ohne Benutzer: der Agent `agalt` und der Mensch `pkalt`; beide gehören nur zu „Stillgelegte“ (8 = 3 + 1 + 1 + 3).
    public static async Task<Testdatenbank> MitDenAchtPersonenAsync()
    {
        var datenbank = await MitDenSechsPersonenAsync();
        await LegeAnAsync(datenbank, [new Bestandsperson("agalt", "Alter Agent", Agent), new Bestandsperson("pkalt", "Paul Alt", Mensch)]);
        await LegeStillAsync(datenbank, "agalt");
        await LegeStillAsync(datenbank, "pkalt");
        return datenbank;
    }

    public static async Task LegeStillAsync(Testdatenbank datenbank, string kuerzel)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            UPDATE dbo.Person
               SET StillgelegtAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel = @Kuerzel;
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        await befehl.ExecuteNonQueryAsync();
    }

    public static async Task LoescheBenutzerAsync(Testdatenbank datenbank, string kuerzel)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            UPDATE b
               SET b.GeloeschtAm = SYSDATETIMEOFFSET()
              FROM dbo.Benutzer b
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE p.Kuerzel = @Kuerzel;

            UPDATE dbo.Person
               SET StillgelegtAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel = @Kuerzel;
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        await befehl.ExecuteNonQueryAsync();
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

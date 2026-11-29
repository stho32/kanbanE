using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Benutzerbestand
{
    private const string LiesPersonenMitKuerzel = """
        SELECT p.Kuerzel, p.Name, p.Art, v.Anmeldename
          FROM dbo.Person p
          LEFT JOIN dbo.Benutzer v ON v.Id = p.AngelegtVonBenutzerId
         WHERE p.Kuerzel = @Kuerzel
        """;

    private const string LiesBenutzerMitAnmeldename = """
        SELECT b.Anmeldename, p.Kuerzel, b.IstSuperadmin, b.MussPasswortAendern, v.Anmeldename
          FROM dbo.Benutzer b
          JOIN dbo.Person p ON p.Id = b.PersonId
          LEFT JOIN dbo.Benutzer v ON v.Id = b.AngelegtVonBenutzerId
         WHERE b.Anmeldename = @Anmeldename
        """;

    private const string LiesSpaltenDerBenutzer = """
        SELECT COLUMN_NAME
          FROM INFORMATION_SCHEMA.COLUMNS
         WHERE TABLE_SCHEMA = 'dbo'
           AND TABLE_NAME = 'Benutzer'
        """;

    public static async Task<IReadOnlyList<Personenzeile>> PersonenMitKuerzelAsync(string verbindungszeichenfolge, string kuerzel)
    {
        return await LiesAsync(verbindungszeichenfolge, LiesPersonenMitKuerzel, "@Kuerzel", kuerzel, LiesPersonenzeile);
    }

    public static async Task<IReadOnlyList<Benutzerzeile>> BenutzerMitAnmeldenameAsync(string verbindungszeichenfolge, string anmeldename)
    {
        return await LiesAsync(verbindungszeichenfolge, LiesBenutzerMitAnmeldename, "@Anmeldename", anmeldename, LiesBenutzerzeile);
    }

    public static async Task<string> PasswortHashAsync(string verbindungszeichenfolge, string anmeldename)
    {
        var hashes = await LiesAsync(verbindungszeichenfolge, "SELECT PasswortHash FROM dbo.Benutzer WHERE Anmeldename = @Anmeldename", "@Anmeldename", anmeldename, leser => leser.GetString(0));
        return hashes.Single();
    }

    public static async Task<int> AnzahlPersonenAsync(string verbindungszeichenfolge)
    {
        return await ZaehleAsync(verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person");
    }

    public static async Task<int> AnzahlBenutzerAsync(string verbindungszeichenfolge)
    {
        return await ZaehleAsync(verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer");
    }

    public static async Task<IReadOnlyList<string>> SpaltenDerBenutzerAsync(string verbindungszeichenfolge)
    {
        return await LiesAsync(verbindungszeichenfolge, LiesSpaltenDerBenutzer, "@Unbenutzt", "", leser => leser.GetString(0));
    }

    private static Personenzeile LiesPersonenzeile(SqlDataReader leser)
    {
        return new Personenzeile(leser.GetString(0), leser.GetString(1), leser.GetByte(2), TextOderNichts(leser, 3));
    }

    private static Benutzerzeile LiesBenutzerzeile(SqlDataReader leser)
    {
        return new Benutzerzeile(leser.GetString(0), leser.GetString(1), leser.GetBoolean(2), leser.GetBoolean(3), TextOderNichts(leser, 4));
    }

    private static string? TextOderNichts(SqlDataReader leser, int spalte)
    {
        var istLeer = leser.IsDBNull(spalte);
        if (istLeer)
        {
            return null;
        }

        return leser.GetString(spalte);
    }

    private static async Task<IReadOnlyList<T>> LiesAsync<T>(string verbindungszeichenfolge, string sql, string parametername, string wert, Func<SqlDataReader, T> liesZeile)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        befehl.Parameters.AddWithValue(parametername, wert);
        await using var leser = await befehl.ExecuteReaderAsync();
        var zeilen = new List<T>();
        while (await leser.ReadAsync())
        {
            zeilen.Add(liesZeile(leser));
        }

        return zeilen;
    }

    private static async Task<int> ZaehleAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        var anzahl = await befehl.ExecuteScalarAsync();
        return (int)anzahl!;
    }
}

internal sealed record Personenzeile(string Kuerzel, string Name, byte Art, string? AngelegtVon);

internal sealed record Benutzerzeile(string Anmeldename, string Kuerzel, bool IstSuperadmin, bool MussPasswortAendern, string? AngelegtVon);

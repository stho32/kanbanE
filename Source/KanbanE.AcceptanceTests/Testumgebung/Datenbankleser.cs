using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Datenbankleser
{
    public static Task<int> ZaehleAbgeloesteAnwendungskuerzelAsync(string verbindungszeichenfolge) =>
        LiesZahlAsync(verbindungszeichenfolge, """
            SELECT COUNT(*)
              FROM dbo.Anwendungskuerzelregister
             WHERE AbgeloestAm IS NOT NULL;
            """);

    public static Task<int> LiesIntAsync(string verbindungszeichenfolge, string sql) => LiesZahlAsync(verbindungszeichenfolge, sql);

    public static async Task<string> TextAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return (string)(await befehl.ExecuteScalarAsync() ?? throw new InvalidOperationException("Kein Wert: " + sql));
    }

    public static async Task<int[]> BoardbestandAsync(string verbindungszeichenfolge)
    {
        string[] tabellen = ["Board", "Nummernkreis", "Spalte", "BoardRecht", "BoardEreignis"];
        var zeilen = new int[tabellen.Length];
        for (var index = 0; index < tabellen.Length; index++)
        {
            zeilen[index] = await LiesZahlAsync(verbindungszeichenfolge, $"SELECT COUNT(*) FROM dbo.{tabellen[index]}");
        }

        return zeilen;
    }

    public static async Task<int> AnzahlNutzungenAsync(string verbindungszeichenfolge, string anmeldename, string slug)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT COUNT(*)
              FROM dbo.BoardNutzung n
              JOIN dbo.Benutzer b ON b.Id = n.BenutzerId
              JOIN dbo.Board o ON o.Id = n.BoardId
             WHERE b.Anmeldename = @Anmeldename
               AND o.Slug = @Slug;
            """;
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@Slug", slug);
        return (int)(await befehl.ExecuteScalarAsync() ?? 0);
    }

    public static async Task<int> AnzahlNutzungenAsync(string verbindungszeichenfolge, string anmeldename)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT COUNT(*)
              FROM dbo.BoardNutzung n
              JOIN dbo.Benutzer b ON b.Id = n.BenutzerId
             WHERE b.Anmeldename = @Anmeldename;
            """;
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        return (int)(await befehl.ExecuteScalarAsync() ?? 0);
    }

    public static async Task<int> BenutzerIdAsync(string verbindungszeichenfolge, string anmeldename)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = @Anmeldename";
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        return (int)(await befehl.ExecuteScalarAsync() ?? throw new InvalidOperationException($"Benutzer {anmeldename} fehlt."));
    }

    public static async Task<int> PersonIdAsync(string verbindungszeichenfolge, string anmeldename)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT PersonId FROM dbo.Benutzer WHERE Anmeldename = @Anmeldename";
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        return (int)(await befehl.ExecuteScalarAsync() ?? throw new InvalidOperationException($"Benutzer {anmeldename} fehlt."));
    }

    public static Task<int> BoardIdAsync(string verbindungszeichenfolge, string slug) =>
        LiesZahlAsync(verbindungszeichenfolge, $"SELECT Id FROM dbo.Board WHERE Slug = N'{slug}'");

    public static async Task<int> SpalteAsync(string verbindungszeichenfolge, string slug, string spalte)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT s.Id
              FROM dbo.Spalte s
              JOIN dbo.Board b ON b.Id = s.BoardId
             WHERE b.Slug = @Slug
               AND s.Name = @Spalte;
            """;
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Spalte", spalte);
        return (int)(await befehl.ExecuteScalarAsync() ?? throw new InvalidOperationException($"Spalte {spalte} fehlt."));
    }

    public static async Task<int> AnzahlSuperadminsAsync(string verbindungszeichenfolge)
    {
        return await LiesZahlAsync(verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Benutzer WHERE IstSuperadmin = 1");
    }

    public static async Task<int> AnzahlSitzungenAsync(string verbindungszeichenfolge)
    {
        return await LiesZahlAsync(verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Sitzung");
    }

    public static async Task<string> PasswortHashDesSuperadminsAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT PasswortHash FROM dbo.Benutzer WHERE IstSuperadmin = 1";
        var wert = await befehl.ExecuteScalarAsync();
        return (string)(wert ?? throw new InvalidOperationException("Kein Superadmin in der Datenbank."));
    }

    public static async Task<IReadOnlyList<string>> TextspaltenMitAsync(string verbindungszeichenfolge, string text)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        var spalten = await LiesTextspaltenAsync(verbindung);

        var treffer = new List<string>();
        foreach (var (tabelle, spalte) in spalten)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = $"SELECT COUNT(*) FROM dbo.[{tabelle}] WHERE CAST([{spalte}] AS NVARCHAR(MAX)) LIKE @Muster";
            befehl.Parameters.AddWithValue("@Muster", $"%{text}%");
            var anzahl = (int)(await befehl.ExecuteScalarAsync() ?? 0);
            if (anzahl > 0)
            {
                treffer.Add($"{tabelle}.{spalte}");
            }
        }

        return treffer;
    }

    public static async Task<int> AnzahlTextspaltenAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        var spalten = await LiesTextspaltenAsync(verbindung);
        return spalten.Count;
    }

    private static async Task<List<(string Tabelle, string Spalte)>> LiesTextspaltenAsync(SqlConnection verbindung)
    {
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT TABLE_NAME, COLUMN_NAME
              FROM INFORMATION_SCHEMA.COLUMNS
             WHERE TABLE_SCHEMA = 'dbo'
               AND DATA_TYPE IN ('char', 'varchar', 'nchar', 'nvarchar', 'text', 'ntext')
            """;
        var spalten = new List<(string Tabelle, string Spalte)>();
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            spalten.Add((leser.GetString(0), leser.GetString(1)));
        }

        return spalten;
    }

    public static async Task<IReadOnlyList<string>> LiesTexteAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        await using var leser = await befehl.ExecuteReaderAsync();
        var texte = new List<string>();
        while (await leser.ReadAsync())
        {
            texte.Add(leser.GetString(0));
        }

        return texte;
    }

    private static async Task<int> LiesZahlAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return (int)(await befehl.ExecuteScalarAsync() ?? 0);
    }
}

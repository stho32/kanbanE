using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Aufgabenbestand
{
    public static async Task EntzieheAsync(string verbindungszeichenfolge, string slug, string anmeldename)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            DELETE r
              FROM dbo.BoardRecht r
              JOIN dbo.Board b ON b.Id = r.BoardId
              JOIN dbo.Benutzer u ON u.Id = r.BenutzerId
             WHERE b.Slug = @Slug
               AND u.Anmeldename = @Anmeldename;
            """;
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1));
    }

    private const string GewaehreRecht = """
        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
             SELECT b.Id, u.Id, @Stufe, SYSDATETIMEOFFSET()
               FROM dbo.Board b
              CROSS JOIN dbo.Benutzer u
              WHERE b.Slug = @Slug
                AND u.Anmeldename = @Anmeldename;
        """;

    private const string LiesZustaendige = """
        SELECT STRING_AGG(p.Kuerzel, ',') WITHIN GROUP (ORDER BY p.Kuerzel)
          FROM dbo.Aufgabe a
          JOIN dbo.AufgabeZustaendige z ON z.AufgabeId = a.Id
          JOIN dbo.Person             p ON p.Id = z.PersonId
         WHERE a.Id = @Id;
        """;

    // Bis I0087 vergibt die Testumgebung Rechte außer dem Administrator.
    public static async Task GewaehreAsync(string verbindungszeichenfolge, string slug, string anmeldename, byte stufe)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = GewaehreRecht;
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@Stufe", stufe);
        var zeilen = await befehl.ExecuteNonQueryAsync();
        Assert.That(zeilen, Is.EqualTo(1), $"Recht {stufe} für {anmeldename} auf {slug}");
    }

    private const string SetzeStufe = """
        UPDATE r
           SET r.Stufe = @Stufe
          FROM dbo.BoardRecht r
          JOIN dbo.Board      b ON b.Id = r.BoardId
          JOIN dbo.Benutzer   u ON u.Id = r.BenutzerId
         WHERE b.Slug = @Slug
           AND u.Anmeldename = @Anmeldename;
        """;

    // Ändert ein bestehendes Recht ohne Ereignis — so sieht ein offenes Fenster die Änderung erst an der Antwort seiner nächsten Anfrage.
    public static async Task SetzeStufeAsync(string verbindungszeichenfolge, string slug, string anmeldename, byte stufe)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = SetzeStufe;
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@Stufe", stufe);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1), $"Stufe {stufe} für {anmeldename} auf {slug}");
    }

    // Aufgabe, Zuständige, Platz, Aufgabenereignis, Spaltenwechsel und der Zähler aller Kreise.
    public static async Task<long[]> BestandAsync(string verbindungszeichenfolge)
    {
        string[] abfragen =
        [
            "SELECT COUNT_BIG(*) FROM dbo.Aufgabe",
            "SELECT COUNT_BIG(*) FROM dbo.AufgabeZustaendige",
            "SELECT COUNT_BIG(*) FROM dbo.Platz",
            "SELECT COUNT_BIG(*) FROM dbo.AufgabeEreignis",
            "SELECT COUNT_BIG(*) FROM dbo.Spaltenwechsel",
            "SELECT ISNULL(SUM(Letzte), 0) FROM dbo.Nummernkreis"
        ];
        var bestand = new long[abfragen.Length];
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        for (var index = 0; index < abfragen.Length; index++)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = abfragen[index];
            bestand[index] = Convert.ToInt64(await befehl.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
        }

        return bestand;
    }

    public static async Task<string> ZustaendigeAsync(string verbindungszeichenfolge, Guid aufgabe)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LiesZustaendige;
        befehl.Parameters.AddWithValue("@Id", aufgabe);
        var wert = await befehl.ExecuteScalarAsync();
        if (wert is string kuerzel)
        {
            return kuerzel;
        }

        return "";
    }
}

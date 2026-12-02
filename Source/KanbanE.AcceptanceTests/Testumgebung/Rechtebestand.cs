using KanbanE.BL.Benutzer;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed // Ziel und Stufen sind aus dem gespeicherten Wert aufgelöst: der Wert selbst trägt nur die Benutzer-Id des Ziels.
internal sealed record Rechtereignis(string Art, string? AlteStufe, string? NeueStufe, string Ziel, string Handelnder);

// Bestände und Nachweise, die keine Anwendungsabfrage hergibt: Benutzer mit Namen, Zustand der Rechte, Ereignisse (bis I0043).
internal static class Rechtebestand
{
    private const string LegePersonUndBenutzerAn = """
        DECLARE @PersonId INT;

        INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
             VALUES (@Kuerzel, @Name, 1, SYSDATETIMEOFFSET());

            SET @PersonId = SCOPE_IDENTITY();

        INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
             VALUES (@PersonId, @Anmeldename, @PasswortHash, 0, 0, SYSDATETIMEOFFSET());
        """;

    public static async Task LegeBenutzerAnAsync(string verbindungszeichenfolge, string kuerzel, string name, string anmeldename, string passwort)
    {
        var hash = new Passwort(new Zufall()).Hashe(passwort);
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LegePersonUndBenutzerAn;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        befehl.Parameters.AddWithValue("@Name", name);
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        befehl.Parameters.AddWithValue("@PasswortHash", hash.Wert);
        await befehl.ExecuteNonQueryAsync();
    }

    // „Zustand unverändert“: alle Rechtezeilen aller Boards samt Seit und die Zahl der Boardereignisse.
    public static async Task<string> ZustandAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT(
                       (SELECT STRING_AGG(CONCAT(r.BoardId, ':', r.BenutzerId, ':', r.Stufe, ':', FORMAT(r.StufeSeit, 'O')), ';')
                               WITHIN GROUP (ORDER BY r.BoardId, r.BenutzerId)
                          FROM dbo.BoardRecht r),
                       '|',
                       (SELECT COUNT(*) FROM dbo.BoardEreignis));
            """;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }

    public static async Task<IReadOnlyList<Rechtereignis>> RechtereignisseAsync(string verbindungszeichenfolge, string slug)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT e.Art, JSON_VALUE(e.AlterWert, '$.stufe'), JSON_VALUE(e.NeuerWert, '$.stufe'), zp.Kuerzel, p.Kuerzel
              FROM dbo.BoardEreignis e
              JOIN dbo.Board         b ON b.Id = e.BoardId
              JOIN dbo.Benutzer      u ON u.Id = e.BenutzerId
              JOIN dbo.Person        p ON p.Id = u.PersonId
              JOIN dbo.Benutzer      z ON z.Id = CAST(JSON_VALUE(COALESCE(e.NeuerWert, e.AlterWert), '$.benutzerId') AS INT)
              JOIN dbo.Person       zp ON zp.Id = z.PersonId
             WHERE b.Slug = @Slug
               AND e.Art LIKE 'recht.%'
             ORDER BY e.Nr;
            """;
        befehl.Parameters.AddWithValue("@Slug", slug);
        await using var leser = await befehl.ExecuteReaderAsync();
        var ereignisse = new List<Rechtereignis>();
        while (await leser.ReadAsync())
        {
            ereignisse.Add(new Rechtereignis(leser.GetString(0), TextOderNull(leser, 1), TextOderNull(leser, 2), leser.GetString(3), leser.GetString(4)));
        }

        return ereignisse;
    }

    public static async Task<string> AlleEreigniswerteAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT STRING_AGG(CONCAT(AlterWert, '|', NeuerWert), ';') FROM dbo.BoardEreignis;";
        return (await befehl.ExecuteScalarAsync()) as string ?? "";
    }

    private static string? TextOderNull(SqlDataReader leser, int spalte)
    {
        if (leser.IsDBNull(spalte))
        {
            return null;
        }

        return leser.GetString(spalte);
    }
}

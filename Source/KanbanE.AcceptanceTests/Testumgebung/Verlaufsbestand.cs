using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Bis I0129 kennt keine API einen Zugang oder eine Bewegung auf einem zweiten Board: die Testumgebung schreibt die Zeile der Spaltenwechsel selbst, so wie die Anwendung sie schriebe (I0113 B1821).
internal static class Verlaufsbestand
{
    private const string FuegeWechselEin = """
        INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
             SELECT DATEADD(SECOND, @Sekunden, SYSDATETIMEOFFSET()), DATEADD(MINUTE, 10, SYSDATETIMEOFFSET()), @Nachgetragen, @BenutzerId, @PersonId, @AufgabeId, b.Id, von.Id, nach.Id
               FROM dbo.Board  b
               JOIN dbo.Spalte nach ON nach.BoardId = b.Id AND nach.Name = @Nach
          LEFT JOIN dbo.Spalte von  ON von.BoardId = b.Id AND von.Name = @Von
              WHERE b.Slug = @Slug;
        """;

    // `von` null ist ein Zugang; der Zeitpunkt liegt `sekunden` nach der Gegenwart des Aufrufs, die Schreibzeit dahinter (die Tabelle verlangt Zeitpunkt ≤ Schreibzeit).
    public static async Task FuegeWechselAsync(string verbindung, Guid aufgabe, string slug, string? von, string nach, int sekunden, int benutzerId, int personId, bool nachgetragen = false)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = FuegeWechselEin;
        befehl.Parameters.AddWithValue("@Sekunden", sekunden);
        befehl.Parameters.AddWithValue("@Nachgetragen", nachgetragen);
        befehl.Parameters.AddWithValue("@BenutzerId", benutzerId);
        befehl.Parameters.AddWithValue("@PersonId", personId);
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Nach", nach);
        befehl.Parameters.AddWithValue("@Von", (object?)von ?? DBNull.Value);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1), $"Wechsel auf {slug} nach {nach}");
    }
}

using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Bis I0129 kennt keine API einen Zugang oder eine Bewegung auf einem zweiten Board: die Testumgebung schreibt die Zeile der Spaltenwechsel selbst, so wie die Anwendung sie schriebe (I0113 B1821).
internal static class Verlaufsbestand
{
    private const string FuegeWechselEin = """
        INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
             SELECT DATEADD(MINUTE, @Minuten, SYSDATETIMEOFFSET()), SYSDATETIMEOFFSET(), 0, @BenutzerId, @PersonId, @AufgabeId, b.Id, von.Id, nach.Id
               FROM dbo.Board  b
               JOIN dbo.Spalte nach ON nach.BoardId = b.Id AND nach.Name = @Nach
          LEFT JOIN dbo.Spalte von  ON von.BoardId = b.Id AND von.Name = @Von
              WHERE b.Slug = @Slug;
        """;

    // `von` null ist ein Zugang; die Zeit liegt `minuten` nach der Gegenwart des Aufrufs (Aufgaben dieser Welt entstehen sekundenlang vorher).
    public static async Task FuegeWechselAsync(string verbindung, Guid aufgabe, string slug, string? von, string nach, int minuten, int benutzerId, int personId)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = FuegeWechselEin;
        befehl.Parameters.AddWithValue("@Minuten", minuten);
        befehl.Parameters.AddWithValue("@BenutzerId", benutzerId);
        befehl.Parameters.AddWithValue("@PersonId", personId);
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        befehl.Parameters.AddWithValue("@Slug", slug);
        befehl.Parameters.AddWithValue("@Nach", nach);
        befehl.Parameters.AddWithValue("@Von", (object?)von ?? DBNull.Value);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1), $"Wechsel auf {slug} nach {nach}");
    }
}

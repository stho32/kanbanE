using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Bewegungshistorie
{
    public static async Task<HistorischerZug> LiesEinzigenWechselAsync(string verbindung, Guid aufgabe)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            SELECT von.Name, nach.Name, p.Kuerzel, w.Zeitpunkt, w.GeschriebenAm, w.Nachgetragen
              FROM dbo.Spaltenwechsel w
              JOIN dbo.Spalte von ON von.Id = w.VonSpalteId
              JOIN dbo.Spalte nach ON nach.Id = w.NachSpalteId
              JOIN dbo.Person p ON p.Id = w.PersonId
             WHERE w.AufgabeId = @AufgabeId;
            """;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        await using var leser = await befehl.ExecuteReaderAsync();
        Assert.That(await leser.ReadAsync(), Is.True, "der Wechsel mitsamt handelnder Person fehlt");
        var zug = new HistorischerZug(leser.GetString(0), leser.GetString(1), leser.GetString(2), leser.GetFieldValue<DateTimeOffset>(3));
        Assert.That(leser.GetFieldValue<DateTimeOffset>(4), Is.EqualTo(zug.Zeitpunkt));
        Assert.That(leser.GetBoolean(5), Is.False);
        Assert.That(await leser.ReadAsync(), Is.False, "es steht genau ein Spaltenwechsel in der Historie");
        return zug;
    }
}

internal sealed record HistorischerZug(string Von, string Nach, string Person, DateTimeOffset Zeitpunkt);

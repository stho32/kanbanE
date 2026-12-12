using System.Text.Json;
using Microsoft.Data.SqlClient;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed record Kommentarzeile(string Text, DateTimeOffset Zeitpunkt, DateTimeOffset GeschriebenAm, bool Nachgetragen);

// R00120 (I0241): Bausteine des Nachtragens eines Kommentars über die API; die Zeilen kommen aus der Test-Datenbank, die Körper bleiben roh.
internal static class Kommentarnachtrag
{
    public const string VorVerlauf = "zeitpunkt.vor-verlauf";
    public const string Zukunft = "zeitpunkt.zukunft";
    public const string ZuFrueh = "zeitpunkt.zu-frueh";

    public static string Koerper(string text, string? zeitpunktJson, string zusatz = "")
    {
        var zeitpunkt = "";
        if (zeitpunktJson is not null)
        {
            zeitpunkt = $",\"zeitpunkt\":{zeitpunktJson}";
        }

        return $$"""{"text":{{JsonSerializer.Serialize(text)}}{{zeitpunkt}}{{zusatz}}}""";
    }

    public static async Task<IReadOnlyList<Kommentarzeile>> ZeilenAsync(string verbindung, Guid aufgabe)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = "SELECT Text, Zeitpunkt, GeschriebenAm, Nachgetragen FROM dbo.AufgabeKommentar WHERE AufgabeId = @AufgabeId ORDER BY Id;";
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        await using var leser = await befehl.ExecuteReaderAsync();
        var zeilen = new List<Kommentarzeile>();
        while (await leser.ReadAsync())
        {
            zeilen.Add(new Kommentarzeile(leser.GetString(0), leser.GetFieldValue<DateTimeOffset>(1), leser.GetFieldValue<DateTimeOffset>(2), leser.GetBoolean(3)));
        }

        return zeilen;
    }

    // Stand und Änderungszeit der Aufgabe: ein Kommentar ändert beides nie (ADR-0048 Festlegung 4).
    public static async Task<string> StandAsync(string verbindung, Guid aufgabe)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = "SELECT CONCAT(Version, '|', FORMAT(GeaendertAm, 'O')) FROM dbo.Aufgabe WHERE Id = @AufgabeId;";
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        return (string)(await befehl.ExecuteScalarAsync())!;
    }

    public static JsonElement DannIstNachgetragen(Apiantwort antwort, DateTimeOffset zeitpunkt, string text)
    {
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var kommentar = json.RootElement.Clone();
        Assert.That(kommentar.GetProperty("text").GetString(), Is.EqualTo(text));
        Assert.That(kommentar.GetProperty("zeitpunkt").GetDateTimeOffset(), Is.EqualTo(zeitpunkt));
        Assert.That(kommentar.GetProperty("nachgetragen").GetBoolean(), Is.True);
        Assert.That(kommentar.GetProperty("geschriebenAm").GetDateTimeOffset(), Is.EqualTo(DateTimeOffset.UtcNow).Within(TimeSpan.FromMinutes(5)), "die Schreibzeit setzt der Server");
        return kommentar;
    }

    public static void DannWurdeAbgewiesen(Apiantwort antwort, int status, string code)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{code}\"}}"));
    }
}

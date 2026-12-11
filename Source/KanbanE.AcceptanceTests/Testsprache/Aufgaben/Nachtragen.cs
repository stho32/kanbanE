using System.Globalization;
using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed record Historienzeile(DateTimeOffset Zeitpunkt, DateTimeOffset GeschriebenAm, bool Nachgetragen, int BenutzerId, int? PersonId);

// R00113 (I0041): Anlegen und Bewegen mit früherem Zeitpunkt über die API; die Zeilen der Historie werden aus der Test-Datenbank gelesen,
// bis ein Leser (I0043) gebaut ist. Die Uhr des Servers lässt sich im echten Programm nicht stellen: Zeiten hängen an der Uhr des Tests.
internal static class Nachtragen
{
    public const string Entwicklung = AufgabeAnlegen.Board;
    public const string RechtFehlt = "zeitpunkt.recht-fehlt";
    public const string Ungueltig = "zeitpunkt.ungueltig";

    public static string Rumpf(string titel, string? zeitpunktJson, string zusatz = "")
    {
        var zeitpunkt = "";
        if (zeitpunktJson is not null)
        {
            zeitpunkt = $",\"zeitpunkt\":{zeitpunktJson}";
        }

        return $$"""{"titel":"{{titel}}","board":"{{Entwicklung}}"{{zeitpunkt}}{{zusatz}}}""";
    }

    public static string Zug(Guid aufgabe, int spalte, string? zeitpunktJson, string zusatz = "")
    {
        var zeitpunkt = "";
        if (zeitpunktJson is not null)
        {
            zeitpunkt = $",\"zeitpunkt\":{zeitpunktJson}";
        }

        return $$"""{"aufgabe":"{{aufgabe}}","spalte":{{spalte}}{{zeitpunkt}}{{zusatz}}}""";
    }

    public static string Text(string wert) => JsonSerializer.Serialize(wert);

    public static string Iso(DateTimeOffset zeit) => zeit.ToString("O", CultureInfo.InvariantCulture);

    public static Guid IdAus(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return Guid.Parse(json.RootElement.GetProperty("id").GetString()!);
    }

    public static async Task<IReadOnlyList<Historienzeile>> LiesAsync(string verbindung, string tabelle, Guid aufgabe)
    {
        Assert.That(tabelle, Is.AnyOf("dbo.AufgabeEreignis", "dbo.Spaltenwechsel"));
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = $"""
            SELECT Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId
              FROM {tabelle}
             WHERE AufgabeId = @AufgabeId
             ORDER BY Nr;
            """;
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        await using var leser = await befehl.ExecuteReaderAsync();
        var zeilen = new List<Historienzeile>();
        while (await leser.ReadAsync())
        {
            int? person = null;
            if (!leser.IsDBNull(4))
            {
                person = leser.GetInt32(4);
            }

            zeilen.Add(new Historienzeile(leser.GetFieldValue<DateTimeOffset>(0), leser.GetFieldValue<DateTimeOffset>(1), leser.GetBoolean(2),
                leser.GetInt32(3), person));
        }

        return zeilen;
    }

    public static async Task<DateTimeOffset> AngelegtAmAsync(string verbindung, Guid aufgabe)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = "SELECT AngelegtAm FROM dbo.Aufgabe WHERE Id = @AufgabeId;";
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        return (DateTimeOffset)(await befehl.ExecuteScalarAsync())!;
    }

    public static void DannIstNachgetragen(IReadOnlyList<Historienzeile> zeilen, int index, DateTimeOffset zeitpunkt, DateTimeOffset beginn, int benutzer, int person)
    {
        var zeile = zeilen[index];
        Assert.That(zeile.Zeitpunkt, Is.EqualTo(zeitpunkt));
        Assert.That(zeile.Nachgetragen, Is.True);
        Assert.That(zeile.GeschriebenAm, Is.InRange(beginn, DateTimeOffset.UtcNow), "die Schreibzeit setzt der Server");
        Assert.That(zeile.BenutzerId, Is.EqualTo(benutzer));
        Assert.That(zeile.PersonId, Is.EqualTo(person));
    }

    public static void DannIstNichtNachgetragen(Historienzeile zeile, DateTimeOffset beginn)
    {
        Assert.That(zeile.Nachgetragen, Is.False);
        Assert.That(zeile.Zeitpunkt, Is.EqualTo(zeile.GeschriebenAm));
        Assert.That(zeile.GeschriebenAm, Is.InRange(beginn, DateTimeOffset.UtcNow));
    }
}

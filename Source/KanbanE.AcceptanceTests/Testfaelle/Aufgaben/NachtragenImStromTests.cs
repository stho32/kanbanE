using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;
using static KanbanE.AcceptanceTests.Testsprache.Aufgaben.Nachtragen;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00113 (I0041) F0071/F0072: der Strom meldet die Schreibzeit und die Nummer der Zeile, nie den fachlichen Zeitpunkt, mit derselben Felderliste wie ohne Nachtrag.
[TestFixture]
[Category("Akzeptanz")]
public sealed class NachtragenImStromTests
{
    [Test]
    public async Task Wenn_mi_nachgetragen_anlegt_und_bewegt_dann_meldet_der_Strom_Schreibzeit_und_Nummer_der_Zeile()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var beginn = DateTimeOffset.UtcNow;
        var rahmen = new List<(string? Art, JsonElement Daten, string Rohtext)>();
        Guid aufgabe = Guid.Empty;

        await fall.LiesStromAsync(mi, "entwicklung", async lies =>
        {
            var angelegt = await fall.WennRohAngelegtWirdAsync(mi, Rumpf("Altlast", Text("2026-03-01T09:00:00+01:00")).Replace("\"board\":\"entwicklung\"",
                $"\"board\":\"entwicklung\",\"spalte\":{eZu}", StringComparison.Ordinal));
            aufgabe = IdAus(angelegt);
            rahmen.Add(Nimm(await lies()));
            var bewegt = await fall.WennRohBewegtWirdAsync(mi, Zug(aufgabe, eIn, Text("2026-03-02T10:00:00+01:00")));
            Assert.That(bewegt.Status, Is.EqualTo(200), bewegt.Inhalt);
            rahmen.Add(Nimm(await lies()));
        });

        Assert.That(rahmen.Select(eintrag => eintrag.Art), Is.EqualTo(new[] { "aufgabe.angelegt", "aufgabe.bewegt" }));
        foreach (var eintrag in rahmen)
        {
            Assert.That(eintrag.Daten.GetProperty("zeit").GetDateTimeOffset(), Is.InRange(beginn.AddSeconds(-1), DateTimeOffset.UtcNow.AddSeconds(1)), "Schreibzeit");
            Assert.That(eintrag.Rohtext, Does.Not.Contain("2026-03-0").And.Not.Contain("zeitpunkt").And.Not.Contain("nachgetragen"));
        }

        Assert.That(rahmen[0].Daten.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "art", "board", "zeit", "aufgabe", "spalte" }));
        Assert.That(rahmen[1].Daten.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "id", "art", "board", "zeit", "aufgabe", "spalte", "vonSpalte" }));
        Assert.That(rahmen[0].Daten.GetProperty("id").GetInt64(), Is.EqualTo(await LiesNummerAsync(fall.Testdatenbank, "dbo.AufgabeEreignis", aufgabe)));
        Assert.That(rahmen[1].Daten.GetProperty("id").GetInt64(), Is.EqualTo(await LiesNummerAsync(fall.Testdatenbank, "dbo.Spaltenwechsel", aufgabe, nachSpalte: eIn)));
    }

    private static (string? Art, JsonElement Daten, string Rohtext) Nimm(Stromrahmen? rahmen)
    {
        Assert.That(rahmen, Is.Not.Null, "der Strom lieferte keinen Rahmen");
        var daten = JsonDocument.Parse(rahmen!.Daten).RootElement.Clone();
        return (rahmen.Art, daten, rahmen.Daten);
    }

    private static async Task<long> LiesNummerAsync(string verbindung, string tabelle, Guid aufgabe, int? nachSpalte = null)
    {
        Assert.That(tabelle, Is.AnyOf("dbo.AufgabeEreignis", "dbo.Spaltenwechsel"));
        var zusatz = "";
        if (nachSpalte is int spalte)
        {
            zusatz = $" AND NachSpalteId = {spalte}";
        }

        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = $"SELECT Nr FROM {tabelle} WHERE AufgabeId = @AufgabeId{zusatz} ORDER BY Nr DESC;";
        befehl.Parameters.AddWithValue("@AufgabeId", aufgabe);
        return (long)(await befehl.ExecuteScalarAsync())!;
    }
}

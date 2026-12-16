using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// R00161 (I0047, B1688): die Beschreibung nennt die Abweisung 503 `anfrage.zu-viele` einmal im Block `ausweis` und in der OpenAPI-Beschreibung, je Weg nur an den Wegen,
// die einen Key annehmen — neben ihrem eigenen 503-Code —; die Größen halten ihre Grenzen (Angriffsmatrix-I0047 Entscheidung E4).
[TestFixture]
[Category("Akzeptanz")]
public sealed class FlutBeschreibungTests
{
    private const string Code = "anfrage.zu-viele";

    [Test]
    public async Task Wenn_die_Beschreibung_gelesen_wird_dann_nennt_sie_die_Flutabweisung_einmal_im_Ausweis_und_je_Weg_nur_an_den_Wegen_mit_Key()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        var kurz = await keys.RufeAsync("GET", "/api/endpunkte", keys.Factory);
        var voll = await keys.RufeAsync("GET", "/api/endpunkte?format=voll", keys.Factory);
        var dokument = await keys.RufeAsync("GET", "/api/openapi.json", keys.Factory);

        TestContext.Out.WriteLine($"Messung Kurzform {kurz.Koerperbytes.Length} Byte, Vollform {voll.Koerperbytes.Length} Byte (Grenzen 24576 und 49152, Schwelle 22118), vorher 17712 und ungemessen");
        Assert.That(kurz.Koerperbytes.Length, Is.LessThanOrEqualTo(Endpunktgrenzen.Kurzformschwelle));
        Assert.That(voll.Koerperbytes.Length, Is.LessThanOrEqualTo(Endpunktgrenzen.Vollform));
        foreach (var (name, antwort) in new[] { ("Kurzform", kurz), ("Vollform", voll) })
        {
            using var wurzel = JsonDocument.Parse(antwort.Inhalt);
            var ausweis = wurzel.RootElement.GetProperty("ausweis").GetRawText();
            Assert.That(Zaehle(ausweis, Code), Is.EqualTo(1), $"{name}: der Block ausweis nennt {Code} genau einmal");
            Assert.That(ausweis, Does.Contain("Retry-After: 1"));
            Assert.That(Zaehle(antwort.Inhalt, Code), Is.EqualTo(1), $"{name}: sonst steht der Code nirgends in der Liste (Größenbudget)");
        }

        using var openapi = JsonDocument.Parse(dokument.Inhalt);
        var info = openapi.RootElement.GetProperty("info").GetProperty("description").GetString()!;
        Assert.That(Zaehle(info, Code), Is.EqualTo(1), "die OpenAPI-Beschreibung nennt den Code genau einmal");
        Assert.That(info, Does.Contain("Retry-After: 1"));
        var mitKey = 0;
        var wegeInsgesamt = 0;
        foreach (var weg in openapi.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in weg.Value.EnumerateObject().Where(eintrag => eintrag.Value.ValueKind == JsonValueKind.Object && eintrag.Value.TryGetProperty("responses", out _)))
            {
                wegeInsgesamt++;
                var antworten = operation.Value.GetProperty("responses");
                var nenntFlut = antworten.TryGetProperty("503", out var fehler503) && fehler503.GetProperty("description").GetString()!.Contains(Code, StringComparison.Ordinal);
                var nimmtKeyAn = Zugangsgrenze(operation.Value) == "auch-key";
                Assert.That(nenntFlut, Is.EqualTo(nimmtKeyAn), $"{operation.Name.ToUpperInvariant()} {weg.Name}: die Flutabweisung steht genau an den Wegen mit Key");
                mitKey += nimmtKeyAn ? 1 : 0;
            }
        }

        Assert.That(mitKey, Is.GreaterThan(50), "Positivkontrolle: die Wege mit Key sind dabei");
        Assert.That(wegeInsgesamt, Is.GreaterThan(mitKey), "Positivkontrolle: es gibt auch Wege ohne Key");
        var strom = openapi.RootElement.GetProperty("paths").GetProperty("/api/ereignisse").GetProperty("get").GetProperty("responses").GetProperty("503").GetProperty("description").GetString()!;
        Assert.That(strom, Does.Contain("strom.zu-viele").And.Contain(Code), "der Strom nennt beide Codes unter 503");
        var info503 = openapi.RootElement.GetProperty("paths").GetProperty("/api/boards/{slug}/info").GetProperty("put").GetProperty("responses").GetProperty("503").GetProperty("description").GetString()!;
        Assert.That(info503, Does.Contain("info.zu-schnell").And.Contain(Code), "das Setzen des Info-Texts nennt beide Codes unter 503");
    }

    private static string Zugangsgrenze(JsonElement operation)
    {
        var sicherheit = operation.TryGetProperty("security", out var eintraege) ? eintraege.GetRawText() : "";
        return sicherheit.Contains("Key", StringComparison.Ordinal) ? "auch-key" : "sitzung";
    }

    private static int Zaehle(string text, string suche)
    {
        var anzahl = 0;
        for (var stelle = text.IndexOf(suche, StringComparison.Ordinal); stelle >= 0; stelle = text.IndexOf(suche, stelle + suche.Length, StringComparison.Ordinal))
        {
            anzahl++;
        }

        return anzahl;
    }
}

using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00111 K5 (I0032, F0063 B1112): die Beschreibung der Instanz nennt den Kopf X-KanbanE-Wer an jedem Weg mit Key-Zugang (A00111, ADR-0072 Festlegung 8).
[TestFixture]
[Category("Akzeptanz")]
public sealed class AlsAgentBeschreibungTests
{
    private const int GrenzeOpenapiInByte = 327_680;
    // PO #80 (po-entscheidungen.md Zeile 478): Grenze von /api/endpunkte 40 960 Byte, Schwelle 36 864 Byte (90 %); erreichen heißt Frage an den PO.
    private const int GrenzeEndpunkteInByte = 40_960;
    private static readonly ImmutableArray<string> Codes = ["wer.ungueltig", "wer.unbekannt", "wer.keine-vertretung", "wer.stillgelegt", "wer.umbenannt"];

    [Test]
    public async Task Wenn_ein_Agent_die_Wege_nachliest_dann_nennt_jeder_Key_Weg_den_Kopf_samt_400_und_403_und_die_Grenzen_halten()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var openapi = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/openapi.json", KoerperbytesLesen: true));
        var endpunkte = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte", KoerperbytesLesen: true));
        TestContext.Progress.WriteLine($"Größe openapi.json {openapi.Koerperbytes.Length} Byte (Grenze {GrenzeOpenapiInByte}), endpunkte {endpunkte.Koerperbytes.Length} Byte (Grenze {GrenzeEndpunkteInByte})");
        Assert.That(openapi.Koerperbytes.Length, Is.LessThanOrEqualTo(GrenzeOpenapiInByte));
        Assert.That(endpunkte.Koerperbytes.Length, Is.LessThanOrEqualTo(GrenzeEndpunkteInByte));

        using var dokument = JsonDocument.Parse(openapi.Inhalt);
        var keyWege = 0;
        var anderePfade = 0;
        foreach (var pfad in dokument.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var weg in pfad.Value.EnumerateObject())
            {
                var grenze = weg.Value.GetProperty("x-zugangsgrenze").GetString();
                var parameter = HeaderParameterNamen(weg.Value);
                if (grenze != "auch-key")
                {
                    Assert.That(parameter, Does.Not.Contain(AlsAgent.Kopf), $"{weg.Name} {pfad.Name} nimmt keinen Key an");
                    anderePfade++;
                    continue;
                }

                keyWege++;
                Assert.That(parameter, Does.Contain(AlsAgent.Kopf), $"{weg.Name} {pfad.Name}");
                var antworten = weg.Value.GetProperty("responses");
                Assert.That(antworten.GetProperty("400").GetProperty("description").GetString(), Does.Contain("wer.ungueltig"), $"{weg.Name} {pfad.Name}");
                var beschreibung403 = antworten.GetProperty("403").GetProperty("description").GetString();
                foreach (var code in Codes.Skip(1))
                {
                    Assert.That(beschreibung403, Does.Contain(code), $"{weg.Name} {pfad.Name}");
                }
            }
        }

        Assert.That(keyWege, Is.GreaterThanOrEqualTo(36), "Positivkontrolle: die Key-Wege wurden gelesen");
        Assert.That(anderePfade, Is.GreaterThan(20), "Positivkontrolle: auch die übrigen Wege wurden gelesen");
    }

    [Test]
    public async Task Wenn_ein_Agent_den_Ausweis_nachliest_dann_nennen_Wegliste_und_Seite_Form_Regeln_Codes_und_Beispiel()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var liste = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte"));
        var seite = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api"));

        using var dokument = JsonDocument.Parse(liste.Inhalt);
        var wer = dokument.RootElement.GetProperty("ausweis").GetProperty("wer");
        Assert.That(wer.GetProperty("kopf").GetString(), Is.EqualTo(AlsAgent.Kopf));
        Assert.That(wer.GetProperty("form").GetString(), Does.Contain("a–z").And.Contain("0–9").And.Contain("1–8"));
        Assert.That(wer.GetProperty("regeln").GetString(), Does.Contain("höchstens einmal").And.Contain("nie ein anderer Mensch"));
        Assert.That(wer.GetProperty("codes").EnumerateArray().Select(code => code.GetString()), Is.EquivalentTo(Codes));
        Assert.That(wer.GetProperty("beispiel").GetString(), Does.Contain(AlsAgent.Kopf));
        Assert.That(seite.Inhalt, Does.Contain(AlsAgent.Kopf));
        foreach (var code in Codes)
        {
            Assert.That(seite.Inhalt, Does.Contain(code), "die Seite nennt " + code);
        }
    }

    private static IReadOnlyList<string> HeaderParameterNamen(JsonElement weg)
    {
        var hatParameter = weg.TryGetProperty("parameters", out var parameter);
        if (!hatParameter)
        {
            return [];
        }

        return parameter.EnumerateArray().Where(eintrag => eintrag.GetProperty("in").GetString() == "header").Select(eintrag => eintrag.GetProperty("name").GetString()!).ToList();
    }
}

using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00111 K5 (I0032, F0063 B1112): die Beschreibung der Instanz nennt den Kopf X-KanbanE-Wer an jedem Weg mit Key-Zugang (A00111, ADR-0072 Festlegung 8).
[TestFixture]
[Category("Akzeptanz")]
public sealed class AlsAgentBeschreibungTests
{
    // I0074 (R00165): mit dem Weg „Reservierungen eines Boards lesen“ (Schema und die festen Antworten jedes Weges) misst openapi.json 329 101 Byte; die Grenze steigt von 320 auf 323 KiB.
    private const int GrenzeOpenapiInByte = 330_752;
    private static readonly ImmutableArray<string> Codes = ["wer.ungueltig", "wer.unbekannt", "wer.keine-vertretung", "wer.stillgelegt", "wer.umbenannt"];

    [Test]
    public async Task Wenn_ein_Agent_die_Wege_nachliest_dann_nennt_jeder_Key_Weg_den_Kopf_samt_400_und_403_und_die_Grenzen_halten()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var openapi = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/openapi.json", KoerperbytesLesen: true));
        var endpunkte = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte", KoerperbytesLesen: true));
        var vollform = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte?format=voll", KoerperbytesLesen: true));
        TestContext.Progress.WriteLine($"Größe openapi.json {openapi.Koerperbytes.Length} Byte (Grenze {GrenzeOpenapiInByte}), endpunkte {endpunkte.Koerperbytes.Length} Byte " +
            $"(Grenze {Endpunktgrenzen.Kurzform}), Vollform {vollform.Koerperbytes.Length} Byte (Grenze {Endpunktgrenzen.Vollform})");
        Assert.That(openapi.Koerperbytes.Length, Is.LessThanOrEqualTo(GrenzeOpenapiInByte));
        Assert.That(endpunkte.Koerperbytes.Length, Is.LessThanOrEqualTo(Endpunktgrenzen.Kurzform));
        Assert.That(vollform.Koerperbytes.Length, Is.LessThanOrEqualTo(Endpunktgrenzen.Vollform));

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

    // T9, R00134: ein Agent ohne Vorwissen liest die Kurzform, holt die Einzelheiten des einen Wegs und baut daraus seinen Aufruf.
    [Test]
    public async Task Wenn_ein_Agent_nur_die_Kurzform_und_die_Einzelheiten_eines_Wegs_liest_dann_legt_er_ein_Board_an_und_liest_weniger_als_30_KB()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var kurzform = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte", KoerperbytesLesen: true));
        using var liste = JsonDocument.Parse(kurzform.Inhalt);
        var anlegen = liste.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Single(weg => weg.GetProperty("methode").GetString() == "POST" && weg.GetProperty("pfad").GetString() == "/api/boards");
        Assert.That(anlegen.GetProperty("zugangsgrenze").GetString(), Is.EqualTo("auch-key"));
        var weg = anlegen.GetProperty("pfad").GetString();

        var einzelheiten = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/endpunkte?weg={weg}", KoerperbytesLesen: true));
        using var scheibe = JsonDocument.Parse(einzelheiten.Inhalt);
        var post = scheibe.RootElement.GetProperty("operationen").EnumerateArray().Single(operation => operation.GetProperty("methode").GetString() == "POST");
        var pflichtfelder = post.GetProperty("koerper").GetProperty("definition").GetProperty("required").EnumerateArray().Select(feld => feld.GetString()!).ToArray();
        Assert.That(pflichtfelder, Is.EqualTo(new[] { "titel" }));
        var koerper = JsonSerializer.Serialize(pflichtfelder.ToDictionary(feld => feld, feld => "Agentenboard aus der Kurzform"));

        var antwort = await fall.RufeAsync("POST", weg!, koerper);

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(kurzform.Koerperbytes.Length + einzelheiten.Koerperbytes.Length, Is.LessThan(30_720));
    }

    // D1, R00134: mit gültigem Key, ohne Anmeldung und mit ungültigem Key kommen dieselben Bytes.
    [Test]
    public async Task Wenn_dieselbe_Abfrage_mit_gueltigem_Key_kommt_dann_gleicht_die_Antwort_der_ohne_Anmeldung_byte_fuer_byte()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        foreach (var abfrage in new[] { "", "?format=voll", "?weg=/api/boards", "?weg=/api/gibt-es-nicht-1", "?weg=a&weg=b" })
        {
            var ohne = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte" + abfrage, KoerperbytesLesen: true));
            var mitKey = await fall.Keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte" + abfrage, Autorisierung: fall.Factory, KoerperbytesLesen: true));
            Assert.That(BeschreibungApi.Fingerabdruck(mitKey), Is.EqualTo(BeschreibungApi.Fingerabdruck(ohne)), abfrage);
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

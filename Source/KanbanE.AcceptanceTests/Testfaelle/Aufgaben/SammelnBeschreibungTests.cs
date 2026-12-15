using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00144 (Nacharbeit 1, Befund B2 des Code-Reviews): die ausgelieferte API-Beschreibung von PATCH /api/aufgaben passt zu den tatsächlichen Fehlerantworten. Ein Fehler eines
// Eintrags trägt `fehler` und `eintrag`, ein Fehler des ganzen Aufrufs nur `fehler`; jede echte Antwort wird gegen das Schema gehalten, das die Beschreibung für ihren Status nennt.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SammelnBeschreibungTests
{
    private const string Pfad = "/api/aufgaben";

    [Test]
    public async Task B2_Wenn_der_Sammelweg_einen_Fehler_meldet_dann_nennt_die_Beschreibung_fuer_den_Status_ein_Schema_das_die_echte_Antwort_annimmt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var dokument = await LiesDokumentAsync(fall);
        var langerTitel = new string('x', 201);
        var faelle = new List<(string Name, Apiantwort Antwort, int Status, string Code, int? Eintrag)>
        {
            ("unbekannte Aufgabe an Index 0", await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((Guid.NewGuid(), "\"titel\":\"x\""))), 404, "aufgabe.nicht-gefunden", 0),
            ("ungültiger Titel an Index 1", await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"ok\""), (fall.Rechnung, $"\"titel\":\"{langerTitel}\""))),
                400, "titel.ungueltig", 1),
            ("doppelte Aufgabe an Index 3", await fall.WennSammelGesendetWirdAsync(mi,
                AufgabeLesen.Sammelkoerper((fall.Login, ""), (fall.Rechnung, ""), (fall.Gehalt, ""), (fall.Login, ""))), 400, "sammel.doppelt", 3),
            ("fehlendes Bearbeitungsrecht", await fall.WennSammelGesendetWirdAsync(jb, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"x\""))), 403, "recht.fehlt", 0),
            ("veraltete Version", await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, "\"version\":99,\"titel\":\"x\""))), 409, "aufgabe.veraltet", 0),
            ("leere Liste", await fall.WennSammelGesendetWirdAsync(mi, "{\"aenderungen\":[]}"), 400, "sammel.leer", null),
            ("5001 Einträge", await fall.WennSammelGesendetWirdAsync(mi, "{\"aenderungen\":[" + string.Join(',', Enumerable.Repeat("{}", 5001)) + "]}"), 400, "sammel.zu-gross", null),
            ("kein Objekt", await fall.WennSammelGesendetWirdAsync(mi, "{}"), 400, "anfrage.ungueltig", null),
            ("kein JSON", await fall.WennSammelGesendetWirdAsync(mi, "x", inhaltstyp: "text/plain"), 415, "anfrage.kein-json", null),
            ("ungültiger Wer-Kopf", await fall.WennSammelGesendetWirdAsync(null, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"x\"")), autorisierung: key,
                zusatzkoepfe: AlsAgent.Mit("ENTW")), 400, "wer.ungueltig", null),
            ("fremde Herkunft", await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"x\"")), herkunft: "https://fremd.example"), 403, "herkunft.unzulaessig", null),
            ("ohne Anmeldung", await fall.WennSammelGesendetWirdAsync(null, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"x\""))), 401, "anmeldung.erforderlich", null)
        };

        var abweichungen = new List<string>();
        foreach (var (name, antwort, status, code, eintrag) in faelle)
        {
            Assert.That(antwort.Status, Is.EqualTo(status), $"{name}: {antwort.Inhalt}");
            using var json = JsonDocument.Parse(antwort.Inhalt);
            Assert.That(json.RootElement.GetProperty("fehler").GetString(), Is.EqualTo(code), name);
            Assert.That(json.RootElement.TryGetProperty("eintrag", out var index) ? index.GetInt32() : (int?)null, Is.EqualTo(eintrag), $"{name}: Index nur an Fehlern eines Eintrags");
            var antworten = dokument.GetProperty("paths").GetProperty(Pfad).GetProperty("patch").GetProperty("responses");
            var schema = antworten.GetProperty(status.ToString()).GetProperty("content").GetProperty("application/json").GetProperty("schema");
            Beschreibungspruefung.VergleicheMitSchema(dokument, schema, json.RootElement, $"{name} ({status})", abweichungen);
        }

        Assert.That(abweichungen, Is.Empty, "Die Beschreibung des Sammelwegs nimmt jede echte Fehlerantwort an.");
    }

    // Gegenprobe: wo nur der ganze Aufruf scheitern kann (408, 413, 415), erfindet die Beschreibung keinen Eintragsindex — eine Antwort mit `eintrag` ist dort vertragswidrig.
    [TestCase("408")]
    [TestCase("413")]
    [TestCase("415")]
    public async Task B2_Wenn_nur_der_ganze_Aufruf_scheitern_kann_dann_kennt_das_Schema_keinen_Eintragsindex(string status)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var dokument = await LiesDokumentAsync(fall);
        var schema = dokument.GetProperty("paths").GetProperty(Pfad).GetProperty("patch").GetProperty("responses").GetProperty(status)
            .GetProperty("content").GetProperty("application/json").GetProperty("schema");
        using var erfunden = JsonDocument.Parse("""{"fehler":"anfrage.zu-gross","eintrag":2}""");
        var abweichungen = new List<string>();

        Beschreibungspruefung.VergleicheMitSchema(dokument, schema, erfunden.RootElement, status, abweichungen);

        Assert.That(abweichungen, Is.Not.Empty, $"{status}: ein erfundener Index passt nicht ins Schema");
    }

    private static async Task<JsonElement> LiesDokumentAsync(AufgabeLesen fall)
    {
        var antwort = await fall.WennMitMethodeAufDenSammelpfadGerufenWirdAsync(HttpMethod.Get, null, null, ziel: "/api/openapi.json");
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }
}

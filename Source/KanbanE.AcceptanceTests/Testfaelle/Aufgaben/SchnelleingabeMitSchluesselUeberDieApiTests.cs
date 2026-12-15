using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Angriffsmatrix I0095 S1, S4, S5 und O14 (ADR-0104 Entscheidung 10, ADR-0100): Schnelleingabe und `key` am selben `POST /api/aufgaben` über die echte Schnittstelle.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SchnelleingabeMitSchluesselUeberDieApiTests
{
    private const string Rohtext = "Login @jb class:bug";

    [Test]
    public async Task Wenn_die_Schnelleingabe_mit_key_wiederholt_wird_dann_antwortet_die_Wiederholung_200_mit_dem_gespeicherten_Stand_und_legt_nichts_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await SchnelleingabeUeberDieApiTests.GegebenKlasseUndAnwendungAsync(fall);
        var mi = await fall.MiAsync();

        var erste = await fall.WennEinClientAnlegtAsync(mi, Rohtext, zustaendige: ["mi"], felder: new { schnelleingabe = true, key = "k4" });
        var nachErster = await SchnelleingabeUeberDieApiTests.ZaehleAufgabenAsync(fall);
        var andererText = await fall.WennEinClientAnlegtAsync(mi, "Anderes @pk class:feature due:morgen", zustaendige: ["mi"], felder: new { schnelleingabe = true, key = "k4" });
        var ohneFlag = await fall.WennEinClientAnlegtAsync(mi, "Wörtlich @jb", felder: new { key = "k4", klasse = "bug" });

        Assert.That(erste.Status, Is.EqualTo(201), erste.Inhalt);
        foreach (var wiederholung in new[] { andererText, ohneFlag })
        {
            Assert.That(wiederholung.Status, Is.EqualTo(200), wiederholung.Inhalt);
            using var json = JsonDocument.Parse(wiederholung.Inhalt);
            using var urspruenglich = JsonDocument.Parse(erste.Inhalt);
            Assert.That(json.RootElement.GetProperty("id").GetGuid(), Is.EqualTo(urspruenglich.RootElement.GetProperty("id").GetGuid()));
            Assert.That(json.RootElement.GetProperty("nummer").GetRawText(), Is.EqualTo(urspruenglich.RootElement.GetProperty("nummer").GetRawText()), "keine zweite Nummer");
            Assert.That(json.RootElement.GetProperty("titel").GetString(), Is.EqualTo("Login"));
            Assert.That(json.RootElement.GetProperty("zustaendige")[0].GetString(), Is.EqualTo("jb"));
        }

        Assert.That(await SchnelleingabeUeberDieApiTests.ZaehleAufgabenAsync(fall), Is.EqualTo(nachErster).And.EqualTo(1));
    }

    [Test]
    public async Task Wenn_das_Flag_den_falschen_Typ_hat_dann_ist_es_auch_bei_bekanntem_key_ein_400_und_die_Karte_bleibt()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await SchnelleingabeUeberDieApiTests.GegebenKlasseUndAnwendungAsync(fall);
        var mi = await fall.MiAsync();
        await fall.WennEinClientAnlegtAsync(mi, Rohtext, zustaendige: ["mi"], felder: new { schnelleingabe = true, key = "k4" });

        var antwort = await new AufgabeApi(fall.Instanz).SendeAsync("""{"titel":"x","board":"entwicklung","key":"k4","schnelleingabe":"ja"}""", mi);

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Does.Contain("anfrage.ungueltig"));
        Assert.That(await SchnelleingabeUeberDieApiTests.ZaehleAufgabenAsync(fall), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_zwanzig_Clients_gleichzeitig_mit_einem_key_und_Flag_anlegen_dann_gibt_es_genau_eine_201_neunzehn_200_und_eine_Nummer()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await SchnelleingabeUeberDieApiTests.GegebenKlasseUndAnwendungAsync(fall);
        var mi = await fall.MiAsync();

        var antworten = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            Task.Run(() => fall.WennEinClientAnlegtAsync(mi, Rohtext, zustaendige: ["mi"], felder: new { schnelleingabe = true, key = "k4" }))));

        Assert.That(antworten.Count(antwort => antwort.Status == 201), Is.EqualTo(1), string.Join(" / ", antworten.Select(antwort => antwort.Status)));
        Assert.That(antworten.Count(antwort => antwort.Status == 200), Is.EqualTo(19));
        var ids = antworten.Select(antwort => JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("id").GetGuid()).Distinct();
        Assert.That(ids.Count(), Is.EqualTo(1), "alle nennen dieselbe Karte");
        Assert.That(await SchnelleingabeUeberDieApiTests.ZaehleAufgabenAsync(fall), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Vorschau_mit_key_gerufen_wird_dann_verbraucht_sie_ihn_nicht_und_die_erste_Anlage_ist_eine_201()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await SchnelleingabeUeberDieApiTests.GegebenKlasseUndAnwendungAsync(fall);
        var mi = await fall.MiAsync();
        var vorschau = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/aufgaben/schnelleingabe",
            JsonSerializer.Serialize(new { text = Rohtext, board = "entwicklung", key = "k4", schnelleingabe = true }), "application/json", mi));

        var angelegt = await fall.WennEinClientAnlegtAsync(mi, Rohtext, zustaendige: ["mi"], felder: new { schnelleingabe = true, key = "k4" });

        Assert.That(vorschau.Status, Is.EqualTo(200), vorschau.Inhalt);
        Assert.That(angelegt.Status, Is.EqualTo(201), "die Vorschau hat den Schlüssel nicht verbraucht: " + angelegt.Inhalt);
        Assert.That(await SchnelleingabeUeberDieApiTests.ZaehleAufgabenAsync(fall), Is.EqualTo(1));
    }
}

using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// B1640 (R00158 US-2, Angriffsmatrix I0260 B1–B5, B7–B10, B12, C8, D1, D3, D5, E3): die zwei Direktwege — die Kreisadresse {kreis}/{nummer} und die Rautenform slug#nr an
// GET /api/aufgaben/{guid} — antworten für den Kreis eines Boards, das der Leser nicht sieht, byte-gleich wie für einen Kreis, den es nicht gibt. Je Paar: verborgener Kreis
// gegen dieselbe Form des unbekannten Kreises, mit Sitzung und mit Key. Positivkontrolle: dieselben Aufgaben über die Guid (200) und für mi über beide Wege (200).
[TestFixture]
[Category("Akzeptanz")]
public class KreisadresseOhneOrakelTests
{
    private const string Weg = "/api/aufgaben/";
    private const string Unbekannt = "gibt-es-nicht";
    private static readonly IReadOnlyDictionary<Guid, string> KeineNamen = new Dictionary<Guid, string>();

    // B1–B3: die Kreisadresse und die Rautenform für #2 und #3, gegen dieselbe Form des unbekannten Kreises.
    private static readonly (string Verborgen, string Unbekannt)[] Kernpaare =
    [
        ("zqx7personal/2", "gibt-es-nicht/2"),
        ("zqx7personal/3", "gibt-es-nicht/2"),
        ("zqx7personal%232", "gibt-es-nicht%232"),
        ("zqx7personal%233", "gibt-es-nicht%232")
    ];

    // B4: Schreibweisen, die dasselbe Zeichen meinen — je die gleiche Schreibweise am unbekannten Kreis.
    private static readonly (string Verborgen, string Unbekannt)[] GleichesZeichen =
    [
        ("zqx7persona%6C/2", "gibt-es-nich%74/2"),
        ("%7A%71x7personal/2", "%67ibt-es-nicht/2"),
        ("zqx7personal/%32", "gibt-es-nicht/%32"),
        ("zqx7personal/2/", "gibt-es-nicht/2/"),
        ("zqx7personal/2?x=1", "gibt-es-nicht/2?x=1"),
        ("zqx7personal%232/", "gibt-es-nicht%232/"),
        ("zqx7personal%23%32", "gibt-es-nicht%23%32"),
        ("zqx7persona%6C%232", "gibt-es-nich%74%232")
    ];

    // B5, B7: Schreibweisen, die nicht dasselbe Zeichen sind, und eine Nummer außerhalb: die Antwort hängt nur an der Form, nie an Recht oder Sichtbarkeit.
    private static readonly (string Verborgen, string Unbekannt)[] AndereZeichen =
    [
        ("ZQX7PERSONAL/2", "GIBT-ES-NICHT/2"),
        ("zqx7personal/02", "gibt-es-nicht/02"),
        ("zqx7personal/2%20", "gibt-es-nicht/2%20"),
        ("zqx7personal/-1", "gibt-es-nicht/-1"),
        ("zqx7personal%2F2", "gibt-es-nicht%2F2"),
        ("zqx7personal%00/2", "gibt-es-nicht%00/2"),
        ("zqx7personal%E2%80%8B/2", "gibt-es-nicht%E2%80%8B/2"),
        ("ZQX7PERSONAL%232", "GIBT-ES-NICHT%232"),
        ("zqx7personal%2302", "gibt-es-nicht%2302"),
        ("zqx7personal/9999", "gibt-es-nicht/9999"),
        ("zqx7personal%239999", "gibt-es-nicht%239999")
    ];

    [Test]
    public async Task B1_B2_B3_B8_Wenn_jb_einen_verborgenen_Kreis_ueber_die_Kreisadresse_oder_die_Rautenform_abruft_dann_bekommt_er_dieselbe_404_wie_fuer_einen_unbekannten_Kreis_und_die_Aufgabe_ueber_die_Guid_200()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);

        foreach (var ausweis in Kreisprobe.JbAusweise(welt))
        {
            foreach (var (verborgen, unbekannt) in Kernpaare)
            {
                var antwortV = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + verborgen, ausweis);
                var antwortU = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + unbekannt, ausweis);
                Assert.That(antwortU.Status, Is.EqualTo(404), $"Kontrolle {ausweis.Name} {unbekannt}: {antwortU.Inhalt}");
                Assert.That(Sichtbarkeitsprobe.Fehlercode(antwortU), Is.EqualTo("aufgabe.nicht-gefunden"), $"Kontrolle {ausweis.Name} {unbekannt}");
                Assert.That(Antwortvergleich.Unterschiede($"{ausweis.Name} {verborgen}", antwortV, antwortU, KeineNamen, KeineNamen), Is.Empty,
                    $"{ausweis.Name}: {verborgen} gegen {unbekannt} — {antwortV.Status} {antwortV.Inhalt}");
                Assert.That(Markerscan.Funde(antwortV, [Marker.Text]), Is.Empty, $"{ausweis.Name} {verborgen}: zqx7personal in der Antwort");
            }

            foreach (var name in new[] { "zqx7personal#2", "zqx7personal#3" })
            {
                var ueberGuid = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + welt.Aufgaben[name], ausweis);
                Assert.That(ueberGuid.Status, Is.EqualTo(200), $"Kontrolle {ausweis.Name}: {name} über die Guid sichtbar");
            }
        }
    }

    [Test]
    public async Task B4_B5_B7_Wenn_jb_die_Schreibweisen_des_Kreises_abwandelt_dann_gleicht_jede_Antwort_der_gleichen_Schreibweise_am_unbekannten_Kreis()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);

        foreach (var ausweis in Kreisprobe.JbAusweise(welt))
        {
            foreach (var (verborgen, unbekannt) in GleichesZeichen.Concat(AndereZeichen))
            {
                var antwortV = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + verborgen, ausweis);
                var antwortU = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + unbekannt, ausweis);
                Assert.That(Antwortvergleich.Unterschiede($"{ausweis.Name} {verborgen}", antwortV, antwortU, KeineNamen, KeineNamen), Is.Empty,
                    $"{ausweis.Name}: {verborgen} gegen {unbekannt} — {antwortV.Status} {antwortV.Inhalt}");
                Assert.That(antwortV.Status, Is.Not.EqualTo(200), $"{ausweis.Name} {verborgen}: die Aufgabe kommt nicht heraus");
                Assert.That(Markerscan.Funde(antwortV, [Marker.Text]), Is.Empty, $"{ausweis.Name} {verborgen}: zqx7personal in der Antwort");
            }
        }
    }

    [Test]
    public async Task B9_B10_B12_K1_K2_K4_Wenn_der_Kreis_sichtbar_ist_dann_liefern_beide_Direktwege_die_Aufgabe_und_fr_ohne_Recht_bekommt_dieselbe_404_wie_bei_einem_unbekannten_Kreis()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        // W11: ein Board mit dem Slug „num“, das jb nicht sieht, darf den globalen Kreis NUM nicht verbergen (global erkennt die Art, nie der Slug).
        var num = await welt.ReicheAsync("POST", "/api/boards", new { titel = "Num" });
        Assert.That(num.GetProperty("slug").GetString(), Is.EqualTo("num"), "Voraussetzung: das unsichtbare Board trägt den Slug num");

        foreach (var ausweis in Kreisprobe.JbAusweise(welt))
        {
            foreach (var adresse in new[] { "entwicklung/1", "entwicklung%231", "NUM/1" })
            {
                var antwort = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + adresse, ausweis);
                Assert.That(antwort.Status, Is.EqualTo(200), $"B9 {ausweis.Name} {adresse}: {antwort.Inhalt}");
            }
        }

        foreach (var adresse in new[] { "zqx7personal/2", "zqx7personal/3", "zqx7personal%232", "zqx7personal%233" })
        {
            var miAntwort = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + adresse, Kreisprobe.Mi(welt));
            Assert.That(miAntwort.Status, Is.EqualTo(200), $"B10 mi {adresse}: {miAntwort.Inhalt}");
            Assert.That(Kreisprobe.Anzeige(JsonDocument.Parse(miAntwort.Inhalt).RootElement), Is.EqualTo($"zqx7personal#{adresse[^1]}"), $"K1 mi {adresse}");
        }

        var fr = new Ausweis("fr mit Sitzung", welt.FrSitzung, null);
        foreach (var (verborgen, unbekannt) in Kernpaare)
        {
            var antwortV = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + verborgen, fr);
            var antwortU = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + unbekannt, fr);
            Assert.That(antwortV.Status, Is.EqualTo(404), $"B12 fr {verborgen}: kein 403");
            Assert.That(Antwortvergleich.Unterschiede($"fr {verborgen}", antwortV, antwortU, KeineNamen, KeineNamen), Is.Empty, $"B12 fr: {verborgen} gegen {unbekannt}");
        }
    }

    [Test]
    public async Task C8_Wenn_ae_einen_Schreibweg_mit_der_Rautenform_ruft_dann_antwortet_er_400_wie_fuer_einen_unbekannten_Kreis()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);

        foreach (var (methode, unterweg, koerper) in new[]
                 {
                     ("PATCH", "", """{"beschreibung":"x"}"""),
                     ("PUT", "/zustaendige/ae", null),
                     ("GET", "/kommentare", null)
                 })
        {
            var verborgen = await welt.SendeAsync(methode, $"{Weg}zqx7personal%232{unterweg}", koerper, welt.AeSitzung);
            var unbekannt = await welt.SendeAsync(methode, $"{Weg}gibt-es-nicht%232{unterweg}", koerper, welt.AeSitzung);
            Assert.That(verborgen.Status, Is.EqualTo(400), $"{methode} {unterweg}: nur die Guid, kein Treffer, der den Kreis bestätigt: {verborgen.Inhalt}");
            Assert.That(Antwortvergleich.Unterschiede($"{methode} {unterweg}", verborgen, unbekannt, KeineNamen, KeineNamen), Is.Empty, $"{methode} {unterweg}");
        }
    }

    [Test]
    public async Task D1_D3_D5_Wenn_sich_das_Recht_oder_der_Zustand_von_Personal_aendert_dann_folgen_beide_Direktwege_in_derselben_Sitzung_und_mit_demselben_Key()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        string[] wege = ["zqx7personal/2", "zqx7personal%232"];

        await AssertStatusAsync(welt, Kreisprobe.JbAusweise(welt), wege, 404, "jb ohne Recht");
        await welt.ReicheAsync("PUT", $"/api/boards/{Marker.Slug}/rechte/jb", new { stufe = "eingeladen" });
        await AssertStatusAsync(welt, Kreisprobe.JbAusweise(welt), wege, 200, "jb eingeladen auf Personal");
        await AssertStatusAsync(welt, [Kreisprobe.Mi(welt)], wege, 200, "mi sieht Personal");

        await welt.ReicheAsync("PUT", $"/api/boards/{Marker.Slug}/archivierung", null);
        await AssertStatusAsync(welt, Kreisprobe.JbAusweise(welt), wege, 404, "Personal archiviert: jb");
        await AssertStatusAsync(welt, [Kreisprobe.Mi(welt)], wege, 404, "Personal archiviert: mi, Administratorin");
        await AssertStatusAsync(welt, [Kreisprobe.Superadmin(welt)], wege, 200, "Personal archiviert: der Superadmin sieht jeden Kreis (D5)");

        await welt.ReicheAsync("DELETE", $"/api/boards/{Marker.Slug}/archivierung", null);
        await AssertStatusAsync(welt, [Kreisprobe.Mi(welt)], wege, 200, "zurückgeholt: mi");
        await welt.ReicheAsync("DELETE", $"/api/boards/{Marker.Slug}/rechte/jb", null);
        await AssertStatusAsync(welt, Kreisprobe.JbAusweise(welt), wege, 404, "Recht entzogen: jb, dieselbe Sitzung und derselbe Key");
        await AssertStatusAsync(welt, [Kreisprobe.Superadmin(welt)], wege, 200, "der Superadmin ohne Rechtezeile");
    }

    [Test]
    public async Task E3_Wenn_die_Beschreibung_der_beiden_Direktwege_gelesen_wird_dann_nennt_jede_die_Regel_fuer_die_Nummer_in_einem_Satz()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);

        foreach (var pfad in new[] { "/api/aufgaben/{kreis}/{nummer}", "/api/aufgaben/{guid}" })
        {
            var einzelheiten = await welt.LiesAsync($"/api/endpunkte?weg={Uri.EscapeDataString(pfad)}", null);
            Assert.That(einzelheiten.Status, Is.EqualTo(200), einzelheiten.Inhalt);
            var zusammenfassung = JsonDocument.Parse(einzelheiten.Inhalt).RootElement.GetProperty("operationen")[0].GetProperty("zusammenfassung").GetString()!;
            Assert.That(zusammenfassung, Does.Contain("nur für Leser, die das Board des Kreises sehen"), $"{pfad}: die Regel steht in der Beschreibung des Wegs");
            Assert.That(zusammenfassung, Does.Contain("Feld nummer"), $"{pfad}: der Satz nennt das Feld nummer");
        }
    }

    private static async Task AssertStatusAsync(Sichtbarkeitswelt welt, IReadOnlyList<Ausweis> ausweise, string[] wege, int status, string zustand)
    {
        foreach (var ausweis in ausweise)
        {
            foreach (var weg in wege)
            {
                var antwort = await Sichtbarkeitsprobe.RufeAsync(welt, Weg + weg, ausweis);
                Assert.That(antwort.Status, Is.EqualTo(status), $"{zustand} ({ausweis.Name}) {weg}: {antwort.Inhalt}");
            }
        }
    }
}

using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// B1468 (R00143, ADR-0097; Angriffsmatrix I0035 B2, D1–D8, F3): die Liste und der Direktweg in den zwei Welten des Sichtbarkeitstests. Markerscan über jede Antwort, Differenz mit und ohne
// „Personal“ außerhalb der festen Ausnahmen (Zeile 8: nur weiter) — auch mit Filtern, deren Wert nur auf dem unsichtbaren Board vorkommt. Die Wege selbst kommen aus GET /api/endpunkte
// und laufen im allgemeinen Sichtbarkeitstest mit; hier stehen die Fälle, die ein Filter oder ein Cursor erst aufmacht.
[TestFixture]
[Category("Akzeptanz")]
public class AufgabenlisteSichtbarkeitTests
{
    private const string Liste = "GET /api/aufgaben";
    private const string Direktweg = "GET /api/aufgaben/{kreis}/{nummer}";

    [Test]
    public async Task Wenn_die_Liste_mit_Filtern_gelesen_wird_deren_Wert_nur_auf_Personal_vorkommt_dann_gleicht_die_Antwort_der_Welt_ohne_Personal_und_enthaelt_keinen_Marker()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        var vergleich = new Weltenvergleich(mit, ohne);
        var befunde = new List<string>();

        foreach (var abfrage in new[]
        {
            "", "?limit=1", $"?board={Marker.Slug}", $"?board={Marker.Entwicklung}", $"?klasse={Marker.Klasse}", "?klasse=none", "?signal=any", "?zustaendige=mi",
            $"?label={Marker.Text}", $"?board={Marker.Entwicklung}&limit=1", "?limit=200", "?nach=MS4w", "?nach=MS45MjIzMzcyMDM2ODU0Nzc1ODA3"
        })
        {
            befunde.AddRange(await vergleich.VergleicheAsync(Liste, "/api/aufgaben" + abfrage));
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    [Test]
    public async Task Wenn_der_Direktweg_Kreis_und_Nummer_von_Entwicklung_nennt_dann_gleicht_die_Antwort_der_Welt_ohne_Personal()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);

        var befunde = await new Weltenvergleich(mit, ohne).VergleicheAsync(Direktweg, $"/api/aufgaben/{Marker.Entwicklung}/3");

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    // Positivkontrolle: das Paar misst etwas — der Superadmin sieht in der Welt mit Personal mehr als in der ohne.
    [Test]
    public async Task Wenn_der_Superadmin_beide_Welten_liest_dann_zeigt_nur_die_mit_Personal_den_Marker()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);

        var antwortMit = await mit.LiesAsync("/api/aufgaben", mit.Superadmin, null);
        var antwortOhne = await ohne.LiesAsync("/api/aufgaben", ohne.Superadmin, null);

        Assert.That(Markerscan.Funde(antwortMit, Marker.Suchwerte), Is.Not.Empty, "Positivkontrolle: der Scan ist nicht blind");
        Assert.That(Markerscan.Funde(antwortOhne, Marker.Suchwerte), Is.Empty);
    }
}

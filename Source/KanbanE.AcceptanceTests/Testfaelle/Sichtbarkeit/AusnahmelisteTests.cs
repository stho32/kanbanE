using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// I0090 F0103 (R00136, Angriffsmatrix I0090 F4, F13, F14, X12, X15, X16): die Messwerkzeuge des Sichtbarkeitstests werden selbst geprüft. Die Ausnahmen der festen Liste
// gelten nur an ihrem Weg und Feld, der Scan sieht auch Köpfe und Schreibweisen, und die Termin-Id weicht in der Welt mit „Personal“ wirklich ab.
[TestFixture]
[Category("Akzeptanz")]
public class AusnahmelisteTests
{
    private static readonly IReadOnlyDictionary<Guid, string> KeineNamen = new Dictionary<Guid, string>();

    private static Apiantwort Antwort(string inhalt, params string[] koepfe) => new(200, inhalt, [], koepfe, default);

    [Test]
    public void Wenn_die_Ausnahmeliste_gilt_dann_hat_sie_genau_sechs_Zeilen_je_mit_Weg_Feld_und_Grund()
    {
        Assert.That(Ausnahmeliste.Alle, Has.Count.EqualTo(6));
        Assert.That(Ausnahmeliste.Alle.Select(zeile => zeile.Nummer), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6 }));
        Assert.That(Ausnahmeliste.Alle.Where(zeile => zeile.Weg.Length == 0 || zeile.Feld.Length == 0 || zeile.Grund.Length == 0), Is.Empty);
    }

    [Test]
    public void Wenn_nur_die_Termin_Id_abweicht_dann_gilt_die_Ausnahme_aber_nicht_bei_Name_Datum_oder_Anzahl()
    {
        const string links = """{"termine":[{"id":7,"name":"Release","datum":"2026-12-15"}]}""";
        const string rechts = """{"termine":[{"id":9,"name":"Release","datum":"2026-12-15"}]}""";
        const string anderer = """{"termine":[{"id":9,"name":"Anders","datum":"2026-12-15"}]}""";
        const string mehr = """{"termine":[{"id":9,"name":"Release","datum":"2026-12-15"},{"id":10,"name":"x","datum":"2026-12-16"}]}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Termine, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 6: nur die Id");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Termine, Antwort(links), Antwort(anderer), KeineNamen, KeineNamen), Is.Not.Empty, "F13: der Name zählt");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Termine, Antwort(links), Antwort(mehr), KeineNamen, KeineNamen), Is.Not.Empty, "F13: die Anzahl zählt");
    }

    [Test]
    public void Wenn_eine_Id_an_einem_anderen_Weg_abweicht_dann_gilt_die_Ausnahme_der_Termin_Id_dort_nicht()
    {
        const string links = """{"id":7,"titel":"x"}""";
        const string rechts = """{"id":9,"titel":"x"}""";

        Assert.That(Antwortvergleich.Unterschiede("GET /api/boards/{slug}", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "X15: nicht jedes Feld id");
    }

    [Test]
    public void Wenn_nurHier_abweicht_dann_gilt_die_Ausnahme_nur_an_den_Loeschfolgen()
    {
        const string links = """{"gesamt":3,"nurHier":1}""";
        const string rechts = """{"gesamt":3,"nurHier":2}""";
        const string anderes = """{"gesamt":4,"nurHier":2}""";

        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Loeschfolgen, Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Empty, "Zeile 4");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Loeschfolgen, Antwort(links), Antwort(anderes), KeineNamen, KeineNamen), Is.Not.Empty, "F13: gesamt zählt");
        Assert.That(Antwortvergleich.Unterschiede("GET /api/boards/{slug}/info", Antwort(links), Antwort(rechts), KeineNamen, KeineNamen), Is.Not.Empty, "nurHier gilt nur dort");
    }

    [Test]
    public void Wenn_der_Marker_nur_in_einem_Kopf_in_anderer_Schreibweise_oder_kodiert_steht_dann_findet_der_Scan_ihn()
    {
        Assert.That(Markerscan.Funde(Antwort("{}", "X-Titel: zqx7personal"), Marker.Suchwerte), Is.Not.Empty, "X12: Kopf");
        Assert.That(Markerscan.Funde(Antwort("""{"t":"ZQX7Personal"}"""), Marker.Suchwerte), Is.Not.Empty, "Groß/Klein");
        Assert.That(Markerscan.Funde(Antwort("""{"t":"zqx7%70ersonal"}"""), Marker.Suchwerte), Is.Not.Empty, "URL-kodiert");
        Assert.That(Markerscan.Funde(Antwort("""{"datum":"2077-07-07"}"""), Marker.Suchwerte), Is.Not.Empty, "Sentinel der Zahlen und Daten");
        Assert.That(Markerscan.Funde(Antwort("""{"t":"Entwicklung"}""", "Content-Type: application/json"), Marker.Suchwerte), Is.Empty, "ohne Marker kein Fund");
    }

    [Test]
    public async Task Wenn_Personal_zuerst_ihren_Termin_anlegt_dann_weicht_nur_die_Termin_Id_von_Entwicklung_ab_und_alles_andere_ist_byte_gleich()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        var pfad = $"/api/boards/{Marker.Entwicklung}/termine";
        var alsJbMit = await mit.LiesAsync(pfad, mit.JbSitzung);
        var alsJbOhne = await ohne.LiesAsync(pfad, ohne.JbSitzung);

        Assert.That(alsJbMit.Inhalt, Is.Not.EqualTo(alsJbOhne.Inhalt), "F14: die Id des ersten Termins von „Entwicklung“ hat eine Lücke");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Termine, alsJbMit, alsJbOhne, KeineNamen, KeineNamen), Is.Empty, "alles außer der Id ist gleich");

        var folgen = $"/api/boards/{Marker.Entwicklung}/loeschfolgen";
        var folgenMit = await mit.LiesAsync(folgen, mit.AeSitzung);
        var folgenOhne = await ohne.LiesAsync(folgen, ohne.AeSitzung);
        Assert.That(folgenMit.Inhalt, Is.Not.EqualTo(folgenOhne.Inhalt), "Zeile 4: nurHier unterscheidet die Welten, die Ausnahme ist also gebraucht");
        Assert.That(Antwortvergleich.Unterschiede(Ausnahmeliste.Loeschfolgen, folgenMit, folgenOhne, KeineNamen, KeineNamen), Is.Empty);
    }
}

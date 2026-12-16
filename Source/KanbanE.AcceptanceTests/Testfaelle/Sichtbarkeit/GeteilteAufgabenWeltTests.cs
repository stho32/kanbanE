using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// B1638 (R00158, Angriffsmatrix I0260 Entscheidung 3, Zeile D7): die Welt mit geteilter und verschobener Aufgabe aus „Personal“. Die Positivkontrolle ist mi, die beide Boards sieht:
// ohne sie misst keiner der Tests von R00158 etwas.
[TestFixture]
[Category("Akzeptanz")]
public class GeteilteAufgabenWeltTests
{
    [Test]
    public async Task Wenn_die_Welt_mit_geteilten_Aufgaben_gebaut_ist_dann_liest_mi_die_Nummern_aus_Personal_und_dem_globalen_Kreis_und_die_Boards_der_Aufgaben()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);

        var urlaub = await Kreisprobe.LiesAufgabeAsync(welt, "zqx7personal#2", new Ausweis("mi", welt.Mi, null));
        var raum = await Kreisprobe.LiesAufgabeAsync(welt, "zqx7personal#3", new Ausweis("mi", welt.Mi, null));
        var ausgegliedert = await Kreisprobe.LiesAufgabeAsync(welt, "entwicklung#4", new Ausweis("mi", welt.Mi, null));
        var global = await Kreisprobe.LiesAufgabeAsync(welt, "NUM#1", new Ausweis("mi", welt.Mi, null));

        Assert.That(Kreisprobe.Anzeige(urlaub), Is.EqualTo("zqx7personal#2"));
        Assert.That(Kreisprobe.Anzeige(raum), Is.EqualTo("zqx7personal#3"));
        Assert.That(Kreisprobe.Anzeige(ausgegliedert), Is.EqualTo("entwicklung#4"), "die ausgegliederte Aufgabe trägt den Kreis ihres Anlageorts");
        Assert.That(Kreisprobe.Anzeige(ausgegliedert.GetProperty("ausgegliedertAus")), Is.EqualTo("zqx7personal#2"), "ihre Quelle ist zqx7personal#2");
        Assert.That(Kreisprobe.Anzeige(global), Is.EqualTo("NUM-1"), "der globale Kreis zeigt sich als NUM-1");
        Assert.That(Kreisprobe.Boards(urlaub), Is.EquivalentTo(new[] { "entwicklung", "zqx7personal" }), "zqx7personal#2 liegt auf beiden Boards");
        Assert.That(Kreisprobe.Boards(raum), Is.EqualTo(new[] { "entwicklung" }), "zqx7personal#3 liegt nur auf Entwicklung");
    }

    [Test]
    public async Task Wenn_das_Board_Personal_geloescht_ist_dann_wird_ein_neues_Board_mit_diesem_Slug_abgelehnt()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);

        var geloescht = await welt.SendeAsync("DELETE", $"/api/boards/{Marker.Slug}", null, welt.Mi);
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
        var neu = await welt.SendeAsync("POST", "/api/boards", Sichtbarkeitswelt.Koerper(new { titel = Marker.Slug }), welt.Mi);

        Assert.That(neu.Status, Is.EqualTo(409), "der Slug wird nie neu vergeben: sonst machte das neue Board die Nummern des alten Kreises „sichtbar“: " + neu.Inhalt);
    }
}

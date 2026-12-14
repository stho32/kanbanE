using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// I0090 F0104 (R00136, Angriffsmatrix I0090 Teil U): nichts von „Personal“ in der Oberfläche; Browser-Test gegen das echte Programm, Playwright headless.
[TestFixture]
[Category("Akzeptanz")]
public class OberflaecheOhnePersonalTests
{
    [Test]
    public async Task Wenn_jb_ohne_Recht_auf_Personal_jede_Sicht_laedt_dann_findet_der_Scan_nichts_von_Personal_und_die_Adressen_von_Personal_gleichen_denen_eines_Boards_das_es_nicht_gibt()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Oberflaechenprobe(welt).PruefeAlsJbAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_dieselben_Sichten_laedt_dann_findet_der_Scan_den_Marker_in_jeder_Sicht()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Oberflaechenprobe(welt).PruefePositivkontrolleAlsMiAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Probesicht_den_Marker_in_Attributen_und_Vorlagen_traegt_dann_findet_der_Scan_jeden_Ort_und_ohne_Marker_keinen()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Oberflaechenprobe(welt).PruefeAbtasterAnDerProbesichtAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_jb_Personal_bearbeitet_und_offen_hat_und_das_Recht_verliert_dann_zeigt_die_Sicht_ohne_Neuladen_Zugriff_verloren_und_nichts_von_Personal()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Oberflaechenprobe(welt).PruefeEntzugBeiOffenerSichtAsync(), Is.Empty);
    }
}

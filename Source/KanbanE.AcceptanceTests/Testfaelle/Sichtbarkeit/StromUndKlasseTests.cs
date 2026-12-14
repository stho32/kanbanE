using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// I0090 F0103 (R00136, Angriffsmatrix I0090 T1–T11, G1–G7): Ereignisstrom und geerbte Klasse ohne Recht auf „Personal“.
[TestFixture]
[Category("Akzeptanz")]
public class StromUndKlasseTests
{
    [Test]
    public async Task Wenn_jb_den_Strom_von_Personal_oeffnen_will_dann_bekommt_er_mit_Sitzung_und_Key_dieselbe_404_wie_fuer_ein_Board_das_es_nicht_gibt()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Stromprobe(welt).PruefeAbweisungAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_auf_Personal_arbeitet_dann_traegt_der_Strom_von_Entwicklung_fuer_jb_nur_die_Zeile_ihrer_Aufgabe_ohne_Titel()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Stromprobe(welt).PruefeStromVonEntwicklungAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_jb_das_Recht_auf_Entwicklung_entzogen_wird_dann_endet_sein_Strom_binnen_einer_Sekunde_und_das_Board_ist_fuer_ihn_nicht_vorhanden()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Stromprobe(welt).PruefeEntzugAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_auf_Entwicklung_und_Personal_liegt_und_nur_Personal_die_Klasse_fuehrt_dann_sieht_jb_nur_den_Schluessel_und_speichern_bleibt_moeglich()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        Assert.That(await new Klassenprobe(mit, ohne).PruefeAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_ae_die_Termin_Id_von_Personal_unter_dem_Slug_von_Entwicklung_aendert_oder_loescht_dann_bekommt_er_404_wie_fuer_eine_nicht_vergebene_Id_und_der_Termin_bleibt()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        Assert.That(await new Terminprobe(welt).PruefeAsync(), Is.Empty);
    }
}

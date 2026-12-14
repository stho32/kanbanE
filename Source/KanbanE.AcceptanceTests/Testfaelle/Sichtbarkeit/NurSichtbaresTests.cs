using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// I0090 F0103 (R00136, ADR-0089, Angriffsmatrix I0090): jb hat kein Recht auf „Personal“. Testebene API gegen das echte Programm; die Menge der Wege kommt aus
// GET /api/endpunkte, nie aus einer Liste im Test.
[TestFixture]
[Category("Akzeptanz")]
public class NurSichtbaresTests
{
    [Test]
    public async Task Wenn_jb_kein_Recht_auf_Personal_hat_dann_bekommt_er_auf_jedem_Board_und_Aufgabenweg_mit_Sitzung_und_Key_dieselbe_404_Antwort_wie_fuer_ein_Ziel_das_es_nicht_gibt_und_mi_bekommt_200()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await new Sichtbarkeitsprobe(welt, null).PruefeAdressenAsync();
    }

    [Test]
    public async Task Wenn_jb_irgendeinen_lesenden_Weg_der_Beschreibung_ruft_dann_steht_nichts_von_Personal_darin_und_die_Antwort_gleicht_der_Welt_ohne_Personal()
    {
        await using var mit = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using var ohne = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        await new Sichtbarkeitsprobe(mit, ohne).PruefeMarkerscanUndDifferenzAsync();
    }
}

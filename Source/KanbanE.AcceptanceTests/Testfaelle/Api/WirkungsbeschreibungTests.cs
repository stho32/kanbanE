using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// I0089 F0101 B1359 bis B1361 (R00133, ADR-0088) und I0090 F0103 B1368, B1369 (R00136, ADR-0089): jeder Weg nennt seine Wirkung, die Beschreibung zeigt sie in allen Formen.
[TestFixture]
[Category("Akzeptanz")]
public class WirkungsbeschreibungTests
{
    [Test]
    public async Task Wenn_ein_Agent_die_Wege_liest_dann_nennt_jeder_Weg_Wirkung_und_Stufe_in_Kurzform_Vollform_und_Einzelheiten_und_nur_Schreibwege_einen_Nachtrag()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeWirkungInAllenFormenAsync();
    }

    [Test]
    public async Task Wenn_die_Beschreibungsseite_gelesen_wird_dann_zeigt_sie_die_Spalte_Wirkung()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeWirkungsspalteDerSeiteAsync();
    }

    [Test]
    public async Task Wenn_die_Wege_ohne_Boardbezug_gezaehlt_werden_dann_sind_es_genau_die_siebenundzwanzig_der_festen_Liste_und_kein_Weg_mit_Boardadresse_traegt_eigen_offen_oder_anonym()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeFesteListeDerWegeOhneBoardbezugAsync();
    }
}

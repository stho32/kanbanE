using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00123 (I0077): die Klassen eines Boards über die API — Quelle wählen, Abweisungen, Weckruf. Die Wettläufe stehen in den Integrationstests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardklassenApiTests
{
    [Test]
    public async Task Wenn_Mi_die_Quelle_waehlt_dann_beginnt_eigene_als_Kopie_keine_bietet_nichts_an_und_vorgabe_gilt_sofort()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannFolgenDieDreiQuellenDemWechselAsync();
    }

    [Test]
    public async Task Wenn_Key_Fremde_oder_falsche_Angaben_die_Quelle_waehlen_wollen_dann_gilt_die_Reihenfolge_der_Abweisung_und_nichts_wird_geschrieben()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannWirdDerWegNachAusweisRechtUndFormAbgewiesenAsync();
    }

    [Test]
    public async Task Wenn_Mi_die_eigene_Liste_pflegt_dann_gilt_Anlegen_Aendern_Entfernen_und_die_Abweisungen_des_Zustands()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannPflegtDieEigeneListeAnlegenAendernUndEntfernenAsync();
    }

    [Test]
    public async Task Wenn_Key_Fremde_oder_falsche_Angaben_die_Klassen_pflegen_wollen_dann_gilt_je_Weg_dieselbe_Reihenfolge_und_nichts_wird_geschrieben()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannWerdenAlleDreiWegeNachAusweisPfadRechtUndFormAbgewiesenAsync();
    }
}

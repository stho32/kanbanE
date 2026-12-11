using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00117 (I0075): Spalten anlegen, umbenennen, ordnen und entfernen über die API — die vier Wege mit ihren Antworten, die Reihenfolge der Abweisung,
// Körpergrenze, Fremdtext und die Matrix des security-reviewer (Zeilen A, B, C, E). Die Wettläufe stehen in den Integrationstests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SpaltenEinrichtenApiTests
{
    [Test]
    public async Task Wenn_Mi_Spalten_umbenennt_anlegt_ordnet_und_entfernt_dann_antworten_die_Wege_und_das_Board_zeigt_den_Stand()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();

        await welt.DannGeltenDieVierHandlungenMitIhrenAntwortenAsync();
    }

    [Test]
    public async Task Wenn_ein_Name_ungueltig_oder_vergeben_ist_dann_gilt_die_Namensregel_und_nichts_wird_geschrieben()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();

        await welt.DannGeltenNamensregelnUndEindeutigkeitAsync();
    }

    [Test]
    public async Task Wenn_50_aktive_Spalten_da_sind_dann_ist_die_51_abgewiesen()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();

        await welt.DannGiltDieObergrenzeVon50AktivenSpaltenAsync();
    }

    [Test]
    public async Task Wenn_Fremde_Bearbeiter_ein_Key_oder_eine_fremde_Herkunft_einrichten_wollen_dann_gilt_an_allen_vier_Wegen_dieselbe_Abweisung()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();

        await welt.DannWerdenAlleVierWegeNachRechtUndAusweisAbgewiesenAsync();
        welt.DannFuehrtDieAbtastungDieVierWegeAlsNurSitzung();
    }

    [Test]
    public async Task Wenn_die_Spalte_zu_einem_anderen_Board_gehoert_unbekannt_oder_entfernt_ist_dann_antwortet_der_Weg_byte_gleich_404()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();

        await welt.DannSindFremdeUnbekannteUndEntfernteSpaltenGleichUndUngueltigeIdsAbgewiesenAsync();
    }

    [Test]
    public async Task Wenn_Koerper_Inhaltstyp_Form_oder_Stelle_nicht_passen_dann_gelten_die_Abweisungen_und_die_Grenzen()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();

        await welt.DannGeltenKoerpergrenzeInhaltstypFormUndIndexAsync();
    }

    [Test]
    public async Task Wenn_die_Spalte_Karten_hat_dann_nennt_nur_der_Administrator_die_Zahl()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();

        await welt.DannNenntDasEntfernenEinerSpalteMitKartenDieZahlNurDemAdministratorAsync();
    }

    [Test]
    public async Task Wenn_Spalten_eingerichtet_werden_dann_traegt_der_Weckruf_nur_die_Id_und_das_Protokoll_keinen_Namen()
    {
        await using var welt = await Spalteneinrichten.GegebenEntwicklungAsync();

        await welt.DannTraegtDerWeckrufNurDieIdUndDasProtokollKeinenNamenAsync();
    }
}

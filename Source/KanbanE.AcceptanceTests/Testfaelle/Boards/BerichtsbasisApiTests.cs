using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00130 (I0080): „Rechnen ab“ und „Erledigt heißt“ über die API setzen und zurücklesen, die Abweisungen, das Festhalten der Spalte, der Weckruf. Die Wettläufe stehen in den Integrationstests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class BerichtsbasisApiTests
{
    [Test]
    public async Task Wenn_ein_Administrator_Rechnen_ab_und_Erledigt_heisst_Pruefung_setzt_dann_liest_die_API_beide_Werte_am_Lese_Weg_zurueck()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();

        await welt.DannSetztUndLiestDieApiBeideWerteAsync();
    }

    [Test]
    public async Task Wenn_Key_Fremde_oder_falsche_Angaben_setzen_wollen_dann_gilt_je_Weg_die_Reihenfolge_der_Abweisung_und_nichts_wird_geschrieben()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();

        await welt.DannWerdenBeideSchreibwegeNachAusweisRechtUndFormAbgewiesenAsync();
    }

    [Test]
    public async Task Wenn_Form_Typ_oder_Wert_nicht_stimmen_dann_ist_es_je_Fall_anfrage_ungueltig_oder_der_Wertfehler_und_nichts_wird_geschrieben()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();

        await welt.DannWeistDieFormUndDerWertAbUndSchreibtNichtsAsync();
    }

    [Test]
    public async Task Wenn_Erledigt_heisst_auf_eine_Spalte_zeigt_dann_haelt_sie_fest_und_fremde_entfernte_erfundene_Spalten_sind_byte_gleich_404()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();

        await welt.DannHaeltDieEinstellungDieSpalteFestUndNurEigeneSpaltenGeltenAsync();
    }

    [Test]
    public async Task Wenn_gelesen_und_gesetzt_wird_dann_liest_jeder_Sichtberechtigte_und_der_Weckruf_traegt_keinen_Inhalt()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();

        await welt.DannLiestDerLeseWegNurFuerSichtberechtigteUndWecktOhneInhaltAsync();
    }

    [Test]
    public async Task Wenn_das_Board_dupliziert_wird_dann_zeigt_die_Kopie_auf_ihre_eigene_Spalte()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();

        await welt.DannTraegtDieKopieDieEinstellungAufIhreEigeneSpalteAsync();
    }

    [Test]
    public async Task Wenn_falsche_Methoden_gesendet_werden_oder_das_Board_archiviert_ist_dann_setzt_nichts_zurueck_und_die_Wege_weisen_ab_wie_bei_einem_unbekannten_Board()
    {
        await using var welt = await Berichtsbasis.GegebenEntwicklungMitPruefungAsync();

        await welt.DannSetztNurPutUndDasArchivierteBoardWeistAlleDreiWegeAbAsync();
    }
}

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
    public async Task Wenn_das_Board_archiviert_ist_dann_weisen_alle_vier_Schreibwege_der_Klassen_ab_wie_bei_einem_unbekannten_Board_und_nichts_aendert_sich()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannWeistEinArchiviertesBoardAlleVierSchreibwegeAbAsync();
    }

    [Test]
    public async Task Wenn_Key_Fremde_oder_falsche_Angaben_die_Klassen_pflegen_wollen_dann_gilt_je_Weg_dieselbe_Reihenfolge_und_nichts_wird_geschrieben()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannWerdenAlleDreiWegeNachAusweisPfadRechtUndFormAbgewiesenAsync();
    }

    [Test]
    public async Task Wenn_eine_andere_Sitzung_Klassen_anlegt_dann_loescht_der_Wechsel_nur_die_gesehenen_und_sonst_nichts()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannLoeschtDerWechselNurDieGesehenenKlassenAsync();
    }

    [Test]
    public async Task Wenn_eine_andere_Sitzung_die_Klasse_aendert_dann_entfernt_Entfernen_nur_die_Klasse_wie_gesehen()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannEntferntDasEntfernenNurDieKlasseWieGesehenAsync();
    }

    [Test]
    public async Task Wenn_Mi_nur_ein_Feld_aendert_dann_bleibt_das_andere_wie_eine_andere_Sitzung_es_gespeichert_hat_und_dasselbe_Feld_zweimal_ist_ein_Konflikt()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannSchreibtDasAendernNurWasDerMenschGeaendertHatAsync();
    }

    [Test]
    public async Task Wenn_die_Instanz_1000_Schluessel_fuehrt_dann_antwortet_die_Pflege_der_Vorgabe_mit_409_statt_500()
    {
        await using var welt = await Boardklassen.GegebenEntwicklungMitVorgabeAsync();

        await welt.DannMeldetDieVorgabeBei1000SchluesselnErschoepftAlsKonfliktAsync();
    }
}

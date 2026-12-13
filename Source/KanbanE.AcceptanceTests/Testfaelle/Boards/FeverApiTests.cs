using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00131 (I0081): die Fever-Einstellungen über die API setzen und zurücklesen, die Abweisungen, die Zonen am gemischten Stand. Die Wettläufe stehen in den Integrationstests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class FeverApiTests
{
    [Test]
    public async Task Wenn_ein_Administrator_Fever_Werte_setzt_dann_liest_die_API_den_ganzen_Stand_zurueck_und_ein_Feld_nach_dem_anderen_setzt_sich_zurueck()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();

        await welt.DannGeltenDieVorgabenSetztUndLiestDieApiUndSetztJeFeldZurueckAsync();
    }

    [Test]
    public async Task Wenn_Key_Fremde_oder_Unberechtigte_setzen_wollen_dann_gilt_die_Reihenfolge_der_Abweisung_und_nichts_wird_geschrieben()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();

        await welt.DannWerdenFremdeKeysUndOhneRechtNachAusweisBoardUndRechtAbgewiesenAsync();
    }

    [Test]
    public async Task Wenn_Form_Typ_oder_Wert_nicht_stimmen_dann_ist_es_je_Fall_anfrage_ungueltig_oder_der_Wertfehler_und_nichts_wird_geschrieben()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();

        await welt.DannWeistDieFormUndDerWertAbUndSchreibtNichtsAsync();
    }

    [Test]
    public async Task Wenn_eine_Zone_allein_gesetzt_wird_dann_gilt_die_Regel_Gelb_nicht_ueber_Rot_am_gemischten_Stand_an_beiden_Enden()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();

        await welt.DannPruefenDieZonenAmGemischtenStandAsync();
    }

    [Test]
    public async Task Wenn_eine_andere_Methode_gesendet_wird_dann_hat_sie_keine_Wirkung_und_DELETE_setzt_nicht_zurueck()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();

        await welt.DannHatNurPatchWirkungUndAndereMethodenSetzenNichtsAsync();
    }

    [Test]
    public async Task Wenn_jemand_liest_dann_sieht_nur_wer_das_Board_sieht_den_Stand_und_ein_Key_liest_mit()
    {
        await using var welt = await Fever.GegebenEntwicklungAsync();

        await welt.DannLiestNurWerDasBoardSiehtAsync();
    }
}

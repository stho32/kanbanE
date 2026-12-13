using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00129 (I0079): die Termine eines Boards über die API — setzen, lesen, ändern, entfernen und die Abweisungen der Angriffsmatrix. Die Wettläufe stehen in den Integrationstests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardterminApiTests
{
    [Test]
    public async Task Wenn_Mi_den_Termin_Release_mit_Datum_Farbe_Linie_und_Staerke_setzt_dann_liest_die_API_ihn_zurueck_und_aendern_und_entfernen_gelten()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();

        await welt.DannLiestDieApiDenGesetztenTerminZurueckAsync();
    }

    [Test]
    public async Task Wenn_das_Entfernen_einen_veralteten_Stand_traegt_dann_ist_es_409_und_der_geaenderte_Termin_bleibt_und_erst_der_aktuelle_Stand_entfernt()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();

        await welt.DannEntferntDasEntfernenNurDenGesehenenStandAsync();
    }

    [Test]
    public async Task Wenn_Key_Fremde_oder_falsche_Angaben_die_Termine_pflegen_wollen_dann_gilt_je_Weg_dieselbe_Reihenfolge_und_nichts_wird_geschrieben()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();

        await welt.DannWerdenAlleDreiWegeNachAusweisPfadRechtUndFormAbgewiesenAsync();
    }

    [Test]
    public async Task Wenn_Koerper_Typen_oder_Werte_falsch_sind_dann_gilt_die_feste_Folge_der_400_und_Fremdtext_bleibt_Name()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();

        await welt.DannWerdenKoerperFormUndWerteInDerFestenFolgeAbgewiesenAsync();
    }

    [Test]
    public async Task Wenn_Unberechtigte_lesen_oder_falsche_Methoden_kommen_dann_antwortet_die_API_wie_bei_einem_unbekannten_Board_und_nichts_aendert_sich()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();

        await welt.DannSehenNurBerechtigteDieTermineUndFalscheWegeWirkenNichtAsync();
    }

    [Test]
    public async Task Wenn_ein_Punktsegment_im_Pfad_steht_dann_wirkt_kein_anderer_Weg()
    {
        await using var welt = await Boardtermine.GegebenEntwicklungAsync();

        await welt.DannWirktKeinPunktsegmentAufEinenAnderenWegAsync();
    }
}

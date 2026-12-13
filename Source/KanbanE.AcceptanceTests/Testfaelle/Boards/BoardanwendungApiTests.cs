using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00132 (I0078): die Anwendungen eines Boards über die API — binden, lösen, lesen und die Abweisungen der Angriffsmatrix. Die Wettläufe stehen in den Integrationstests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardanwendungApiTests
{
    [Test]
    public async Task Wenn_Mi_kanbanD_bindet_dann_nennt_das_Board_sie_nach_Kuerzel_fuer_jeden_der_es_sieht_und_ein_zweites_Binden_aendert_nichts()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();

        await welt.DannBindetUndLoestDieAdministratorinUndDasBoardNenntDieAnwendungenAsync();
    }

    [Test]
    public async Task Wenn_Key_Fremde_oder_falsche_Angaben_die_Anwendungen_pflegen_wollen_dann_gilt_je_Weg_dieselbe_Reihenfolge_und_nichts_wird_geschrieben()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();

        await welt.DannWerdenBeideWegeNachAusweisKuerzelBoardRechtUndKoerperAbgewiesenAsync();
    }

    [Test]
    public async Task Wenn_ein_aktives_oder_archiviertes_Board_gebunden_ist_dann_bleibt_die_Anwendung_mit_Zahlen_und_das_Zurueckholen_bringt_die_Bindung_wieder()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();

        await welt.DannHaeltDieBindungAktiverUndArchivierterBoardsDieAnwendungFestAsync();
    }

    [Test]
    public async Task Wenn_das_Binden_nur_getroepfelt_ankommt_dann_antworten_Titel_und_Register_ohne_zu_warten_und_das_Binden_endet_ohne_Bindung()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();

        await welt.DannHaeltEinGetroepfeltesBindenKeineSperreUndEndetOhneBindungAsync();
    }

    [Test]
    public async Task Wenn_das_Kuerzel_der_Anwendung_wechselt_dann_bleibt_die_Bindung_an_der_Anwendung_und_das_alte_Kuerzel_ist_unbekannt()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();

        await welt.DannFolgtDieBindungDemWechselDesKuerzelsAsync();
    }

    [Test]
    public async Task Wenn_gebunden_und_geloest_wird_dann_nennen_Ereignis_und_Verlauf_nur_die_Id_der_Anwendung()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();

        await welt.DannNenntDasEreignisNurDieIdUndKeinKuerzelAsync();
    }

    [Test]
    public async Task Wenn_unter_dem_Kuerzel_der_gesehenen_Anwendung_inzwischen_eine_andere_steht_dann_bindet_und_loest_der_Weg_nichts_und_nennt_anwendung_ausgetauscht()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();

        await welt.DannBindetUndLoestNurDieAngezeigteAnwendungAsync();
    }

    [Test]
    public async Task Wenn_das_Register_gelesen_wird_dann_haelt_der_Stand_die_Anwendung_ueber_den_Wechsel_des_Kuerzels_und_geht_nur_an_die_Sitzung()
    {
        await using var welt = await Boardanwendungen.GegebenEntwicklungAsync();

        await welt.DannHaeltDerStandDieAnwendungUndGehtNurAnDieSitzungAsync();
    }
}

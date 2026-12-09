using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardArchivierungApiTests
{
    [Test]
    public async Task Wenn_Mira_Altsystem_archiviert_und_zurueckholt_dann_ist_es_wieder_mit_allen_drei_Karten_da()
    {
        await using var altsystem = await Boardarchiv.GegebenAltsystemMitDreiKartenAsync();
        await altsystem.DannIstAltsystemAktivAsync();

        await altsystem.WennMiraArchiviertAsync();

        await altsystem.DannFehltAltsystemInDerBoardauswahlAsync();
        await altsystem.DannIstNurDieGemeinsameAufgabeSichtbarAsync();
        await altsystem.DannStehtAltsystemMitDreiKartenImArchivAsync();
        await altsystem.DannIstDieWiederholungUnveraendertAsync();
        await altsystem.WennMiraZurueckholtAsync();
        await altsystem.DannIstAltsystemAktivAsync();
        await altsystem.DannFolgtDieVierteAufgabennummerAsync();
    }

    [Test]
    public async Task Wenn_Mira_Altsystem_archiviert_dann_sehen_Rollen_Archiv_und_Karten_wie_beschrieben_und_alles_kommt_unveraendert_zurueck()
    {
        await Boardarchiv.PruefeSichtenDerRollenUndRueckholungAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_die_Sitzung_oder_das_Recht_fehlt_dann_bleibt_das_Archiv_unveraendert(bool gestueckelt)
    {
        await Boardarchiv.PruefeZugangsgrenzeAsync(gestueckelt);
    }

    [Test]
    public async Task Wenn_Mira_archiviert_dann_endet_der_offene_Strom_vor_dem_Herzschlag()
    {
        await Boardarchiv.PruefeArchivierungBeendetStromAsync();
    }

    [Test]
    public async Task Wenn_Archivieren_gelingt_oder_abgewiesen_wird_dann_steht_die_Kennung_und_nicht_der_Titel_im_Protokoll()
    {
        await Boardarchiv.PruefeArchivierungImProtokollAsync();
    }
}

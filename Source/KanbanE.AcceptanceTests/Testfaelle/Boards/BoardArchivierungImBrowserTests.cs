using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class BoardArchivierungImBrowserTests
{
    [TestCase(1120)]
    [TestCase(360)]
    public async Task Wenn_Mira_Altsystem_ueber_die_Oberflaeche_archiviert_und_zurueckholt_dann_sieht_sie_die_drei_Karten_wieder(int breite)
    {
        await using var altsystem = await Boardarchiv.GegebenAltsystemMitDreiKartenAsync();
        await using var mira = await altsystem.GegebenMiraImBrowserAufAltsystemAsync();
        await mira.StelleArchivansichtEinAsync(breite);
        await mira.OeffneAllgemeinMitTastaturAsync();

        await mira.ArchiviereDasBoardAsync("Altsystem");

        await mira.OeffneArchivUeberDenBoardumschalterAsync("Altsystem", 1);
        await mira.HoleDasBoardAusDemArchivAsync("Altsystem", 3);
        await mira.Boardsicht.ZeigtKartenAsync(0, "Karte 3", "Karte 2", "Karte 1");
    }

    [Test]
    public async Task Wenn_Tom_oder_Jonas_die_Seite_Allgemein_oeffnen_dann_fehlt_Board_archivieren()
    {
        await Boardarchiv.PruefeArchivierenNurFuerAdministratorenAsync();
    }

    [Test]
    public async Task Wenn_Mira_die_Archivierung_rueckgaengig_macht_dann_steht_Altsystem_wieder_im_Umschalter()
    {
        await using var altsystem = await Boardarchiv.GegebenAltsystemMitDreiKartenAsync();
        await using var mira = await altsystem.GegebenMiraImBrowserAufAltsystemAsync();
        await mira.OeffneAllgemeinUeberEinrichtenAsync();
        await mira.ArchiviereDasBoardAsync("Altsystem");

        await mira.MacheArchivierungRueckgaengigAsync("Altsystem");

        await altsystem.DannIstAltsystemAktivAsync();
    }

    [Test]
    public async Task Wenn_Mira_die_Rueckfrage_abbricht_dann_bleibt_Altsystem_aktiv_und_der_Fokus_kehrt_zurueck()
    {
        await using var altsystem = await Boardarchiv.GegebenAltsystemMitDreiKartenAsync();
        await using var mira = await altsystem.GegebenMiraImBrowserAufAltsystemAsync();
        await mira.OeffneAllgemeinUeberEinrichtenAsync();

        await mira.BrichDieRueckfrageZumArchivierenAbAsync("Altsystem");

        await altsystem.DannIstAltsystemAktivAsync();
    }

    [Test]
    public async Task Wenn_Mira_ein_offenes_Board_archiviert_dann_sieht_Tom_die_normale_NichtGefundenSeite()
    {
        await Boardarchiv.PruefeOffenenBoardtabAsync();
    }

    [TestCase(401)]
    [TestCase(403)]
    [TestCase(404)]
    [TestCase(500)]
    [TestCase(0)]
    public async Task Wenn_das_Zurueckholen_nicht_bestaetigt_wird_dann_zeigt_das_Archiv_den_passenden_Rueckweg(int antwortstatus)
    {
        await using var altsystem = await Boardarchiv.GegebenAltsystemMitDreiKartenAsync();
        await using var mira = await altsystem.GegebenMiraImBrowserAufAltsystemAsync();
        await mira.OeffneAllgemeinUeberEinrichtenAsync();
        await mira.ArchiviereDasBoardAsync("Altsystem");
        await mira.OeffneArchivUeberDenBoardumschalterAsync("Altsystem", 1);

        await mira.PruefeFehlerBeimZurueckholenAsync("Altsystem", antwortstatus);
    }

    [Test]
    public async Task Wenn_die_Archivliste_erst_nicht_laedet_dann_kann_Mira_wiederholen_und_ihre_Seiten_neu_laden()
    {
        await using var altsystem = await Boardarchiv.GegebenAltsystemMitDreiKartenAsync();
        await using var mira = await altsystem.GegebenMiraImBrowserAufAltsystemAsync();
        await mira.OeffneAllgemeinUeberEinrichtenAsync();
        await mira.ArchiviereDasBoardAsync("Altsystem");

        await mira.PruefeLadenWiederholenUndBlaetternImArchivAsync("Altsystem");
    }

    [Test]
    public async Task Wenn_der_Titel_Markup_enthaelt_dann_zeigen_Rueckfrage_Hinweis_und_Archiv_nur_Text()
    {
        await Boardarchiv.PruefeTitelBleibtTextAsync();
    }

    [Test]
    public async Task Wenn_Mira_den_Dialog_beim_Senden_schliesst_dann_wird_genau_eine_Archivierung_fertig()
    {
        await using var altsystem = await Boardarchiv.GegebenAltsystemMitDreiKartenAsync();
        await using var mira = await altsystem.GegebenMiraImBrowserAufAltsystemAsync();
        await mira.OeffneAllgemeinUeberEinrichtenAsync();

        await mira.PruefeDialogKannWaehrendDesArchivierensSchliessenAsync("Altsystem");

        await altsystem.DannFehltAltsystemInDerBoardauswahlAsync();
    }
}

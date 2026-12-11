using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardLoeschenApiTests
{
    [Test]
    public async Task Wenn_Mira_Altsystem_loescht_dann_ist_das_Board_weg_und_die_drei_Aufgaben_bleiben()
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.DannIstDasBoardNochDaAsync();

        await altsystem.WennMiraDieLoeschfolgenLiestUndLoeschtAsync();

        await altsystem.DannIstDasBoardWegAsync();
        await altsystem.DannBestehenAlleAufgabenWeiterAsync();
        await altsystem.DannBleibenDieEreignisseNachvollziehbarAsync();
        await altsystem.DannHiesseDieNaechsteAufgabeImKreisAltsystemNummerVierAsync();
    }

    [Test]
    public async Task Wenn_Altsystem_geloescht_ist_und_Mira_geloescht_wird_dann_nennt_keine_Verwaltungsliste_Altsystem()
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.WennMiraDieLoeschfolgenLiestUndLoeschtAsync();

        await altsystem.DannNenntKeineVerwaltungslisteNachLoeschenDerAdministratorinDasGeloeschteBoardAsync();
    }

    [Test]
    public async Task Wenn_Mira_loescht_dann_endet_nur_der_Strom_des_geloeschten_Boards_und_Bau_wird_einmal_geweckt()
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();

        await altsystem.DannEndenDieOffenenStroemeUndBauWirdGewecktAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_die_Verwaltungsberechtigung_fehlt_dann_bleibt_das_Board_unveraendert(bool archiviert)
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        if (archiviert)
        {
            await altsystem.GegebenMiraHatAltsystemArchiviertAsync();
        }

        await altsystem.DannWerdenNurSitzungenMitVerwaltungsrechtZugelassenAsync(archiviert);
    }

    [TestCase("text/plain", false)]
    [TestCase("text/plain", true)]
    [TestCase("application/json", false)]
    [TestCase("application/json", true)]
    public async Task Wenn_Loeschen_einen_Rumpf_mitschickt_dann_zaehlen_nur_Adresse_und_Recht(string typ, bool gestueckelt)
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeLoeschenMitRumpfAsync(typ, gestueckelt);
    }

    [Test]
    public async Task Wenn_eine_vergebene_Boardadresse_geloescht_wurde_dann_bleibt_die_Abweisung_gleich()
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeAdresseBleibtBelegtAsync();
    }

    [Test]
    public async Task Wenn_Loeschen_gelingt_oder_abgewiesen_wird_dann_steht_der_Titel_in_keinem_Protokoll()
    {
        await Boardloeschung.PruefeProtokollAsync();
    }

    [Test]
    public async Task Wenn_die_Herkunft_nicht_zur_Instanz_gehoert_dann_bleibt_das_Board_trotz_Sitzung_erhalten()
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeHerkunftsgrenzeAsync();
    }

    [Test]
    public async Task Wenn_nur_der_verborgene_Platz_bleibt_dann_sind_Schreiben_und_Verschieben_nicht_moeglich()
    {
        await using var altsystem = await Boardloeschung.GegebenAltsystemMitDreiAufgabenAsync();
        await altsystem.PruefeSchreibwegeNachLoeschungAsync();
    }
}

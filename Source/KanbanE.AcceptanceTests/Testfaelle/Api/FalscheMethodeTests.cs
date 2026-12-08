using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

[TestFixture]
[Category("Akzeptanz")]
[Category("I0213")]
public class FalscheMethodeTests
{
    [Test]
    public async Task Wenn_ein_echter_weg_gerufen_wird_dann_antwortet_er_wie_bisher()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannAntwortenDieEchtenWegeWieBisherAsync();
    }

    [Test]
    public async Task Wenn_mi_delete_benutzer_suche_und_put_boards_ruft_dann_antwortet_405_mit_allow_und_kein_board_entsteht()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannIstFalscheMethodeAnBekanntemWegEin405MitAllowAsync();
    }

    [Test]
    public async Task Wenn_ein_agent_mit_key_die_falsche_methode_ruft_dann_antwortet_405_statt_403()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannIstFalscheMethodeMitKeyEin405StattDes403Async();
    }

    [Test]
    public async Task Wenn_kein_weg_den_pfad_kennt_dann_bleibt_es_404_mit_weg_unbekannt()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannBleibtEinUnbekannterWegEin404MitKoerperAsync();
    }

    [Test]
    public async Task Wenn_jedes_pfadmuster_der_routentabelle_mit_jeder_methode_gerufen_wird_dann_antwortet_jede_methode_ohne_weg_mit_405_und_allow()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        lauf.DannKenntDieAbtastungDieBekanntenMusterUndTrenntSieVonDerFangregel();
        await lauf.DannAntwortetJedesPfadmusterJederMethodeOhneWegMit405Async();
    }

    [Test]
    public async Task Wenn_pfadvarianten_gerufen_werden_dann_sagt_allow_nur_was_das_routing_erreicht()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannSagtAllowAnJederPfadvarianteDieWahrheitAsync();
        await lauf.DannFolgenDieEinschraenkungenDerRoutentabelleAsync();
        await lauf.DannNenntAllowDieVereinigungAllerTreffendenMusterAsync();
        await lauf.DannBleibtDerElementwegMitRohpfadEineBenannteAusnahmeAsync();
        await lauf.DannHatJederPfadEntwederEineAuskunftOderNurDenFangwegAsync();
    }

    [Test]
    public async Task Wenn_ohne_ausweis_gerufen_wird_dann_erfaehrt_niemand_etwas_ueber_wege_und_methoden()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannErfaehrtOhneAusweisNiemandEtwasUeberWegeUndMethodenAsync();
        await lauf.DannSiehtEineSitzungDieMethodenAuchAnAnonymenWegenAsync();
        await lauf.DannGewinntEinKaputterAusweisUeberDasCookieAsync();
    }

    [Test]
    public async Task Wenn_die_herkunft_fremd_ist_dann_kommt_403_vor_der_methode_und_lesende_methoden_schreiben_nichts()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannKommtDieFremdeHerkunftVorDerMethodeAsync();
        await lauf.DannBleibtEinLesendesMethodenMissverstaendnisVonFremderHerkunftOhneSchreibenAsync();
    }

    [Test]
    public async Task Wenn_das_passwort_zu_wechseln_ist_dann_kommt_403_vor_der_methode_auch_fuer_den_key()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannKommtDiePasswortpflichtVorDerMethodeAuchFuerEinenKeyAsync();
    }

    [Test]
    public async Task Wenn_die_einrichtung_offen_ist_dann_kommt_409_vor_404_und_405()
    {
        await using var lauf = await FalscheMethodeInDerEinrichtung.GegebenEineInstanzOhneEinrichtungAsync();

        await lauf.DannAntwortenDieMethodenwegeWaehrendDerEinrichtungMit409Async();
    }

    [Test]
    public async Task Wenn_ein_key_den_fangweg_ruft_dann_bleiben_alle_sitzungswege_zu()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        lauf.DannSindGenauDieFestenWegeUndDerFangwegFuerKeysGeoeffnet();
        await lauf.DannBleibtJederSitzungswegFuerKeysMitSeinerEigenenMethodeZuAsync();
        await lauf.DannNimmtJederKeyWegDenKeyAnAsync();
        await lauf.DannBleibenSitzungswegeInPfadvariantenFuerKeysZuAsync();
    }

    [Test]
    public async Task Wenn_head_options_ueberschreibkoepfe_und_fremde_methoden_gesendet_werden_dann_zaehlt_nur_die_methode_der_anfrage()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannHatHeadKeinenKoerperUndOptionsKeinenSonderwegAsync();
        await lauf.DannAendertKeinKopfUndKeineAbfrageDieMethodeAsync();
        await lauf.DannSindEigeneUndSelteneMethodenEin405OhneEchoAsync();
    }

    [Test]
    public async Task Wenn_ein_grosser_oder_offener_koerper_an_der_falschen_methode_kommt_dann_wird_er_nie_gelesen_und_nichts_geschrieben()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannLiestDerFangwegWederKoerperNochSchreibtErAsync();
    }

    [Test]
    public async Task Wenn_board_benutzer_und_aufgabe_sichtbar_fremd_oder_unbekannt_sind_dann_sind_die_antworten_gleich()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannHaengtDieAntwortNurAmPfadmusterAsync();
    }

    [Test]
    public async Task Wenn_405_und_404_gesendet_werden_dann_steht_je_genau_eine_abweisungszeile_ohne_inhalt_im_protokoll()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannSchreibtJedeAbweisungGenauEineZeileOhneInhaltAsync();
    }

    [Test]
    public async Task Wenn_die_beschreibung_gelesen_wird_dann_nennt_sie_den_fangweg_nicht()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannNenntDieBeschreibungDenFangwegNichtAsync();
    }
}

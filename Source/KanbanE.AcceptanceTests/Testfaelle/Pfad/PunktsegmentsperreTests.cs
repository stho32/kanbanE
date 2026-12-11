using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Pfadproben;

// R00118 / I0244: Punktsegmente im Pfad (ADR-0079, Angriffsmatrix-I0244). Rohanfragen auf dem Socket gegen das echte Programm.
[TestFixture]
[Category("Akzeptanz")]
[Category("I0244")]
public class PunktsegmentsperreTests
{
    [Test]
    public async Task Wenn_eine_spalte_mit_punktform_geloescht_wird_dann_400_pfad_ungueltig_und_das_board_besteht_weiter()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannWeistJedePunktformAnDerSpalteMit400AbOhneDenZustandZuAendernAsync();
    }

    [Test]
    public async Task Wenn_jede_methode_und_jede_zusatzform_ein_punktziel_trifft_dann_400_pfad_ungueltig()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannWeistJedeMethodeEinPunktzielAbAsync();
    }

    [Test]
    public async Task Wenn_das_punktsegment_vor_im_oder_hinter_dem_weg_steht_dann_400_pfad_ungueltig()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannWeistJedeStelleImZielEinPunktsegmentAbAsync();
    }

    [Test]
    public async Task Wenn_eine_abfrage_dazukommt_dann_zaehlt_nur_der_pfad_davor()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannHatDerPfadVorDerAbfrageDasLetzteWortAsync();
    }

    [Test]
    public async Task Wenn_jeder_weg_an_jeder_stelle_mit_jeder_form_und_methode_gerufen_wird_dann_antwortet_jeder_aufruf_400_pfad_ungueltig()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannWeistJederWegAnJederStelleMitJederFormUndMethodeEinPunktsegmentAbAsync();
    }

    [Test]
    public async Task Wenn_verschiedene_aufrufer_dasselbe_punktziel_senden_dann_antworten_alle_byte_gleich()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannAntwortetEinPunktzielJedemAufruferByteGleichAsync();
    }

    [Test]
    public async Task Wenn_ein_grosser_koerper_an_einem_punktziel_haengt_dann_400_pfad_ungueltig()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannAntwortetEinPunktzielAuchAufEinenGrossenKoerperMit400Async();
    }

    [Test]
    public async Task Wenn_ein_ziel_kein_punktsegment_enthaelt_dann_antwortet_es_wie_vor_der_sperre()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannBehaeltJedesZielOhnePunktsegmentSeineAntwortVorDerSperreAsync();
    }

    [Test]
    public async Task Wenn_dieselben_formen_ueber_h2_kommen_dann_antwortet_h2_wie_http1()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannWeistH2DieselbenFormenAbWieHttp1Async();
    }

    [Test]
    public async Task Wenn_ein_punktziel_abgewiesen_wird_dann_steht_genau_eine_zeile_nur_mit_der_laenge_im_protokoll()
    {
        await using var lauf = await FalscheMethode.GegebenDieEingerichteteInstanzAsync("Debug");

        await lauf.DannSchreibtJedesPunktzielGenauEineZeileNurMitDerLaengeAsync();
    }

    [Test]
    public async Task Wenn_die_instanz_noch_nicht_eingerichtet_ist_dann_antwortet_ein_punktziel_400_statt_409()
    {
        await using var lauf = await FalscheMethodeInDerEinrichtung.GegebenEineInstanzOhneEinrichtungAsync();

        await FalscheMethode.DannAntwortetDieNichtEingerichteteInstanzMit400StattMit409Async(lauf.Instanz);
    }
}

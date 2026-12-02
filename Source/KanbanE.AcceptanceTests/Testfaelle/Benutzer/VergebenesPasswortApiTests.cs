using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

// R00039 über die REST-API: Sperre, Keys, Wechsel, Strom (Angriffsmatrix I0017).
[TestFixture]
[Category("Akzeptanz")]
public sealed class VergebenesPasswortApiTests
{
    [Test]
    public async Task Wenn_jb_unter_der_Pflicht_alle_registrierten_Wege_ruft_dann_sind_nur_Wer_und_der_Wechsel_frei()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();

        await welt.DannSindMitSitzungGenauWerUndWechselFreiAsync(w1);
        await welt.DannIstDerUnbekannteWegGesperrtStattUnbekanntAsync(w1);
        await welt.DannAntwortenDieAnonymenWegeWieOhnePflichtAsync(w1);
        await welt.DannSindGesperrteWegeOhneSitzungNichtAngemeldetAsync();
        welt.DannNenntDasWegprotokollDieFreigabeJeWeg();
        await welt.DannNenntDieBeschreibungDieSperreAnJedemGesperrtenWegAsync();
        await welt.DannKannSichJbAufDerPflichtseiteAbmeldenAsync(w1);
    }

    [Test]
    public async Task Wenn_mi_ohne_Pflicht_dieselben_Wege_ruft_dann_sperrt_keiner()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();

        await welt.DannNenntWerDiePflichtAsync(welt.CookieVonMi, false);
        await welt.DannErhaeltMiAnDenselbenWegenKeineSperreAsync(welt.CookieVonMi, null);
    }

    [Test]
    public async Task Wenn_jb_das_vergebene_Passwort_ersetzt_dann_arbeitet_dieselbe_Sitzung_weiter_und_nur_das_neue_gilt()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w2 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();
        await welt.DannNenntWerDiePflichtAsync(w1, true);
        await welt.DannOeffnetSichKeinStromAsync(w1);

        await welt.DannGelingtDerWechselUndNurDasNeueGiltAsync(w1, w2);
        await welt.DannOeffnetDieselbeSitzungDenStromAsync(w1);
    }

    [Test]
    public async Task Wenn_die_Pflicht_bei_offenem_Strom_greift_dann_endet_der_Strom_am_Herzschlag()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w2 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();
        await welt.DannGelingtDerWechselUndNurDasNeueGiltAsync(w1, w2);

        await welt.DannEndetEinOffenerStromAmHerzschlagWennDiePflichtGreiftAsync(w1);
    }

    [Test]
    public async Task Wenn_der_Superadmin_bei_offenem_Strom_neu_setzt_dann_gilt_das_Cookie_nicht_mehr_und_der_Strom_endet()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w2 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();
        await welt.DannGelingtDerWechselUndNurDasNeueGiltAsync(w1, w2);

        await welt.DannEndetEinOffenerStromWennDerSuperadminNeuSetztAsync(w1);
    }

    [Test]
    public async Task Wenn_jb_das_vergebene_Passwort_noch_einmal_sendet_dann_ist_es_unveraendert_und_die_Pflicht_bleibt()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w2 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();

        await welt.DannIstDasVergebenePasswortAlsNeuesUnveraendertAsync(w1, w2);
        await welt.DannBleibtDerWechselwegBeiSechzehnKibAsync(w1);
        await welt.DannSetztEinKoerperfeldBeimAnlegenDiePflichtNichtZurueckAsync();
        await welt.DannDarfMiOhnePflichtAufDasselbeAendernAsync();
        await welt.DannGelingtDerWechselMitZwoelfZeichenNichtMitElfAsync(w1);
    }

    [Test]
    public async Task Wenn_jb_das_vergebene_Passwort_kleingeschrieben_als_neues_sendet_dann_ist_es_ein_anderes()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();

        await welt.DannIstGleichheitWoertlichAsync(w1);
    }

    [Test]
    public async Task Wenn_die_Pflicht_fuer_mi_mit_Key_gilt_dann_pausiert_der_Key_bis_zum_Wechsel_mit_Sitzung()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.MiLegtDenKeyFactoryAnAsync();
        var gesetzt = await welt.DerSuperadminSetztNeuAsync(VergebenesPasswort.Mi, VergebenesPasswort.NeuGesetztVonMi);
        Assert.That(gesetzt.Status, Is.EqualTo(204), gesetzt.Inhalt);

        await welt.DannIstMitDemKeyNurWerOffenAsync();
        var sitzung = await welt.Api.MeldeAnAsync(VergebenesPasswort.Mi, VergebenesPasswort.NeuGesetztVonMi);
        await welt.DannLegtDieSitzungUnterDerPflichtKeinenKeyAnAsync(sitzung, VergebenesPasswort.Mi);
        await welt.DannBeendetDerKeyDiePflichtNichtAsync(sitzung);
        await welt.DannSindKopfUndCookieNieGemischtAsync(sitzung, VergebenesPasswort.Mi);
        var gewechselt = await welt.Api.WechselAsync(sitzung, VergebenesPasswort.NeuGesetztVonMi, "mi-viertes-passwort-5678");
        Assert.That(gewechselt.Status, Is.EqualTo(204), gewechselt.Inhalt);
        await welt.DannGiltNachDemWechselDerselbeKeyWiederAsync();
    }

    [Test]
    public async Task Wenn_jb_nach_dem_Anlegen_einen_Key_anlegen_will_dann_entsteht_keiner()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();

        await welt.DannLegtDieSitzungUnterDerPflichtKeinenKeyAnAsync(w1, VergebenesPasswort.Jb);
    }

    [Test]
    public async Task Wenn_jb_die_Sperre_ueber_Koerper_Pfad_Methode_oder_Kopf_umgehen_will_dann_bleibt_sie()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();

        await welt.DannLiestEinGesperrterWegKeinenKoerperAsync(w1);
        await welt.DannGiltDieHerkunftVorDerPflichtAsync(w1);
        await welt.DannFuehrtKeinePfadvarianteAnDerSperreVorbeiAsync(w1);
        await welt.DannAendertKeineFremdeMethodeDenZustandAsync(w1);
        await welt.DannHelfenGefaelschteKoepfeNichtAsync(w1);
    }

    [Test]
    public async Task Wenn_der_Superadmin_unter_der_Pflicht_steht_dann_ist_auch_er_bis_zum_Wechsel_gesperrt()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();

        await welt.DannGiltDiePflichtAuchFuerDenSuperadminAsync();
    }

    [Test]
    public async Task Wenn_jb_mit_einem_Markenpasswort_alle_Ausgaenge_des_Wechsels_durchlaeuft_dann_steht_kein_Passwort_im_Protokoll()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w1 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();

        await welt.DannStehtKeinPasswortImProtokollAsync(w1);
    }
}

using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// R00101 F0042 über die API (K1, K3, K4, K6, K7) und Angriffsmatrix I0029.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ApiKeyWiderrufenTests
{
    [Test]
    public async Task Wenn_mi_factory_widerruft_dann_gilt_nur_factory_nicht_mehr_und_nichts_Geheimes_steht_im_Protokoll()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannWiderrufenMiFactoryUndNurFactoryGiltNichtMehrAsync();
    }

    [Test]
    public async Task Wenn_ein_Key_den_Widerruf_versucht_dann_wird_er_abgewiesen_auch_gegen_sich_selbst()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannWiderruftKeinKeyAuchNichtSichSelbstAsync();
    }

    [Test]
    public async Task Wenn_jb_oder_der_Superadmin_eine_fremde_Kennung_widerrufen_will_dann_antwortet_kanbanE_wie_auf_eine_unbekannte()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannSindFremdUnbekanntUndKeineGuidByteGleichAsync();
    }

    [Test]
    public async Task Wenn_Ausweis_Herkunft_oder_Passwortpflicht_fehlen_dann_widerruft_nichts()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannWeisenAnonymHerkunftUndPasswortpflichtDenWiderrufAbAsync();
    }

    [Test]
    public async Task Wenn_ein_Koerper_mitkommt_dann_wird_er_nie_gelesen_und_die_Kennung_kommt_nur_aus_dem_Pfad()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannLiestDerWiderrufDenKoerperNieUndNimmtDieKennungNurAusDemPfadAsync();
    }

    [Test]
    public async Task Wenn_die_Datenbank_nicht_erreichbar_ist_dann_antwortet_der_Widerruf_500_und_nie_204()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannBleibtDerKeyBeiAusfallDerDatenbankUnwiderrufenOhne204Async();
    }

    [Test]
    public async Task Wenn_ein_Key_widerrufen_ist_dann_ist_der_Name_wieder_frei_und_die_Obergrenze_zaehlt_nur_aktive()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannGiltNachDemWiderrufDerNameWiederUndDieObergrenzeZaehltNurAktiveAsync();
    }

    [Test]
    public async Task Wenn_Methode_oder_Pfad_variieren_dann_wird_daraus_kein_Widerruf()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannWirdAusMethodenUndPfadvariantenKeinWiderrufAsync();
    }

    [Test]
    public async Task Wenn_die_Wege_beschrieben_werden_dann_nennt_die_Beschreibung_den_Widerruf_mit_Sitzungsgrenze()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannIstDerWiderrufBeschriebenUndNurMitSitzungFreigegebenAsync();
    }

    [Test]
    public async Task Wenn_widerrufen_und_abgewiesen_wird_dann_stehen_weder_Schluessel_noch_Name_noch_Kennung_im_Protokoll()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannBleibenSchluesselNameUndPfadAusDemProtokollAsync();
    }
}

using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

[TestFixture]
[Category("Akzeptanz")]
public sealed class ApiKeyAnlegenTests
{
    [Test]
    public async Task Wenn_Mi_einen_Key_anlegt_dann_sieht_nur_Mi_den_Namen_und_den_Schluessel_nur_einmal()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannHatNiemandKeysAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await keys.DannSiehtNurMiDenKeyeintragAsync("factory");
        await keys.DannIstNurDerHashGespeichertAsync();
        await keys.DannSindWeitereKeysEindeutigUndBleibenPrivatAsync();
    }

    [Test]
    public async Task Wenn_Name_oder_Obergrenze_nicht_stimmen_dann_bleibt_die_Liste_unveraendert()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await keys.DannWerdenVergebeneUndUngueltigeNamenAbgewiesenAsync();
        await keys.DannHaeltDieObergrenzeAuchGleichzeitigAsync();
    }

    [Test]
    public async Task Wenn_sich_die_Factory_ausweist_dann_zaehlt_nur_ein_gueltiger_Bearer_Key()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await keys.DannHandeltDieFactoryAlsMiOhneSitzungAsync();
        await keys.DannSindUngueltigeAusweiseGleichwertigAsync();
    }

    [Test]
    public async Task Wenn_ein_Weg_eine_Sitzung_verlangt_dann_wird_der_Key_vor_dem_Rumpf_abgewiesen()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await keys.DannBleibenSitzungswegeGeschlossenAsync();
    }

    [Test]
    public async Task Wenn_alle_registrierten_Api_Wege_abgetastet_werden_dann_erlauben_nur_der_Wer_Weg_und_die_Lesewege_fuer_Personen_und_Benutzer_einen_Key()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.DannSindGenauWerUndDieLesewegeFuerKeysGeoeffnetAsync();
    }

    [Test]
    public async Task Wenn_der_Key_verwendet_wird_dann_erscheint_nur_seine_Kennung_im_Protokoll()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("Marke-Name-28");
        await keys.DannBleibtDerKeyAusDemProtokollAsync();
    }
}

using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Ereignisse;

// R00107 K3–K8 (I0238, F0056): der offene Key-Strom endet mit dem Ausweis — Widerruf, gelöschter Benutzer und neues Passwort am nächsten Herzschlag
// ohne Schlussrahmen, Rechteentzug sofort mit `zugriff.beendet`. Der Takt kommt aus dem Start (1 s bzw. 30 s), gewartet wird auf Rahmen und Ende.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KeyStromEndeTests
{
    [Test]
    public async Task Wenn_mi_den_Key_widerruft_dann_endet_der_Strom_hoechstens_einen_Herzschlag_spaeter_ohne_Rahmen_und_der_Platz_ist_frei()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannEndetDerStromNachWiderrufAmHerzschlagOhneSchlussrahmenAsync();
    }

    [Test]
    public async Task Wenn_ein_Administrator_das_Recht_entzieht_dann_endet_der_Strom_vor_dem_ersten_Herzschlag_mit_zugriff_beendet()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(30));
        await keys.DannBeendetDerRechteentzugDenStromSofortMitSchlussrahmenAsync();
    }

    [Test]
    public async Task Wenn_der_Superadmin_mi_loescht_dann_endet_der_Strom_am_Herzschlag_ohne_Rahmen()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannEndetDerStromNachLoeschenDesBenutzersAmHerzschlagAsync();
    }

    [Test]
    public async Task Wenn_der_Superadmin_das_Passwort_neu_setzt_dann_endet_der_Strom_am_Herzschlag_und_das_Oeffnen_verlangt_den_Wechsel()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannEndetDerStromNachNeuemPasswortAmHerzschlagAsync();
    }

    [Test]
    public async Task Wenn_der_Key_widerrufen_und_danach_das_Recht_entzogen_wird_dann_bekommt_der_Strom_nie_einen_Schlussrahmen()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(30));
        await keys.DannBekommtEinWiderrufenerKeyNachEntzugKeinenSchlussrahmenAsync();
    }

    [Test]
    public async Task Wenn_ein_zweiter_Key_desselben_Benutzers_gilt_dann_rettet_er_den_widerrufenen_Strom_nicht()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannFolgtDerHerzschlagDemKeyUndNieDemBenutzerOderDemCookieAsync();
    }

    [Test]
    public async Task Wenn_ein_Strom_offen_ist_dann_vermerkt_das_Oeffnen_die_Nutzung_und_kein_Herzschlag()
    {
        await using var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync(KeyAufrufe.Takt(1));
        await keys.DannVermerktNurDasOeffnenDieNutzungAsync();
    }
}

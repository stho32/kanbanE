using KanbanE.AcceptanceTests.Testsprache.Zertifikate;

namespace KanbanE.AcceptanceTests.Testfaelle.Zertifikate;

[TestFixture]
[Category("Akzeptanz")]
public sealed class StammzertifikatAusgebenTests
{
    [Test]
    public async Task Wenn_die_Instanz_gestartet_wurde_dann_kann_der_Betreiber_ihr_Stammzertifikat_weitergeben()
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEineGestarteteInstanz();
        await ausgabe.WennDerBetreiberDasStammzertifikatHolt();
        await ausgabe.DannVertrautEinClientDerInstanzMitDerDatei();
        await ausgabe.WennDerBetreiberDasStammzertifikatHolt();
    }

    [Test]
    public async Task Wenn_der_Zertifikatsordner_leer_ist_dann_wird_nichts_ausgestellt()
    {
        await using var ausgabe = Stammzertifikatausgabe.GegebenEinLeererZertifikatsordner();
        await ausgabe.DannMussDieInstanzZuerstStarten();
    }

    [Test]
    public async Task Wenn_nur_die_Adresse_konfiguriert_ist_dann_gelingt_die_Ausgabe_ohne_Serverlauf()
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEinBestandOhneStartkonfiguration();
        await ausgabe.WennDerBetreiberDasStammzertifikatHolt();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Befehl_unvollstaendig_oder_doppelt_ist_dann_entsteht_keine_Datei(bool doppelt)
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEinBestandOhneStartkonfiguration();
        await ausgabe.DannWirdDerUngueltigeBefehlVerweigert(doppelt);
    }
}

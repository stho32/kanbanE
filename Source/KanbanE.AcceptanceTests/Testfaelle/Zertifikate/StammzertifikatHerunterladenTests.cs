using KanbanE.AcceptanceTests.Testsprache.Zertifikate;

namespace KanbanE.AcceptanceTests.Testfaelle.Zertifikate;

[TestFixture]
[Category("Akzeptanz")]
[Category("ErwartetRot")]
public sealed class StammzertifikatHerunterladenTests
{
    [TestCase("offen", "Information")]
    [TestCase("ablage", "Information")]
    [TestCase("abgeschlossen", "Information")]
    [TestCase("abgeschlossen", "Debug")]
    public async Task Wenn_die_Instanz_ein_Stammzertifikat_hat_dann_ist_die_Datei_in_jedem_Schritt_anonym_verfuegbar(string schritt, string logStufe)
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEineGestarteteInstanz(logStufe);
        await ausgabe.GegebenDerEinrichtungsschritt(schritt);
        var datei = await ausgabe.DateiDesBefehls();

        await ausgabe.DannLaedtEinAnonymerClientDieselbeDatei(datei);

        await ausgabe.DannIstDerAbrufNurBeiDebugProtokolliert(datei, logStufe == "Debug");
    }

    [Test]
    public async Task Wenn_ein_Schluesselblock_angehaengt_ist_dann_enthaelt_der_Download_nur_das_Zertifikat()
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEineGestarteteInstanz();
        await ausgabe.GegebenDerEinrichtungsschritt("abgeschlossen");
        var datei = await ausgabe.DateiDesBefehls();
        ausgabe.GegebenEinSchluesselblockImZertifikat();

        Assert.That(await ausgabe.DateiDesBefehls(), Is.EqualTo(datei));
        await ausgabe.DannLaedtEinAnonymerClientDieselbeDatei(datei);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_das_Stammzertifikat_nicht_lesbar_ist_dann_wird_der_Download_ohne_Interna_abgewiesen(bool defekt)
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEineGestarteteInstanz();
        await ausgabe.GegebenDerEinrichtungsschritt("abgeschlossen");
        await ausgabe.DateiDesBefehls();
        ausgabe.WennDasZertifikatNichtMehrLesbarIst(defekt);

        await ausgabe.DannWirdDerDownloadOhneInternaAbgewiesen();
    }

    [Test]
    public async Task Wenn_ein_Dateiname_angefragt_wird_dann_bleibt_der_gelesene_Ort_fest()
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEineGestarteteInstanz();
        await ausgabe.GegebenDerEinrichtungsschritt("abgeschlossen");
        var datei = await ausgabe.DateiDesBefehls();

        await ausgabe.DannLaedtEinAnonymerClientDieselbeDatei(datei, mitAnderemDateinamen: true);
        await ausgabe.DannGelingtKeinSchreibenderAbruf();
        await ausgabe.DannIstDerDownloadAlsAnonymBeschrieben();
    }
}

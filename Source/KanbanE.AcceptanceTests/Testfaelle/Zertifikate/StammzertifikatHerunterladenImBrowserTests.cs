using KanbanE.AcceptanceTests.Testsprache.Zertifikate;

namespace KanbanE.AcceptanceTests.Testfaelle.Zertifikate;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class StammzertifikatHerunterladenImBrowserTests
{
    [TestCase("leer")]
    [TestCase("sendet")]
    [TestCase("fehlgeschlagen")]
    [TestCase("nicht-geklappt")]
    [TestCase("wartezeit")]
    [TestCase("abgemeldet")]
    public async Task Wenn_mi_den_Link_per_Tastatur_waehlt_dann_laesst_sich_das_Stammzertifikat_speichern(string zustand)
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEineGestarteteInstanz();
        await ausgabe.GegebenDerEinrichtungsschritt("abgeschlossen");
        var datei = await ausgabe.DateiDesBefehls();

        await ausgabe.DannLaedtDerBrowserDieselbeDatei(zustand, datei);
    }

    [Test]
    public async Task Wenn_der_Download_nicht_verfuegbar_ist_dann_bleiben_die_Eingaben_stehen()
    {
        await using var ausgabe = await Stammzertifikatausgabe.GegebenEineGestarteteInstanz();
        await ausgabe.GegebenDerEinrichtungsschritt("abgeschlossen");

        await ausgabe.DannBleibtBeimFehlendenZertifikatDieAnmeldungStehen();
    }
}

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public sealed class StammzertifikatBereitstellenInteractorTests
{
    [Test]
    public void Wenn_eine_CA_vorliegt_dann_wird_das_PEM_mit_Fingerabdruck_bereitgestellt()
    {
        using var bestand = new StammzertifikatTestbestand();
        var ca = bestand.StelleCaAus(2026);
        using var x509 = X509Certificate2.CreateFromPem(ca.ZertifikatPem);
        var fingerabdruck = BitConverter.ToString(SHA256.HashData(x509.RawData)).Replace('-', ':');

        var ergebnis = StammzertifikatBereitstellenInteractor.Lies(bestand.Ablage);

        Assert.That(ergebnis.Zertifikat?.Pem, Is.EqualTo(File.ReadAllText(bestand.CaPem)));
        Assert.That(ergebnis.Zertifikat?.Fingerabdruck, Is.EqualTo(fingerabdruck));
    }

    [Test]
    [Platform(Include = "Linux")]
    public void Wenn_der_CA_Schluessel_nicht_lesbar_ist_dann_wird_nur_der_Zertifikatsblock_bereitgestellt()
    {
        using var bestand = new StammzertifikatTestbestand();
        var ca = bestand.StelleCaAus(2026, mitAngehaengtemSchluessel: true);
        Assert.That(File.ReadAllText(bestand.CaPem).Contains(ca.SchluesselPem, StringComparison.Ordinal), Is.True);
        File.SetUnixFileMode(bestand.CaSchluessel, UnixFileMode.None);
        Assert.Throws<UnauthorizedAccessException>(() => File.ReadAllText(bestand.CaSchluessel));

        var ergebnis = StammzertifikatBereitstellenInteractor.Lies(bestand.Ablage);

        Assert.That(ergebnis.Zertifikat, Is.Not.Null);
        Assert.That(ergebnis.Zertifikat!.Pem.Equals(ca.ZertifikatPem, StringComparison.Ordinal), Is.True, "Nur der Zertifikatsblock ist öffentlich.");
    }

    [TestCase(false, "nicht-lesbar")]
    [TestCase(true, "ungueltig")]
    public void Wenn_das_Stammzertifikat_nicht_lesbar_ist_dann_bleibt_der_Bestand_unveraendert(bool defekt, string grund)
    {
        using var bestand = new StammzertifikatTestbestand();
        bestand.StelleCaAus(2026);
        if (defekt)
        {
            File.WriteAllText(bestand.CaPem, "kein zertifikat");
        }
        else
        {
            File.Delete(bestand.CaPem);
        }
        var dateienVorher = bestand.DateienImZertifikatsordner();

        var ergebnis = StammzertifikatBereitstellenInteractor.Lies(bestand.Ablage);

        Assert.That(ergebnis.Zertifikat, Is.Null);
        Assert.That(ergebnis.Grund, Is.EqualTo(grund));
        Assert.That(ergebnis.ToString(), Does.Not.Contain(bestand.Ablage.Ordner).And.Not.Contain("ca.pem"));
        Assert.That(bestand.DateienImZertifikatsordner(), Is.EqualTo(dateienVorher));
    }
}

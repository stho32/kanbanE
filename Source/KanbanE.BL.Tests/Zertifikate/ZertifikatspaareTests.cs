using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.Tests.Zertifikate;

[TestFixture]
public class ZertifikatspaareTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly SanListe Rechner = new(["nuc5"], []);

    [TestCase("vertauscht")]
    [TestCase("unlesbar")]
    [TestCase("nur öffentlich")]
    public void Wenn_der_CA_Schluessel_nicht_zum_Zertifikat_gehoert_dann_ist_die_Ausstellung_unmoeglich(string schluesselfehler)
    {
        var aussteller = new Zertifikatsaussteller();
        var ca = aussteller.StelleZertifizierungsstelleAus("nuc5", Jetzt);
        var server = aussteller.StelleServerzertifikatAus(ca, Rechner, Jetzt);
        var fremd = aussteller.StelleZertifizierungsstelleAus("nuc5", Jetzt);
        var schluessel = fremd.SchluesselPem;
        if (schluesselfehler == "unlesbar")
        {
            schluessel = "kein PEM";
        }

        if (schluesselfehler == "nur öffentlich")
        {
            using var caZertifikat = X509Certificate2.CreateFromPem(ca.ZertifikatPem);
            schluessel = PemEncoding.WriteString("PUBLIC KEY", caZertifikat.PublicKey.ExportSubjectPublicKeyInfo());
        }

        var bestand = new Zertifikatsbestand(ca.ZertifikatPem, schluessel, server.ZertifikatPem, server.SchluesselPem);

        var bedarf = Ausstellbedarf.Bestimme(bestand, Rechner, Jetzt);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.Unmoeglich));
        Assert.That(bedarf.Grund, Is.EqualTo("ca.pem passt nicht zu ca.key"));
    }

    [Test]
    public void Wenn_eine_fremde_CA_gleichen_Namens_das_Blatt_signiert_hat_dann_wird_nur_der_Server_erneuert()
    {
        var aussteller = new Zertifikatsaussteller();
        var ca = aussteller.StelleZertifizierungsstelleAus("nuc5", Jetzt);
        var fremd = aussteller.StelleZertifizierungsstelleAus("nuc5", Jetzt);
        var server = aussteller.StelleServerzertifikatAus(fremd, Rechner, Jetzt);
        var bestand = new Zertifikatsbestand(ca.ZertifikatPem, ca.SchluesselPem, server.ZertifikatPem, server.SchluesselPem);

        var bedarf = Ausstellbedarf.Bestimme(bestand, Rechner, Jetzt.AddDays(165));

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.NurServer));
        Assert.That(bedarf.Grund, Does.Contain("nicht von dieser Zertifizierungsstelle signiert"));
    }

    [Test]
    public void Wenn_CreateFromPem_ein_passendes_Paar_laesst_dann_meldet_es_den_fremden_Schluessel_als_Kryptografiefehler()
    {
        var aussteller = new Zertifikatsaussteller();
        var ca = aussteller.StelleZertifizierungsstelleAus("nuc5", Jetzt);
        var fremd = aussteller.StelleZertifizierungsstelleAus("nuc5", Jetzt);

        using var passendesPaar = X509Certificate2.CreateFromPem(ca.ZertifikatPem, ca.SchluesselPem);

        Assert.That(passendesPaar.HasPrivateKey, Is.True);
        Assert.That(() => X509Certificate2.CreateFromPem(ca.ZertifikatPem, fremd.SchluesselPem).Dispose(),
            Throws.TypeOf<CryptographicException>());
    }
}

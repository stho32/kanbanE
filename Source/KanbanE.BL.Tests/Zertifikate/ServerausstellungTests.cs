using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.Tests.Zertifikate;

[TestFixture]
public class ServerausstellungTests
{
    [TestCase(2017, 2027, 3, 1)]
    [TestCase(2025, 2028, 1, 15)]
    public void Wenn_der_Server_erneuert_wird_dann_endet_sein_neues_Blatt_spaetestens_mit_der_CA(int caJahr,
        int erwartetesJahr, int erwarteterMonat, int erwarteterTag)
    {
        var aussteller = new Zertifikatsaussteller();
        var jetzt = new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var ca = aussteller.StelleZertifizierungsstelleAus("nuc5", new DateTimeOffset(caJahr, 3, 1, 12, 0, 0, TimeSpan.Zero));
        var sanListe = new SanListe(["nuc5"], []);
        var vorgaenger = aussteller.StelleServerzertifikatAus(ca, sanListe, jetzt.AddDays(-345));

        var ergebnis = aussteller.StelleServerzertifikatAus(ca, sanListe, jetzt);

        using var blatt = X509Certificate2.CreateFromPem(ergebnis.ZertifikatPem, ergebnis.SchluesselPem);
        using var altesBlatt = X509Certificate2.CreateFromPem(vorgaenger.ZertifikatPem);
        using var stammzertifikat = X509Certificate2.CreateFromPem(ca.ZertifikatPem);
        using var kette = new X509Chain();
        kette.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kette.ChainPolicy.CustomTrustStore.Add(stammzertifikat);
        kette.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        kette.ChainPolicy.VerificationTime = jetzt.UtcDateTime;
        Assert.That(kette.Build(blatt), Is.True);
        Assert.That(blatt.NotAfter.ToUniversalTime(), Is.EqualTo(new DateTime(erwartetesJahr, erwarteterMonat, erwarteterTag, 12, 0, 0, DateTimeKind.Utc)));
        Assert.That(blatt.SerialNumber, Is.Not.EqualTo(altesBlatt.SerialNumber));
        Assert.That(blatt.PublicKey.ExportSubjectPublicKeyInfo(), Is.Not.EqualTo(altesBlatt.PublicKey.ExportSubjectPublicKeyInfo()));
    }

    [Test]
    public void Wenn_die_CA_gerade_gueltig_wurde_dann_beginnt_das_Blatt_nicht_vor_ihr()
    {
        var aussteller = new Zertifikatsaussteller();
        var ausstellzeit = new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var ca = aussteller.StelleZertifizierungsstelleAus("nuc5", ausstellzeit);
        using var stammzertifikat = X509Certificate2.CreateFromPem(ca.ZertifikatPem);
        var jetzt = new DateTimeOffset(stammzertifikat.NotBefore.ToUniversalTime()).AddSeconds(1);

        var ergebnis = aussteller.StelleServerzertifikatAus(ca, new SanListe(["nuc5"], []), jetzt);

        using var blatt = X509Certificate2.CreateFromPem(ergebnis.ZertifikatPem);
        Assert.That(blatt.NotBefore, Is.EqualTo(stammzertifikat.NotBefore));
    }
}

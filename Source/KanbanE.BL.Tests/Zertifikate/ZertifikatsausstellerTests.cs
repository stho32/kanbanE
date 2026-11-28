using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.Tests.Zertifikate;

[TestFixture]
public class ZertifikatsausstellerTests
{
    private const string ServerAuthentifizierung = "1.3.6.1.5.5.7.3.1";
    private static readonly DateTimeOffset AmAusstelltag = new(2026, 11, 28, 9, 30, 0, TimeSpan.Zero);

    [Test]
    public void Wenn_die_zertifizierungsstelle_am_28_11_2026_ausgestellt_wird_dann_ist_sie_eine_ca_mit_rsa_3072_bis_28_11_2036()
    {
        var aussteller = new Zertifikatsaussteller();

        var stelle = aussteller.StelleZertifizierungsstelleAus("nuc5", AmAusstelltag);

        using var zertifikat = X509Certificate2.CreateFromPem(stelle.ZertifikatPem, stelle.SchluesselPem);
        var grundeinschraenkung = zertifikat.Extensions.OfType<X509BasicConstraintsExtension>().Single();
        var verwendung = zertifikat.Extensions.OfType<X509KeyUsageExtension>().Single();
        using var schluessel = zertifikat.GetRSAPublicKey();
        Assert.That(grundeinschraenkung.CertificateAuthority, Is.True);
        Assert.That(verwendung.KeyUsages, Is.EqualTo(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign));
        Assert.That(schluessel?.KeySize, Is.EqualTo(3072));
        Assert.That(zertifikat.NotAfter.ToUniversalTime().Date, Is.EqualTo(new DateTime(2036, 11, 28)));
        Assert.That(zertifikat.HasPrivateKey, Is.True);
        Assert.That(stelle.SchluesselPem, Does.StartWith("-----BEGIN PRIVATE KEY-----"));
    }

    [Test]
    public void Wenn_das_serverzertifikat_ausgestellt_wird_dann_besteht_seine_kette_gegen_die_zertifizierungsstelle_mit_san_server_authentifizierung_und_einem_jahr_laufzeit()
    {
        var aussteller = new Zertifikatsaussteller();
        var stelle = aussteller.StelleZertifizierungsstelleAus("nuc5", AmAusstelltag);
        var sanListe = new SanListe(["nuc5"], [IPAddress.Parse("127.0.0.1"), IPAddress.Parse("::1"), IPAddress.Parse("192.168.178.65")]);

        var server = aussteller.StelleServerzertifikatAus(stelle, sanListe, AmAusstelltag);

        using var zertifikat = X509Certificate2.CreateFromPem(server.ZertifikatPem, server.SchluesselPem);
        using var stammzertifikat = X509Certificate2.CreateFromPem(stelle.ZertifikatPem);
        var verwendungszwecke = zertifikat.Extensions.OfType<X509EnhancedKeyUsageExtension>().Single().EnhancedKeyUsages;
        Assert.That(BestehtKette(zertifikat, stammzertifikat), Is.True);
        Assert.That(SanListe.AusZertifikat(zertifikat), Is.EqualTo(sanListe));
        Assert.That(verwendungszwecke.Cast<Oid>().Select(zweck => zweck.Value), Is.EqualTo(new[] { ServerAuthentifizierung }));
        Assert.That(zertifikat.NotAfter.ToUniversalTime().Date, Is.EqualTo(new DateTime(2027, 11, 28)));
        Assert.That(zertifikat.NotBefore.ToUniversalTime(), Is.LessThanOrEqualTo(AmAusstelltag.UtcDateTime));
    }

    [Test]
    public void Wenn_das_serverzertifikat_gegen_eine_andere_zertifizierungsstelle_geprueft_wird_dann_besteht_die_kette_nicht()
    {
        var aussteller = new Zertifikatsaussteller();
        var stelle = aussteller.StelleZertifizierungsstelleAus("nuc5", AmAusstelltag);
        var andereStelle = aussteller.StelleZertifizierungsstelleAus("nuc5", AmAusstelltag);
        var sanListe = new SanListe(["nuc5"], [IPAddress.Parse("127.0.0.1")]);

        var server = aussteller.StelleServerzertifikatAus(stelle, sanListe, AmAusstelltag);

        using var zertifikat = X509Certificate2.CreateFromPem(server.ZertifikatPem);
        using var anderesStammzertifikat = X509Certificate2.CreateFromPem(andereStelle.ZertifikatPem);
        Assert.That(BestehtKette(zertifikat, anderesStammzertifikat), Is.False);
    }

    [Test]
    public void Wenn_zertifizierungsstelle_und_serverzertifikat_als_text_ausgegeben_werden_dann_fehlt_der_private_schluessel()
    {
        var aussteller = new Zertifikatsaussteller();
        var stelle = aussteller.StelleZertifizierungsstelleAus("nuc5", AmAusstelltag);
        var server = aussteller.StelleServerzertifikatAus(stelle, new SanListe(["nuc5"], []), AmAusstelltag);

        Assert.That(stelle.SchluesselPem, Does.Contain("PRIVATE KEY"));
        Assert.That(stelle.ToString(), Does.Not.Contain("PRIVATE KEY"));
        Assert.That(server.ToString(), Does.Not.Contain("PRIVATE KEY"));
    }

    private static bool BestehtKette(X509Certificate2 zertifikat, X509Certificate2 stammzertifikat)
    {
        using var kette = new X509Chain();
        kette.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kette.ChainPolicy.CustomTrustStore.Add(stammzertifikat);
        kette.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        kette.ChainPolicy.VerificationTime = AmAusstelltag.AddDays(1).UtcDateTime;
        kette.ChainPolicy.ApplicationPolicy.Add(new Oid(ServerAuthentifizierung));
        return kette.Build(zertifikat);
    }
}

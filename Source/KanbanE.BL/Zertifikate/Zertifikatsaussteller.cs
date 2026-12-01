using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace KanbanE.BL.Zertifikate;

public sealed class Zertifikatsaussteller
{
    private const int Schluessellaenge = 3072;
    private const int LaufzeitZertifizierungsstelleInJahren = 10;
    private const int LaufzeitServerzertifikatInJahren = 1;
    private const string ServerAuthentifizierung = "1.3.6.1.5.5.7.3.1";
    private static readonly TimeSpan Uhrenabweichung = TimeSpan.FromMinutes(5);

    public Zertifizierungsstelle StelleZertifizierungsstelleAus(string hostname, DateTimeOffset jetzt)
    {
        using var schluessel = RSA.Create(Schluessellaenge);
        var anfrage = new CertificateRequest($"CN=kanbanE Zertifizierungsstelle {hostname}", schluessel, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        anfrage.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        anfrage.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        anfrage.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(anfrage.PublicKey, false));

        using var zertifikat = anfrage.CreateSelfSigned(jetzt - Uhrenabweichung, jetzt.AddYears(LaufzeitZertifizierungsstelleInJahren));
        return new Zertifizierungsstelle(zertifikat.ExportCertificatePem(), schluessel.ExportPkcs8PrivateKeyPem());
    }

    public Serverzertifikat StelleServerzertifikatAus(Zertifizierungsstelle zertifizierungsstelle, SanListe sanListe, DateTimeOffset jetzt)
    {
        using var ausstellerzertifikat = X509Certificate2.CreateFromPem(zertifizierungsstelle.ZertifikatPem, zertifizierungsstelle.SchluesselPem);
        using var schluessel = RSA.Create(Schluessellaenge);
        var anfrage = new CertificateRequest("CN=kanbanE", schluessel, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        anfrage.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        anfrage.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        anfrage.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(ServerAuthentifizierung)], false));
        anfrage.CertificateExtensions.Add(sanListe.AlsErweiterung());
        anfrage.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(ausstellerzertifikat, true, false));

        var (beginn, ablauf) = Gueltigkeitsfenster(ausstellerzertifikat, jetzt);
        using var zertifikat = anfrage.Create(ausstellerzertifikat, beginn, ablauf, NeueSeriennummer());
        return new Serverzertifikat(zertifikat.ExportCertificatePem(), schluessel.ExportPkcs8PrivateKeyPem());
    }

    private static (DateTimeOffset Beginn, DateTimeOffset Ablauf) Gueltigkeitsfenster(X509Certificate2 ca, DateTimeOffset jetzt)
    {
        var beginn = jetzt - Uhrenabweichung;
        var fruehesterBeginn = ca.NotBefore.ToUniversalTime();
        if (beginn < fruehesterBeginn)
        {
            beginn = fruehesterBeginn;
        }

        var ablauf = jetzt.AddYears(LaufzeitServerzertifikatInJahren);
        var spaetesterAblauf = ca.NotAfter.ToUniversalTime();
        if (ablauf > spaetesterAblauf)
        {
            ablauf = spaetesterAblauf;
        }

        return (beginn, ablauf);
    }

    private static byte[] NeueSeriennummer()
    {
        var seriennummer = RandomNumberGenerator.GetBytes(16);
        seriennummer[0] &= 0x7F;
        return seriennummer;
    }
}

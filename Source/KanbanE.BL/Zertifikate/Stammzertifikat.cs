using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Start;

namespace KanbanE.BL.Zertifikate;

public sealed record Stammzertifikat(string Pem, string Fingerabdruck, DateTimeOffset Ablauf)
{
    internal static Stammzertifikat Bilde(string pemText, string ort = "ca.pem")
    {
        try
        {
            using var zertifikat = X509Certificate2.CreateFromPem(pemText);
            var hash = zertifikat.GetCertHash(HashAlgorithmName.SHA256);
            var fingerabdruck = BitConverter.ToString(hash).Replace('-', ':');
            return new Stammzertifikat(zertifikat.ExportCertificatePem(), fingerabdruck, zertifikat.NotAfter.ToUniversalTime());
        }
        catch (CryptographicException)
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"Zertifikate: {ort}: ca.pem enthält kein lesbares Zertifikat.");
        }
    }
}

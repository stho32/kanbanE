using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace KanbanE.BL.Zertifikate;

internal static class ZertifikatspaarPruefen
{
    internal static X509Certificate2? LiesZertifikat(string pem)
    {
        try
        {
            return X509Certificate2.CreateFromPem(pem);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    internal static bool PasstZumPrivatenSchluessel(X509Certificate2 zertifikat, string pem)
    {
        if (!BeginntMitPrivatemRsaSchluessel(pem))
        {
            return false;
        }

        try
        {
            using var schluessel = RSA.Create();
            schluessel.ImportFromPem(pem);
            return zertifikat.PublicKey.ExportSubjectPublicKeyInfo().AsSpan()
                .SequenceEqual(schluessel.ExportSubjectPublicKeyInfo());
        }
        catch (Exception fehler) when (fehler is CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    internal static bool IstVonDieserCaSigniert(X509Certificate2 server, X509Certificate2 ca, DateTimeOffset jetzt)
    {
        using var kette = new X509Chain();
        kette.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kette.ChainPolicy.CustomTrustStore.Add(ca);
        kette.ChainPolicy.DisableCertificateDownloads = true;
        kette.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        kette.ChainPolicy.VerificationTime = jetzt.UtcDateTime;
        kette.ChainPolicy.VerificationFlags = X509VerificationFlags.IgnoreNotTimeValid;
        return kette.Build(server) && kette.ChainElements.Count == 2;
    }

    private static bool BeginntMitPrivatemRsaSchluessel(ReadOnlySpan<char> pem)
    {
        var hatPemBlock = PemEncoding.TryFind(pem, out var block);
        return hatPemBlock && pem[block.Label] is "PRIVATE KEY" or "RSA PRIVATE KEY";
    }
}

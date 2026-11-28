using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace KanbanE.Web.Zertifikate;

internal static class HttpsEndpunkt
{
    public static X509Certificate2 Lade(Serverzertifikat serverzertifikat, string ordner)
    {
        try
        {
            return X509Certificate2.CreateFromPem(serverzertifikat.ZertifikatPem, serverzertifikat.SchluesselPem);
        }
        catch (CryptographicException fehler)
        {
            throw new ZertifikateNichtVerfuegbarException(ordner, "server.pem oder server.key nicht ladbar", fehler);
        }
    }

    public static void Richte(KestrelServerOptions kestrel, string adresse, int port, X509Certificate2 serverzertifikat)
    {
        kestrel.Configure(new ConfigurationBuilder().Build());
        Action<ListenOptions> nurTls = endpunkt => endpunkt.UseHttps(serverzertifikat);

        var bindeadresse = Bindeadresse.Aus(adresse);
        if (bindeadresse.IpAdresse is { } ipAdresse)
        {
            kestrel.Listen(ipAdresse, port, nurTls);
            return;
        }

        if (bindeadresse.IstLocalhost)
        {
            kestrel.ListenLocalhost(port, nurTls);
            return;
        }

        kestrel.ListenAnyIP(port, nurTls);
    }
}

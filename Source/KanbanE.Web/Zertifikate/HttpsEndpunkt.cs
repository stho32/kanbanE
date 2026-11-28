using System.Net;
using System.Security.Cryptography.X509Certificates;
using KanbanE.BL.Zertifikate;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace KanbanE.Web.Zertifikate;

internal static class HttpsEndpunkt
{
    private const string NurLoopback = "localhost";

    public static void Richte(KestrelServerOptions kestrel, string adresse, int port, Serverzertifikat serverzertifikat)
    {
        kestrel.Configure(new ConfigurationBuilder().Build());
        var zertifikat = X509Certificate2.CreateFromPem(serverzertifikat.ZertifikatPem, serverzertifikat.SchluesselPem);
        Action<ListenOptions> nurTls = endpunkt => endpunkt.UseHttps(zertifikat);

        if (IPAddress.TryParse(adresse, out var ipAdresse))
        {
            kestrel.Listen(ipAdresse, port, nurTls);
            return;
        }

        var istNurLoopback = string.Equals(adresse, NurLoopback, StringComparison.OrdinalIgnoreCase);
        if (istNurLoopback)
        {
            kestrel.ListenLocalhost(port, nurTls);
            return;
        }

        kestrel.ListenAnyIP(port, nurTls);
    }
}

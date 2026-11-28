using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed record Rechneradressen(string Hostname, string Loopback, string ErsteLanAdresse)
{
    public static Rechneradressen DesTestrechners()
    {
        var hostname = Dns.GetHostName();
        var lanAdresse = ErsteAufwaertsGerichteteLanAdresse();
        if (lanAdresse is null)
        {
            throw new InvalidOperationException(
                "Der Testrechner hat keine aufwärts gerichtete LAN-Adresse (IPv4, nicht Loopback, nicht Link-Local); R00002 verlangt sie als A2.");
        }

        return new Rechneradressen(hostname, "127.0.0.1", lanAdresse.ToString());
    }

    private static IPAddress? ErsteAufwaertsGerichteteLanAdresse()
    {
        foreach (var schnittstelle in NetworkInterface.GetAllNetworkInterfaces())
        {
            var istLanSchnittstelle = schnittstelle.OperationalStatus == OperationalStatus.Up
                && schnittstelle.NetworkInterfaceType != NetworkInterfaceType.Loopback;
            if (!istLanSchnittstelle)
            {
                continue;
            }

            var lanAdresse = schnittstelle.GetIPProperties().UnicastAddresses.Select(eintrag => eintrag.Address).FirstOrDefault(IstLanAdresse);
            if (lanAdresse is not null)
            {
                return lanAdresse;
            }
        }

        return null;
    }

    private static bool IstLanAdresse(IPAddress adresse)
    {
        var istIpv4 = adresse.AddressFamily == AddressFamily.InterNetwork;
        var istLinkLocal = adresse.ToString().StartsWith("169.254.", StringComparison.Ordinal);
        return istIpv4 && !IPAddress.IsLoopback(adresse) && !istLinkLocal;
    }
}

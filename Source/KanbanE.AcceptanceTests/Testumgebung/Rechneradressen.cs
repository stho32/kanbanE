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

            foreach (var eintrag in schnittstelle.GetIPProperties().UnicastAddresses)
            {
                var istLanAdresse = eintrag.Address.AddressFamily == AddressFamily.InterNetwork
                    && !IPAddress.IsLoopback(eintrag.Address)
                    && !eintrag.Address.ToString().StartsWith("169.254.", StringComparison.Ordinal);
                if (istLanAdresse)
                {
                    return eintrag.Address;
                }
            }
        }

        return null;
    }
}

using System.Net;

namespace KanbanE.BL.Zertifikate;

public static class SanListeBilden
{
    private static readonly IPNetwork Ipv4LinkLocal = IPNetwork.Parse("169.254.0.0/16");
    private static readonly IPNetwork Ipv4Multicast = IPNetwork.Parse("224.0.0.0/4");

    public static SanListe Aus(string hostname, string konfigurierteAdresse, Schnittstellenadressen adressen)
    {
        var dnsNamen = new List<string> { hostname };
        var ipAdressen = new List<IPAddress> { IPAddress.Loopback, IPAddress.IPv6Loopback };
        NimmKonfigurierteAdresseAuf(konfigurierteAdresse, dnsNamen, ipAdressen);
        ipAdressen.AddRange(AusstellbareAdressenAufwaertsGerichteterSchnittstellen(adressen));
        return new SanListe(dnsNamen, ipAdressen);
    }

    private static void NimmKonfigurierteAdresseAuf(string konfigurierteAdresse, List<string> dnsNamen, List<IPAddress> ipAdressen)
    {
        if (!IPAddress.TryParse(konfigurierteAdresse, out var konfigurierteIp))
        {
            dnsNamen.Add(konfigurierteAdresse);
            return;
        }

        if (IstAusstellbar(konfigurierteIp))
        {
            ipAdressen.Add(konfigurierteIp);
        }
    }

    private static List<IPAddress> AusstellbareAdressenAufwaertsGerichteterSchnittstellen(Schnittstellenadressen adressen)
    {
        var ausstellbare = new List<IPAddress>();
        foreach (var adresse in adressen)
        {
            var gehoertInsZertifikat = adresse.IstAufwaerts && IstAusstellbar(adresse.Adresse);
            if (gehoertInsZertifikat)
            {
                ausstellbare.Add(adresse.Adresse);
            }
        }

        return ausstellbare;
    }

    private static bool IstAusstellbar(IPAddress adresse)
    {
        var istUnspezifisch = adresse.Equals(IPAddress.Any) || adresse.Equals(IPAddress.IPv6Any);
        var istLinkLocal = adresse.IsIPv6LinkLocal || Ipv4LinkLocal.Contains(adresse);
        var istMulticast = adresse.IsIPv6Multicast || Ipv4Multicast.Contains(adresse);
        return !istUnspezifisch && !istLinkLocal && !istMulticast;
    }
}

using System.Net;
using System.Net.Sockets;
using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Instanz;

public sealed class InstanzInteractor
{
    private readonly string _adresse;
    private readonly int _port;
    private readonly string _version;

    public InstanzInteractor(string adresse, int port, string version)
    {
        _adresse = adresse;
        _port = port;
        _version = version;
    }

    public Instanzauskunft Auskunft(Einrichtungszustand einrichtung)
    {
        return new Instanzauskunft(Adresse(), _version, NameDesZustands(einrichtung));
    }

    public string Adresse()
    {
        return $"https://{HostteilDerAdresse()}:{_port}";
    }

    private static string NameDesZustands(Einrichtungszustand einrichtung)
    {
        switch (einrichtung)
        {
            case Einrichtungszustand.Offen:
                return "offen";
            case Einrichtungszustand.Abgeschlossen:
                return "abgeschlossen";
            default:
                throw new ArgumentOutOfRangeException(nameof(einrichtung), einrichtung, "Unbekannter Einrichtungszustand.");
        }
    }

    private string HostteilDerAdresse()
    {
        var istIpv6Adresse = IPAddress.TryParse(_adresse, out var ipAdresse) && ipAdresse.AddressFamily == AddressFamily.InterNetworkV6;
        if (istIpv6Adresse)
        {
            return $"[{_adresse}]";
        }

        return _adresse;
    }
}

using System.Net;
using System.Net.Sockets;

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

    public Instanzauskunft Auskunft()
    {
        var adresse = $"https://{HostteilDerAdresse()}:{_port}";
        return new Instanzauskunft(adresse, _version);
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

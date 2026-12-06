using System.Net;
using System.Net.Sockets;

namespace KanbanE.BL.Start;

public sealed class Portprobe(Action<IPAddress, int> binde, Func<string, bool> istAufloesbar) : IPortprobe
{
    public Portprobe() : this(BindeEchtKurz, IstEchtAufloesbar)
    {
    }

    public void Pruefe(string adresse, int port)
    {
        var bindeadresse = Bindeadresse.Aus(adresse);
        if (bindeadresse.IpAdresse is { } ipAdresse)
        {
            BindeKurz(adresse, port, [ipAdresse]);
            return;
        }

        if (bindeadresse.IstLocalhost)
        {
            BindeKurz(adresse, port, [IPAddress.Loopback, IPAddress.IPv6Loopback], alleWerdenGeprueft: true);
            return;
        }

        if (!istAufloesbar(adresse))
        {
            throw new StartVerweigertException(Startcode.Konfiguration, $"Konfiguration: Adresse {adresse} ist nicht auflösbar.");
        }

        BindeKurz(adresse, port, [IPAddress.IPv6Any, IPAddress.Any]);
    }

    private void BindeKurz(string adresse, int port, IPAddress[] kandidaten, bool alleWerdenGeprueft = false)
    {
        var ursachen = new List<string>();
        SocketException? letzterFehler = null;
        var istGebunden = false;
        foreach (var kandidat in kandidaten)
        {
            try
            {
                binde(kandidat, port);
                istGebunden = true;
                if (!alleWerdenGeprueft)
                {
                    return;
                }
            }
            catch (SocketException fehler) when (fehler.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                throw StartVerweigertException.PortBelegt(adresse, port, Portquelle.Vorprobe, fehler);
            }
            catch (SocketException fehler)
            {
                letzterFehler = fehler;
                ursachen.Add(Ursache(fehler));
            }
        }

        if (istGebunden)
        {
            return;
        }

        var text = $"Konfiguration: Adresse {adresse} Port {port} nicht bindbar: {string.Join("; ", ursachen.Distinct())}.";
        throw new StartVerweigertException(Startcode.Konfiguration, text, letzterFehler);
    }

    private static string Ursache(SocketException fehler)
    {
        return fehler.SocketErrorCode switch
        {
            SocketError.AddressNotAvailable => "Adresse nicht auf diesem Rechner vorhanden",
            SocketError.AddressFamilyNotSupported => "Adressfamilie nicht unterstützt",
            SocketError.AccessDenied => "Zugriff verweigert (privilegierter Port?)",
            _ => fehler.SocketErrorCode.ToString()
        };
    }

    private static bool IstEchtAufloesbar(string name)
    {
        try
        {
            return Dns.GetHostAddresses(name).Length > 0;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private static void BindeEchtKurz(IPAddress adresse, int port)
    {
        using var socket = new Socket(adresse.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        var bindetAufBeidenAdressfamilien = adresse.Equals(IPAddress.IPv6Any);
        if (bindetAufBeidenAdressfamilien)
        {
            socket.DualMode = true;
        }

        socket.Bind(new IPEndPoint(adresse, port));
    }
}

using System.Net;
using System.Net.Sockets;

namespace KanbanE.BL.Start;

public sealed class Portprobe(Action<IPAddress, int> binde) : IPortprobe
{
    public Portprobe() : this(BindeEchtKurz)
    {
    }

    public void Pruefe(string adresse, int port)
    {
        try
        {
            var bindeadresse = Bindeadresse.Aus(adresse);
            BindeKurz(bindeadresse, port);
        }
        catch (SocketException fehler) when (fehler.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            throw StartVerweigertException.PortBelegt(adresse, port, fehler);
        }
    }

    private void BindeKurz(Bindeadresse bindeadresse, int port)
    {
        if (bindeadresse.IpAdresse is { } ipAdresse)
        {
            binde(ipAdresse, port);
            return;
        }

        if (bindeadresse.IstLocalhost)
        {
            BindeLoopbackKurz(port);
            return;
        }

        if (Socket.OSSupportsIPv6)
        {
            binde(IPAddress.IPv6Any, port);
            return;
        }

        binde(IPAddress.Any, port);
    }

    private void BindeLoopbackKurz(int port)
    {
        if (Socket.OSSupportsIPv4)
        {
            binde(IPAddress.Loopback, port);
        }

        if (Socket.OSSupportsIPv6)
        {
            binde(IPAddress.IPv6Loopback, port);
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

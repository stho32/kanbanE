using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace KanbanE.BL.IntegrationTests.Start;

internal static class TcpVerbindungsrest
{
    public static int Erzeuge(bool serverSchliesstZuerst)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var klient = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        klient.Connect(IPAddress.Loopback, port);
        using var server = listener.AcceptSocket();

        if (serverSchliesstZuerst)
        {
            SchliesseZuerst(server, klient);
        }
        else
        {
            SchliesseZuerst(klient, server);
        }

        return port;
    }

    public static bool HatTimeWait(int port) => HatZustand(port, "06");

    public static bool HatListener(int port) => HatZustand(port, "0A");

    private static void SchliesseZuerst(Socket erster, Socket zweiter)
    {
        erster.ReceiveTimeout = 5_000;
        zweiter.ReceiveTimeout = 5_000;
        var puffer = new byte[1];
        erster.Shutdown(SocketShutdown.Send);
        Assert.That(zweiter.Receive(puffer), Is.Zero, "Die Gegenseite beobachtet das erste FIN.");
        zweiter.Shutdown(SocketShutdown.Send);
        Assert.That(erster.Receive(puffer), Is.Zero, "Die zuerst schließende Seite beobachtet das zweite FIN.");
    }

    private static bool HatZustand(int port, string zustand)
    {
        var portSuffix = ":" + port.ToString("X4", CultureInfo.InvariantCulture);
        return HatZustandIn("/proc/net/tcp", portSuffix, zustand)
            || HatZustandIn("/proc/net/tcp6", portSuffix, zustand);
    }

    private static bool HatZustandIn(string pfad, string portSuffix, string zustand)
    {
        foreach (var zeile in File.ReadLines(pfad).Skip(1))
        {
            var spalten = zeile.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var passt = spalten[1].EndsWith(portSuffix, StringComparison.Ordinal) && spalten[3] == zustand;
            if (passt)
            {
                return true;
            }
        }

        return false;
    }
}

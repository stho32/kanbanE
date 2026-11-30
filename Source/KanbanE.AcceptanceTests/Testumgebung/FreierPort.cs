using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class FreierPort
{
    private const int ErsterPort = 20000;
    private const int LetzterPort = 29999;
    private static readonly ConcurrentDictionary<int, byte> ReserviertePorts = new();

    public static Portreservierung Ermittle()
    {
        const string pfad = "/proc/sys/net/ipv4/ip_local_port_range";
        var grenzen = File.ReadAllText(pfad).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var kurzlebigerBereich = (int.Parse(grenzen[0]), int.Parse(grenzen[1]));
        var kandidaten = Enumerable.Range(ErsterPort, LetzterPort - ErsterPort + 1).ToArray();
        Random.Shared.Shuffle(kandidaten);
        return Reserviere(kurzlebigerBereich, kandidaten);
    }

    internal static Portreservierung Reserviere((int Anfang, int Ende) kurzlebig, IEnumerable<int> kandidaten)
    {
        var bereicheUeberlappen = kurzlebig.Anfang <= LetzterPort && kurzlebig.Ende >= ErsterPort;
        if (bereicheUeberlappen)
        {
            throw new InvalidOperationException(
                $"Testports {ErsterPort}–{LetzterPort} überlappen kurzlebige Ports {kurzlebig.Anfang}–{kurzlebig.Ende}.");
        }

        foreach (var port in kandidaten)
        {
            var liegtImTestbereich = port is >= ErsterPort and <= LetzterPort;
            if (!liegtImTestbereich)
            {
                throw new ArgumentOutOfRangeException(nameof(kandidaten), port, "Port liegt außerhalb des Testbereichs.");
            }

            var istNeuReserviert = ReserviertePorts.TryAdd(port, 0);
            if (!istNeuReserviert)
            {
                continue;
            }

            try
            {
                if (KannBinden(port))
                {
                    return new Portreservierung(port);
                }
            }
            catch
            {
                ReserviertePorts.TryRemove(port, out _);
                throw;
            }

            ReserviertePorts.TryRemove(port, out _);
        }

        throw new InvalidOperationException($"Kein freier Testport in {ErsterPort}–{LetzterPort}.");
    }

    private static bool KannBinden(int port)
    {
        using var socket = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp);
        socket.DualMode = true;
        try
        {
            socket.Bind(new IPEndPoint(IPAddress.IPv6Any, port));
            return true;
        }
        catch (SocketException fehler) when (fehler.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            return false;
        }
    }

    public static bool IstErreichbar(int port)
    {
        using var klient = new TcpClient();
        try
        {
            klient.Connect(IPAddress.Loopback, port);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    internal sealed class Portreservierung(int port) : IDisposable
    {
        private int _freizugebenderPort = port;

        internal int Nummer { get; } = port;

        public void Dispose()
        {
            var bisherReserviert = Interlocked.Exchange(ref _freizugebenderPort, 0);
            if (bisherReserviert != 0)
            {
                ReserviertePorts.TryRemove(bisherReserviert, out _);
            }
        }
    }
}

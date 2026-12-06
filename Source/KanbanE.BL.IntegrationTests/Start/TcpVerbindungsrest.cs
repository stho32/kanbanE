using System.Globalization;
using System.Net;
using System.Net.Sockets;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.BL.IntegrationTests.Start;

internal sealed class TcpVerbindungsrest : IDisposable
{
    private const string ZustandTimeWait = "06";
    private const string ZustandListen = "0A";
    private const int ZeilenspalteLokaleAdresse = 1; // /proc/net/tcp: "sl local_address rem_address st ..."
    private const int ZeilenspalteZustand = 3;
    private const int GegenseiteTimeoutMillisekunden = 5_000;

    private readonly FreierPort.Portreservierung _reservierung;

    private TcpVerbindungsrest(FreierPort.Portreservierung reservierung)
    {
        _reservierung = reservierung;
    }

    public int Port => _reservierung.Nummer;

    /// <summary>Der Port stammt aus dem reservierten Testbereich und bleibt bis zum Dispose gesperrt, auch nachdem der Listener weg ist.</summary>
    public static TcpVerbindungsrest Erzeuge(bool serverSchliesstZuerst)
    {
        var reservierung = FreierPort.Ermittle();
        try
        {
            ErzeugeRestAuf(reservierung.Nummer, serverSchliesstZuerst);
            return new TcpVerbindungsrest(reservierung);
        }
        catch
        {
            reservierung.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        _reservierung.Dispose();
    }

    private static void ErzeugeRestAuf(int port, bool serverSchliesstZuerst)
    {
        using var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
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
    }

    public static bool HatTimeWait(int port) => HatZustand(port, ZustandTimeWait);

    public static bool HatListener(int port) => HatZustand(port, ZustandListen);

    private static void SchliesseZuerst(Socket erster, Socket zweiter)
    {
        erster.ReceiveTimeout = GegenseiteTimeoutMillisekunden;
        zweiter.ReceiveTimeout = GegenseiteTimeoutMillisekunden;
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
            var passt = spalten[ZeilenspalteLokaleAdresse].EndsWith(portSuffix, StringComparison.Ordinal)
                && spalten[ZeilenspalteZustand] == zustand;
            if (passt)
            {
                return true;
            }
        }

        return false;
    }
}

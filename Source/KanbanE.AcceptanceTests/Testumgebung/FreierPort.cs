using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class FreierPort
{
    private const int ErsterPort = 20000;
    private const int LetzterPort = 29999;
    private const int LinuxEwouldblock = 11;
    private static readonly int[] DienstPorts = [46767, 46780]; // Board und Demo laut AI-Team/factory.md: nie binden, auch nicht kurz.
    private static readonly string GemeinsamerSperrordner = Path.Combine(Path.GetTempPath(), "kanbanE-testports");
    private static readonly ConcurrentDictionary<(string Ordner, int Port), byte> ReserviertePorts = new();

    public static Portreservierung Ermittle(IReadOnlyCollection<int>? ausgeschlossenePorts = null)
    {
        const string pfad = "/proc/sys/net/ipv4/ip_local_port_range";
        var grenzen = File.ReadAllText(pfad).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var kurzlebigerBereich = (int.Parse(grenzen[0]), int.Parse(grenzen[1]));
        var kandidaten = Enumerable.Range(ErsterPort, LetzterPort - ErsterPort + 1).ToArray();
        Random.Shared.Shuffle(kandidaten);
        if (ausgeschlossenePorts is null)
        {
            return Reserviere(kurzlebigerBereich, kandidaten);
        }

        var unversuchtePorts = kandidaten.Where(port => !ausgeschlossenePorts.Contains(port));
        return Reserviere(kurzlebigerBereich, unversuchtePorts);
    }

    internal static Portreservierung Reserviere((int Anfang, int Ende) kurzlebig, IEnumerable<int> kandidaten, string? sperrordner = null, Func<int, bool>? kannBinden = null)
    {
        var ordner = sperrordner ?? GemeinsamerSperrordner;
        var bereicheUeberlappen = kurzlebig.Anfang <= LetzterPort && kurzlebig.Ende >= ErsterPort;
        if (bereicheUeberlappen)
        {
            throw new InvalidOperationException(
                $"Testports {ErsterPort}–{LetzterPort} überlappen kurzlebige Ports {kurzlebig.Anfang}–{kurzlebig.Ende}.");
        }

        foreach (var port in kandidaten)
        {
            var gehoertEinemDienst = DienstPorts.Contains(port);
            if (gehoertEinemDienst)
            {
                continue;
            }

            var liegtImTestbereich = port is >= ErsterPort and <= LetzterPort;
            if (!liegtImTestbereich)
            {
                throw new ArgumentOutOfRangeException(nameof(kandidaten), port, "Port liegt außerhalb des Testbereichs.");
            }

            var istNeuReserviert = ReserviertePorts.TryAdd((ordner, port), 0);
            if (!istNeuReserviert)
            {
                continue;
            }

            try
            {
                var sperre = VersuchePortZuSperren(port, ordner, kannBinden ?? KannBinden);
                if (sperre is not null)
                {
                    return new Portreservierung(ordner, port, sperre);
                }
            }
            catch
            {
                ReserviertePorts.TryRemove((ordner, port), out _);
                throw;
            }

            ReserviertePorts.TryRemove((ordner, port), out _);
        }

        throw new InvalidOperationException($"Kein freier Testport in {ErsterPort}–{LetzterPort}.");
    }

    private static FileStream? VersuchePortZuSperren(int port, string sperrordner, Func<int, bool> kannBinden)
    {
        var istFrei = kannBinden(port);
        if (!istFrei)
        {
            return null;
        }

        var ordner = Directory.CreateDirectory(sperrordner);
        var dateiname = port.ToString(CultureInfo.InvariantCulture) + ".lock";
        var pfad = Path.Combine(ordner.FullName, dateiname);
        try
        {
            return new FileStream(pfad, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException fehler) when (fehler.HResult == LinuxEwouldblock)
        {
            return null;
        }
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

    internal sealed class Portreservierung(string ordner, int port, FileStream sperre) : IDisposable
    {
        private FileStream? _sperre = sperre;

        internal int Nummer { get; } = port;

        public void Dispose()
        {
            var gehalteneSperre = Interlocked.Exchange(ref _sperre, null);
            if (gehalteneSperre is null)
            {
                return;
            }

            try
            {
                // Die Datei muss dieselbe bleiben, solange ein anderer Prozess sie öffnen kann.
                gehalteneSperre.Dispose();
            }
            finally
            {
                ReserviertePorts.TryRemove((ordner, Nummer), out _);
            }
        }
    }
}

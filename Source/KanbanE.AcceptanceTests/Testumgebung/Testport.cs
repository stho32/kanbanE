using System.Net;
using System.Net.Sockets;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed class Testport : IDisposable
{
    private readonly FreierPort.Portreservierung _reservierung;
    private readonly Socket _socket;

    private Testport(FreierPort.Portreservierung reservierung, Socket socket)
    {
        _reservierung = reservierung;
        _socket = socket;
        Nummer = ((IPEndPoint)socket.LocalEndPoint!).Port;
    }

    public int Nummer { get; }

    public static Testport Binde()
    {
        var reservierung = FreierPort.Ermittle();
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            socket.Bind(new IPEndPoint(IPAddress.Loopback, reservierung.Nummer));
            return new Testport(reservierung, socket);
        }
        catch
        {
            socket.Dispose();
            reservierung.Dispose();
            throw;
        }
    }

    public void Lausche()
    {
        _socket.Listen();
    }

    public int MissFehlernummerEinesZweitenBinds()
    {
        using var zweiterSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var endpunkt = new IPEndPoint(IPAddress.Loopback, Nummer);
        var fehler = Assert.Throws<SocketException>(() => zweiterSocket.Bind(endpunkt));
        Assert.That(fehler.SocketErrorCode, Is.EqualTo(SocketError.AddressAlreadyInUse));
        return fehler.NativeErrorCode;
    }

    public void Dispose()
    {
        _socket.Dispose();
        _reservierung.Dispose();
    }
}

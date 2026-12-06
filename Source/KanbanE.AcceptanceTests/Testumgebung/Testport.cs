using System.Net;
using System.Net.Sockets;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed class Testport : IDisposable
{
    private readonly Socket _socket;

    private Testport(Socket socket)
    {
        _socket = socket;
        Nummer = ((IPEndPoint)socket.LocalEndPoint!).Port;
    }

    public int Nummer { get; }

    public static Testport Binde()
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            return new Testport(socket);
        }
        catch
        {
            socket.Dispose();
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
    }
}

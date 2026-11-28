using System.Net;
using System.Net.Sockets;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class FreierPort
{
    public static int Ermittle()
    {
        var horcher = new TcpListener(IPAddress.Loopback, 0);
        horcher.Start();
        var port = ((IPEndPoint)horcher.LocalEndpoint).Port;
        horcher.Stop();
        return port;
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
}

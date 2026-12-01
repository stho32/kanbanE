using System.Net;
using System.Net.Sockets;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class Repositorysocket : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    public Repositorysocket() => _listener.Start();

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public async Task PruefeNurDieKontrollverbindungAsync()
    {
        using var klient = new TcpClient(AddressFamily.InterNetwork);
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await klient.ConnectAsync(IPAddress.Loopback, Port, frist.Token);
        using var angenommen = await _listener.AcceptTcpClientAsync(frist.Token);
        Assert.That(angenommen.Client.RemoteEndPoint, Is.EqualTo(klient.Client.LocalEndPoint),
            "Vor der Kontrollverbindung darf keine andere Verbindung angenommen worden sein.");
        Assert.That(_listener.Pending(), Is.False, "Auch hinter der Kontrollverbindung darf keine weitere warten.");
    }

    public void Dispose() => _listener.Stop();
}

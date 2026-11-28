using System.Net.Sockets;
using System.Text;

namespace KanbanE.AcceptanceTests.Treiber;

internal static class Klartextprobe
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(10);

    public static async Task<Klartextantwort> SendeAsync(string host, int port, string pfad)
    {
        using var verbindung = new TcpClient();
        await verbindung.ConnectAsync(host, port);
        var strom = verbindung.GetStream();
        var anfrage = Encoding.ASCII.GetBytes($"GET {pfad} HTTP/1.1\r\nHost: {host}:{port}\r\nConnection: close\r\n\r\n");
        await strom.WriteAsync(anfrage);

        using var abbruch = new CancellationTokenSource(Frist);
        var puffer = new byte[4096];
        var anzahlBytes = 0;
        try
        {
            var gelesen = await strom.ReadAsync(puffer, abbruch.Token);
            while (gelesen > 0)
            {
                anzahlBytes += gelesen;
                gelesen = await strom.ReadAsync(puffer, abbruch.Token);
            }
        }
        catch (OperationCanceledException)
        {
            return new Klartextantwort(anzahlBytes, false);
        }
        catch (IOException)
        {
            return new Klartextantwort(anzahlBytes, true);
        }

        return new Klartextantwort(anzahlBytes, true);
    }
}

internal sealed record Klartextantwort(int AnzahlBytes, bool VerbindungGeschlossen);

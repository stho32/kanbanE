using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// R00118 K7 (ADR-0079 „Erprobt“): ein Wegwerf-Kestrel ohne Sperre gibt Rohziel und aufgelösten Pfad zurück. Zeigt ein künftiges Kestrel eine weitere
// Auflösung, wird die Probe rot und weist auf die ADR; die Regel der Sperre muss dann mindestens so viel treffen wie Kestrel auflöst.
internal sealed class Kestrelaufloesung : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly int _port;

    private Kestrelaufloesung(WebApplication app, int port)
    {
        _app = app;
        _port = port;
    }

    public sealed record Aufloesung(string Rohziel, string Pfad);

    public static async Task<Kestrelaufloesung> StarteAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        var app = builder.Build();
        app.Run(async kontext =>
        {
            var rohziel = kontext.Features.Get<IHttpRequestFeature>()!.RawTarget;
            var bytes = Encoding.UTF8.GetBytes(rohziel + "\n" + kontext.Request.Path.Value);
            kontext.Response.ContentLength = bytes.Length;
            await kontext.Response.Body.WriteAsync(bytes);
        });
        await app.StartAsync();
        var adressen = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;
        var port = new Uri(adressen.First()).Port;
        return new Kestrelaufloesung(app, port);
    }

    public async Task<Aufloesung> FrageAsync(string rohziel)
    {
        using var tcp = new TcpClient();
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        await tcp.ConnectAsync(IPAddress.Loopback, _port, ende.Token);
        var strom = tcp.GetStream();
        var anfrage = Encoding.ASCII.GetBytes($"GET {rohziel} HTTP/1.1\r\nHost: 127.0.0.1:{_port}\r\nConnection: close\r\n\r\n");
        await strom.WriteAsync(anfrage, ende.Token);
        using var puffer = new MemoryStream();
        await strom.CopyToAsync(puffer, ende.Token);
        var text = Encoding.UTF8.GetString(puffer.ToArray());
        var statuszeile = text[..text.IndexOf("\r\n", StringComparison.Ordinal)];
        var kopfende = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        var hatKoerper = statuszeile.Contains(" 200 ", StringComparison.Ordinal) && kopfende >= 0;
        Assert.That(hatKoerper, Is.True, $"Kestrel nimmt {rohziel} an: {statuszeile}");
        var zeilen = text[(kopfende + 4)..].Split('\n');
        return new Aufloesung(zeilen[0], zeilen[1]);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}

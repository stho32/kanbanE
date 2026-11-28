using System.Net;
using System.Net.Sockets;
using KanbanE.BL.Start;

namespace KanbanE.BL.IntegrationTests.Start;

[TestFixture]
[Category("I0002")]
public class PortprobeTests
{
    [TestCase("127.0.0.1")]
    [TestCase("0.0.0.0")]
    [TestCase("::")]
    [TestCase("localhost")]
    [TestCase("rechnername")]
    public void Wenn_ein_IPv4_Listener_den_Port_haelt_dann_weist_die_Vorprobe_die_passende_Bindung_ab(string adresse)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var konfiguration = new Konfiguration.Konfiguration("unbenutzt", adresse, port);

        var fehler = Assert.Throws<StartVerweigertException>(() => new Startvoraussetzungen(new Portprobe()).Pruefe(konfiguration));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.PortBelegt));
        Assert.That(fehler.Message, Is.EqualTo($"Port {port} auf {adresse} ist belegt."));
    }

    [Test]
    public void Wenn_der_Port_frei_ist_dann_gibt_die_Vorprobe_ihn_sofort_wieder_frei()
    {
        using var ersterListener = new TcpListener(IPAddress.Loopback, 0);
        ersterListener.Start();
        var port = ((IPEndPoint)ersterListener.LocalEndpoint).Port;
        ersterListener.Stop();
        var konfiguration = new Konfiguration.Konfiguration("unbenutzt", "127.0.0.1", port);

        new Startvoraussetzungen(new Portprobe()).Pruefe(konfiguration);

        using var zweiterListener = new TcpListener(IPAddress.Loopback, port);
        Assert.DoesNotThrow(zweiterListener.Start);
        using var klient = new TcpClient();
        klient.Connect(IPAddress.Loopback, port);
        Assert.That(zweiterListener.Pending(), Is.True);
    }
}

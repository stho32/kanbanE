using System.Net;
using System.Net.Sockets;
using KanbanE.BL.Start;

namespace KanbanE.BL.IntegrationTests.Start;

[TestFixture]
[Category("I0002")]
public class PortprobeTests
{
    [TestCase(true)]
    [TestCase(false)]
    [Platform("Linux")]
    public void Wenn_eine_Seite_zuerst_schliesst_dann_hat_der_Server_nur_beim_aktiven_Schliessen_einen_TimeWait_Rest(bool serverSchliesstZuerst)
    {
        var port = TcpVerbindungsrest.Erzeuge(serverSchliesstZuerst);

        Assert.That(TcpVerbindungsrest.HatTimeWait(port), Is.EqualTo(serverSchliesstZuerst), $"Lokaler Port {port}");
        Assert.That(TcpVerbindungsrest.HatListener(port), Is.False, $"Lokaler Port {port}");
    }

    [TestCase("127.0.0.1")]
    [TestCase("localhost")]
    [TestCase("0.0.0.0")]
    [TestCase("::")]
    [Platform("Linux")]
    public void Wenn_nur_TimeWait_am_Port_liegt_dann_bindet_die_Vorprobe_trotzdem(string adresse)
    {
        var port = TcpVerbindungsrest.Erzeuge(serverSchliesstZuerst: true);
        var vorprobe = new Startvoraussetzungen(new Portprobe());
        PruefeTimeWaitOhneListener(port);

        Assert.DoesNotThrow(() => vorprobe.Pruefe(adresse, port));

        PruefeTimeWaitOhneListener(port);
    }

    [Test]
    [Platform("Linux")]
    public void Wenn_zusaetzlich_zum_TimeWait_Rest_ein_Listener_lauscht_dann_verweigert_die_Vorprobe_den_Start()
    {
        const string adresse = "127.0.0.1";
        var port = TcpVerbindungsrest.Erzeuge(serverSchliesstZuerst: true);
        PruefeTimeWaitOhneListener(port);
        using var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
        Assert.That(TcpVerbindungsrest.HatTimeWait(port), Is.True, $"Lokaler Port {port}");
        Assert.That(TcpVerbindungsrest.HatListener(port), Is.True, $"Lokaler Port {port}");
        var vorprobe = new Startvoraussetzungen(new Portprobe());

        var fehler = Assert.Throws<StartVerweigertException>(() => vorprobe.Pruefe(adresse, port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.PortBelegt));
        Assert.That(fehler.Message, Is.EqualTo($"Port {port} auf {adresse} ist belegt."));
    }

    [Test]
    public void Wenn_ein_Listener_den_Port_haelt_dann_traegt_die_Startverweigerung_die_Vorprobendiagnose()
    {
        const string adresse = "127.0.0.1";
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var zweiterSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var bindefehler = Assert.Throws<SocketException>(() => zweiterSocket.Bind(listener.LocalEndpoint));
        var vorprobe = new Startvoraussetzungen(new Portprobe());

        var fehler = Assert.Throws<StartVerweigertException>(() => vorprobe.Pruefe(adresse, port));

        var erwartet = new Portbelegung(Portquelle.Vorprobe, SocketError.AddressAlreadyInUse, bindefehler.NativeErrorCode);
        Assert.That(fehler.Portdiagnose, Is.EqualTo(erwartet));
        Assert.That(fehler.Message, Is.EqualTo($"Port {port} auf {adresse} ist belegt."));
    }

    [TestCase("127.0.0.1")]
    [TestCase("0.0.0.0")]
    [TestCase("::")]
    [TestCase("localhost")]
    public void Wenn_ein_IPv4_Listener_den_Port_haelt_dann_weist_die_Vorprobe_die_passende_Bindung_ab(string adresse)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var fehler = Assert.Throws<StartVerweigertException>(() => new Startvoraussetzungen(new Portprobe()).Pruefe(adresse, port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.PortBelegt));
        Assert.That(fehler.Message, Is.EqualTo($"Port {port} auf {adresse} ist belegt."));
    }

    [Test]
    public void Wenn_ein_IPv4_Listener_den_Port_haelt_dann_weist_die_Vorprobe_auch_den_eigenen_Rechnernamen_ab()
    {
        var rechnername = Dns.GetHostName();
        var istAufloesbar = Dns.GetHostAddresses(rechnername).Length > 0;
        Assume.That(istAufloesbar, "Der Rechnername ist auf diesem Rechner nicht auflösbar.");
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var fehler = Assert.Throws<StartVerweigertException>(() => new Startvoraussetzungen(new Portprobe()).Pruefe(rechnername, port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.PortBelegt));
    }

    [Test]
    public void Wenn_der_Port_frei_ist_dann_gibt_die_Vorprobe_ihn_sofort_wieder_frei()
    {
        using var ersterListener = new TcpListener(IPAddress.Loopback, 0);
        ersterListener.Start();
        var port = ((IPEndPoint)ersterListener.LocalEndpoint).Port;
        ersterListener.Stop();

        new Startvoraussetzungen(new Portprobe()).Pruefe("127.0.0.1", port);

        using var zweiterListener = new TcpListener(IPAddress.Loopback, port);
        Assert.DoesNotThrow(zweiterListener.Start);
        using var klient = new TcpClient();
        klient.Connect(IPAddress.Loopback, port);
        Assert.That(zweiterListener.Pending(), Is.True);
    }

    private static void PruefeTimeWaitOhneListener(int port)
    {
        Assert.That(TcpVerbindungsrest.HatTimeWait(port), Is.True, $"Lokaler Port {port}");
        Assert.That(TcpVerbindungsrest.HatListener(port), Is.False, $"Lokaler Port {port}");
    }
}

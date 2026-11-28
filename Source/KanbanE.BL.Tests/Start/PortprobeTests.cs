using System.Net;
using System.Net.Sockets;
using KanbanE.BL.Start;

namespace KanbanE.BL.Tests.Start;

[TestFixture]
[Category("I0002")]
public class PortprobeTests
{
    private const int Port = 47001;

    [TestCase(SocketError.AddressNotAvailable)]
    [TestCase(SocketError.AddressFamilyNotSupported)]
    public void Wenn_localhost_gebunden_wird_und_IPv6_Loopback_nicht_bindbar_ist_dann_genuegt_IPv4(SocketError ipv6Fehler)
    {
        var bindung = new GestellteBindung().Scheitert(IPAddress.IPv6Loopback, ipv6Fehler);

        Assert.DoesNotThrow(() => bindung.Probe().Pruefe("localhost", Port));

        Assert.That(bindung.Versuche, Is.EqualTo(new[] { IPAddress.Loopback, IPAddress.IPv6Loopback }));
    }

    [Test]
    public void Wenn_localhost_gebunden_wird_und_IPv4_Loopback_nicht_bindbar_ist_dann_genuegt_IPv6()
    {
        var bindung = new GestellteBindung().Scheitert(IPAddress.Loopback, SocketError.AddressNotAvailable);

        Assert.DoesNotThrow(() => bindung.Probe().Pruefe("localhost", Port));
    }

    [TestCase("IPv4")]
    [TestCase("IPv6")]
    public void Wenn_eine_Familie_von_localhost_belegt_ist_dann_ist_der_Port_belegt(string belegteFamilie)
    {
        var belegt = belegteFamilie == "IPv4" ? IPAddress.Loopback : IPAddress.IPv6Loopback;
        var bindung = new GestellteBindung().Scheitert(belegt, SocketError.AddressAlreadyInUse);

        var fehler = Assert.Throws<StartVerweigertException>(() => bindung.Probe().Pruefe("localhost", Port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.PortBelegt));
        Assert.That(fehler.Message, Is.EqualTo($"Port {Port} auf localhost ist belegt."));
    }

    [Test]
    public void Wenn_keine_Familie_von_localhost_bindbar_ist_dann_nennt_die_Verweigerung_beide_Ursachen()
    {
        var bindung = new GestellteBindung()
            .Scheitert(IPAddress.Loopback, SocketError.AddressNotAvailable)
            .Scheitert(IPAddress.IPv6Loopback, SocketError.AddressFamilyNotSupported);

        var fehler = Assert.Throws<StartVerweigertException>(() => bindung.Probe().Pruefe("localhost", Port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.StartWith($"Konfiguration: Adresse localhost Port {Port} nicht bindbar: "));
        Assert.That(fehler.Message, Does.Contain("nicht auf diesem Rechner vorhanden"));
        Assert.That(fehler.Message, Does.Contain("Adressfamilie nicht unterstützt"));
    }

    [Test]
    public void Wenn_eine_Adresse_dem_Rechner_fehlt_dann_ist_die_Verweigerung_eine_Konfigurationsursache()
    {
        var bindung = new GestellteBindung().Scheitert(IPAddress.Parse("10.255.255.1"), SocketError.AddressNotAvailable);

        var fehler = Assert.Throws<StartVerweigertException>(() => bindung.Probe().Pruefe("10.255.255.1", Port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Is.EqualTo($"Konfiguration: Adresse 10.255.255.1 Port {Port} nicht bindbar: Adresse nicht auf diesem Rechner vorhanden."));
    }

    [Test]
    public void Wenn_ein_privilegierter_Port_dem_Benutzer_verwehrt_ist_dann_nennt_die_Verweigerung_den_Zugriff()
    {
        var bindung = new GestellteBindung().Scheitert(IPAddress.Loopback, SocketError.AccessDenied);

        var fehler = Assert.Throws<StartVerweigertException>(() => bindung.Probe().Pruefe("127.0.0.1", 443));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Is.EqualTo("Konfiguration: Adresse 127.0.0.1 Port 443 nicht bindbar: Zugriff verweigert (privilegierter Port?)."));
    }

    [Test]
    public void Wenn_der_Bindefehler_unbekannt_ist_dann_nennt_die_Verweigerung_den_Fehlercode_des_Betriebssystems()
    {
        var bindung = new GestellteBindung().Scheitert(IPAddress.Loopback, SocketError.NetworkDown);

        var fehler = Assert.Throws<StartVerweigertException>(() => bindung.Probe().Pruefe("127.0.0.1", Port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.EndWith("nicht bindbar: NetworkDown."));
    }

    [Test]
    public void Wenn_ein_Rechnername_nicht_aufloesbar_ist_dann_wird_nicht_gebunden_und_die_Konfiguration_beanstandet()
    {
        var bindung = new GestellteBindung();

        var fehler = Assert.Throws<StartVerweigertException>(() => bindung.Probe(aufloesbar: false).Pruefe("kein-solcher-host.invalid", Port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Is.EqualTo("Konfiguration: Adresse kein-solcher-host.invalid ist nicht auflösbar."));
        Assert.That(bindung.Versuche, Is.Empty);
    }

    [Test]
    public void Wenn_ein_Rechnername_aufloesbar_ist_und_IPv6_nicht_bindbar_dann_bindet_die_Vorprobe_IPv4_beliebig()
    {
        var bindung = new GestellteBindung().Scheitert(IPAddress.IPv6Any, SocketError.AddressNotAvailable);

        Assert.DoesNotThrow(() => bindung.Probe().Pruefe("rechnername", Port));

        Assert.That(bindung.Versuche, Is.EqualTo(new[] { IPAddress.IPv6Any, IPAddress.Any }));
    }

    [Test]
    public void Wenn_ein_Rechnername_aufloesbar_ist_und_der_Port_belegt_ist_dann_ist_der_Port_belegt()
    {
        var bindung = new GestellteBindung().Scheitert(IPAddress.IPv6Any, SocketError.AddressAlreadyInUse);

        var fehler = Assert.Throws<StartVerweigertException>(() => bindung.Probe().Pruefe("rechnername", Port));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.PortBelegt));
    }

    private sealed class GestellteBindung
    {
        private readonly Dictionary<IPAddress, SocketError> _fehler = [];

        public List<IPAddress> Versuche { get; } = [];

        public GestellteBindung Scheitert(IPAddress adresse, SocketError fehler)
        {
            _fehler[adresse] = fehler;
            return this;
        }

        public Portprobe Probe(bool aufloesbar = true)
        {
            return new Portprobe(Binde, _ => aufloesbar);
        }

        private void Binde(IPAddress adresse, int port)
        {
            Versuche.Add(adresse);
            if (_fehler.TryGetValue(adresse, out var fehler))
            {
                throw new SocketException((int)fehler);
            }
        }
    }
}

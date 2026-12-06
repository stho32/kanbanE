using System.Net.Sockets;
using KanbanE.BL.Start;

namespace KanbanE.BL.Tests.Start;

[TestFixture]
[Category("I0230")]
public class PortbelegungTests
{
    [Test]
    public void Wenn_die_Ausnahme_ein_Socketfehler_ist_dann_wird_die_native_Nummer_uebernommen()
    {
        var fehler = new SocketException((int)SocketError.AddressAlreadyInUse);

        var belegung = Portbelegung.Aus(Portquelle.Vorprobe, fehler);

        Assert.That(belegung.Socketfehler, Is.EqualTo(SocketError.AddressAlreadyInUse));
        Assert.That(belegung.Fehlernummer, Is.EqualTo(fehler.NativeErrorCode));
    }

    [TestCase(SocketError.AddressAlreadyInUse)]
    [TestCase(SocketError.AccessDenied)]
    public void Wenn_der_Socketfehler_verschachtelt_ist_dann_wird_seine_native_Nummer_gefunden(SocketError socketfehler)
    {
        var socketAusnahme = new SocketException((int)socketfehler);
        var ursache = new InvalidOperationException("Bindung fehlgeschlagen", socketAusnahme);
        var fehler = new IOException("Webserver konnte nicht binden", ursache);

        var belegung = Portbelegung.Aus(Portquelle.Kestrel, fehler);

        Assert.That(belegung.Socketfehler, Is.EqualTo(socketfehler));
        Assert.That(belegung.Fehlernummer, Is.EqualTo(socketAusnahme.NativeErrorCode));
    }

    [Test]
    public void Wenn_die_Kette_keinen_Socketfehler_hat_dann_bleiben_Name_und_Nummer_aus()
    {
        var ursache = new InvalidOperationException("Bindung fehlgeschlagen");
        var fehler = new IOException("Webserver konnte nicht binden", ursache);

        var belegung = Portbelegung.Aus(Portquelle.Kestrel, fehler);

        Assert.That(belegung.Quelle, Is.EqualTo(Portquelle.Kestrel));
        Assert.That(belegung.Socketfehler, Is.Null);
        Assert.That(belegung.Fehlernummer, Is.Null);
    }
}

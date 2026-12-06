using System.Net.Sockets;
using KanbanE.BL.Start;

namespace KanbanE.BL.Tests.Start;

[TestFixture]
[Category("I0002")]
public class StartausgangTests
{
    [Test]
    public void Wenn_Kestrel_nicht_binden_kann_dann_reicht_der_Startausgang_die_Portdiagnose_durch()
    {
        var socketAusnahme = new SocketException((int)SocketError.AddressAlreadyInUse);
        var bindefehler = new InvalidOperationException("Bindung fehlgeschlagen", socketAusnahme);
        var ursache = new IOException("Webserver konnte nicht binden", bindefehler);
        var verweigerung = StartVerweigertException.PortBelegt("127.0.0.1", 51234, Portquelle.Kestrel, ursache);

        var ausgang = Startausgang.Abbilden(verweigerung);

        var erwartet = new Portbelegung(Portquelle.Kestrel, SocketError.AddressAlreadyInUse, socketAusnahme.NativeErrorCode);
        Assert.That(ausgang.Code, Is.EqualTo(Startcode.PortBelegt));
        Assert.That(ausgang.Zeile, Is.EqualTo("kanbanE: Start verweigert (4): Port 51234 auf 127.0.0.1 ist belegt."));
        Assert.That(ausgang.Ursache, Is.EqualTo("Port 51234 auf 127.0.0.1 ist belegt."));
        Assert.That(ausgang.Portdiagnose, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_Kestrel_keine_SocketException_liefert_dann_bleibt_die_Quelle_ohne_Socketdiagnose()
    {
        var bindefehler = new InvalidOperationException("Bindung fehlgeschlagen");
        var ursache = new IOException("Webserver konnte nicht binden", bindefehler);
        var verweigerung = StartVerweigertException.PortBelegt("127.0.0.1", 51234, Portquelle.Kestrel, ursache);

        var ausgang = Startausgang.Abbilden(verweigerung);

        Assert.That(ausgang.Portdiagnose, Is.EqualTo(new Portbelegung(Portquelle.Kestrel, null, null)));
    }

    [TestCase(Startcode.Konfiguration, 2)]
    [TestCase(Startcode.Migration, 3)]
    [TestCase(Startcode.PortBelegt, 4)]
    [TestCase(Startcode.DatenbankNichtErreichbar, 5)]
    public void Wenn_ein_Startfehler_bekannt_ist_dann_werden_Code_und_erste_Zeile_ausgegeben(Startcode startcode, int code)
    {
        var fehler = new StartVerweigertException(startcode, "Konkrete Ursache\r\nNicht für die Konsole");

        var ausgang = Startausgang.Abbilden(fehler);

        Assert.That((int)ausgang.Code, Is.EqualTo(code));
        Assert.That(ausgang.Zeile, Is.EqualTo($"kanbanE: Start verweigert ({code}): Konkrete Ursache"));
    }

    [Test]
    public void Wenn_der_Startfehler_unbekannt_ist_dann_liefert_die_Abbildung_Code_eins_ohne_Ausnahmedetails()
    {
        var fehler = Assert.Throws<InvalidOperationException>(
            () => throw new InvalidOperationException("Roher Fehler mit Passwort\nWeitere Zeile"));

        var ausgang = Startausgang.Abbilden(fehler);

        Assert.That((int)ausgang.Code, Is.EqualTo(1));
        Assert.That(ausgang.Zeile, Does.Match(@"\AkanbanE: Start verweigert \(1\): [^\r\n]+\z"));
        Assert.That(ausgang.Zeile, Does.Not.Contain("Passwort"));
        Assert.That(ausgang.Zeile, Does.Not.Contain(nameof(InvalidOperationException)));
    }

    [Test]
    public void Wenn_der_Startfehler_unbekannt_ist_dann_nennt_die_Ursache_fuers_Protokoll_Ausnahmetyp_und_Grund()
    {
        var fehler = new InvalidOperationException("Probe-Ursache-7\n   at Irgendwo.Stapelspur()");

        var ausgang = Startausgang.Abbilden(fehler);

        Assert.That(ausgang.Ursache, Is.EqualTo("InvalidOperationException: Probe-Ursache-7"));
        Assert.That(ausgang.Zeile, Does.Not.Contain("Probe-Ursache-7"));
        Assert.That(ausgang.Zeile, Does.Not.Contain("\n"));
    }

    [Test]
    public void Wenn_der_unbekannte_Startfehler_ein_Geheimnis_enthaelt_dann_steht_es_nicht_in_der_Ursache()
    {
        const string verbindung = "Server=db,1433;User Id=u;Password=Geheim-77";
        var fehler = new InvalidOperationException($"Verbindung {verbindung} ist Geheim-77 gescheitert");

        var ausgang = Startausgang.Abbilden(fehler, [verbindung, "Geheim-77"]);

        Assert.That(ausgang.Ursache, Is.EqualTo("InvalidOperationException: Verbindung [geschützt] ist [geschützt] gescheitert"));
    }

    [Test]
    public void Wenn_der_unbekannte_Startfehler_keine_Meldung_hat_dann_nennt_die_Ursache_nur_den_Ausnahmetyp()
    {
        var ausgang = Startausgang.Abbilden(new InvalidOperationException(""));

        Assert.That(ausgang.Ursache, Is.EqualTo("InvalidOperationException: Keine weitere Ursache verfügbar."));
    }

    [TestCase(Startcode.Konfiguration)]
    [TestCase(Startcode.Migration)]
    [TestCase(Startcode.PortBelegt)]
    [TestCase(Startcode.DatenbankNichtErreichbar)]
    public void Wenn_ein_Startfehler_bekannt_ist_dann_ist_die_Ursache_fuers_Protokoll_der_bereinigte_Grund(Startcode startcode)
    {
        var ausgang = Startausgang.Abbilden(new StartVerweigertException(startcode, "Konkrete Ursache\r\nNicht fürs Protokoll"));

        Assert.That(ausgang.Ursache, Is.EqualTo("Konkrete Ursache"));
    }
}

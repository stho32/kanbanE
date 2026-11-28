using KanbanE.BL.Konfiguration;
using KanbanE.BL.Start;
using Microsoft.Extensions.Configuration;

namespace KanbanE.BL.Tests.Konfiguration;

[TestFixture]
public class KonfigurationLeserTests
{
    [Test]
    public void Wenn_alle_schluessel_gesetzt_sind_dann_liefert_der_leser_sie_unveraendert()
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("adresse", "10.0.0.5"), ("port", "8080"));

        var konfiguration = new KonfigurationLeser().Lies(quelle);

        Assert.That(konfiguration, Is.EqualTo(new BL.Konfiguration.Konfiguration("Server=x", "10.0.0.5", 8080)));
    }

    [Test]
    public void Wenn_die_adresse_fehlt_dann_gilt_die_loopback_adresse()
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("port", "8080"));

        var konfiguration = new KonfigurationLeser().Lies(quelle);

        Assert.That(konfiguration.Adresse, Is.EqualTo("127.0.0.1"));
    }

    [TestCase("datenbank", "der Schlüssel datenbank fehlt")]
    [TestCase("port", "der Schlüssel port fehlt")]
    public void Wenn_ein_pflichtschluessel_fehlt_dann_nennt_der_fehler_den_schluessel(string fehlend, string erwartet)
    {
        var eintraege = new Dictionary<string, string> { ["datenbank"] = "Server=x", ["port"] = "8080" };
        eintraege.Remove(fehlend);

        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(Quelle(eintraege.Select(e => (e.Key, e.Value)).ToArray())));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain(erwartet));
    }

    [TestCase("abc")]
    [TestCase("0")]
    [TestCase("65536")]
    [TestCase("70000")]
    public void Wenn_der_port_keine_zahl_von_1_bis_65535_ist_dann_nennt_der_fehler_schluessel_und_bereich(string port)
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("port", port));

        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(quelle));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("der Schlüssel port").And.Contain("zwischen 1 und 65535"));
        Assert.That(fehler.Message, Does.Not.Contain($"Port {port}"));
    }

    private static IConfiguration Quelle(params (string Schluessel, string Wert)[] eintraege)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(eintraege.Select(e => new KeyValuePair<string, string?>(e.Schluessel, e.Wert)))
            .Build();
    }
}

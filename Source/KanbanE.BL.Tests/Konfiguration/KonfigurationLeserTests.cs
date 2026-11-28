using KanbanE.BL.Konfiguration;
using KanbanE.BL.Start;
using Microsoft.Extensions.Configuration;

namespace KanbanE.BL.Tests.Konfiguration;

[TestFixture]
public class KonfigurationLeserTests
{
    private static readonly string KonfigurationsOrdner = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "kanbanE-konfig"));
    private static readonly string Konfigurationspfad = Path.Combine(KonfigurationsOrdner, "kanbanE.json");

    [Test]
    public void Wenn_alle_schluessel_gesetzt_sind_dann_liefert_der_leser_sie_unveraendert()
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("adresse", "10.0.0.5"), ("port", "8080"));

        var konfiguration = new KonfigurationLeser().Lies(quelle, Konfigurationspfad);

        var erwartet = new BL.Konfiguration.Konfiguration("Server=x", "10.0.0.5", 8080, new Protokolleinstellungen(Path.Combine(KonfigurationsOrdner, "log"), Protokollstufe.Information));

        Assert.That(konfiguration, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_die_adresse_fehlt_dann_gilt_die_loopback_adresse()
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("port", "8080"));

        var konfiguration = new KonfigurationLeser().Lies(quelle, Konfigurationspfad);

        Assert.That(konfiguration.Adresse, Is.EqualTo("127.0.0.1"));
    }

    [TestCase("datenbank", "der Schlüssel datenbank fehlt")]
    [TestCase("port", "der Schlüssel port fehlt")]
    public void Wenn_ein_pflichtschluessel_fehlt_dann_nennt_der_fehler_den_schluessel(string fehlend, string erwartet)
    {
        var eintraege = new Dictionary<string, string> { ["datenbank"] = "Server=x", ["port"] = "8080" };
        eintraege.Remove(fehlend);

        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(Quelle(eintraege.Select(e => (e.Key, e.Value)).ToArray()), Konfigurationspfad));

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

        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(quelle, Konfigurationspfad));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("der Schlüssel port").And.Contain("zwischen 1 und 65535"));
        Assert.That(fehler.Message, Does.Not.Contain($"Port {port}"));
    }

    [Test]
    public void Wenn_log_ordner_und_log_stufe_fehlen_dann_gilt_log_neben_der_konfigurationsdatei_und_information()
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("port", "8080"));

        var protokoll = new KonfigurationLeser().Lies(quelle, Konfigurationspfad).Protokoll;

        Assert.That(protokoll.Ordner, Is.EqualTo(Path.Combine(KonfigurationsOrdner, "log")));
        Assert.That(protokoll.Stufe, Is.EqualTo(Protokollstufe.Information));
    }

    [Test]
    public void Wenn_log_ordner_absolut_ist_dann_gilt_er_unveraendert()
    {
        var absolut = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "woanders", "protokoll"));
        var quelle = Quelle(("datenbank", "Server=x"), ("port", "8080"), ("log-ordner", absolut));

        var protokoll = new KonfigurationLeser().Lies(quelle, Konfigurationspfad).Protokoll;

        Assert.That(protokoll.Ordner, Is.EqualTo(absolut));
    }

    [Test]
    public void Wenn_log_ordner_relativ_ist_dann_gilt_er_ab_der_konfigurationsdatei()
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("port", "8080"), ("log-ordner", "spuren/heute"));

        var protokoll = new KonfigurationLeser().Lies(quelle, Konfigurationspfad).Protokoll;

        Assert.That(protokoll.Ordner, Is.EqualTo(Path.Combine(KonfigurationsOrdner, "spuren", "heute")));
    }

    [TestCase("Debug", Protokollstufe.Debug)]
    [TestCase("Information", Protokollstufe.Information)]
    [TestCase("Warning", Protokollstufe.Warning)]
    [TestCase("Error", Protokollstufe.Error)]
    [TestCase("debug", Protokollstufe.Debug)]
    [TestCase("ERROR", Protokollstufe.Error)]
    public void Wenn_log_stufe_eine_der_vier_stufen_ist_dann_wird_sie_ohne_unterschied_der_schreibweise_gelesen(string text, Protokollstufe erwartet)
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("port", "8080"), ("log-stufe", text));

        var protokoll = new KonfigurationLeser().Lies(quelle, Konfigurationspfad).Protokoll;

        Assert.That(protokoll.Stufe, Is.EqualTo(erwartet));
    }

    [TestCase("Laut")]
    [TestCase("1")]
    [TestCase("Debug,Error")]
    [TestCase("Fatal")]
    public void Wenn_log_stufe_unbekannt_ist_dann_nennt_der_fehler_den_schluessel_und_die_erlaubten_stufen(string text)
    {
        var quelle = Quelle(("datenbank", "Server=x"), ("port", "8080"), ("log-stufe", text));

        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(quelle, Konfigurationspfad));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("der Schlüssel log-stufe").And.Contain("Debug").And.Contain("Information").And.Contain("Warning").And.Contain("Error"));
    }

    private static IConfiguration Quelle(params (string Schluessel, string Wert)[] eintraege)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(eintraege.Select(e => new KeyValuePair<string, string?>(e.Schluessel, e.Wert)))
            .Build();
    }
}

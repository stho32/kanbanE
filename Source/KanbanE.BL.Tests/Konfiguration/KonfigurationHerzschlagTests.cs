using KanbanE.BL.Konfiguration;
using KanbanE.BL.Start;
using Microsoft.Extensions.Configuration;

namespace KanbanE.BL.Tests.Konfiguration;

// R00107 K0c (B1060): der Herzschlag ist nur beim Start setzbar, in ganzen Sekunden von 1 bis 60, Standard 20.
[TestFixture]
public sealed class KonfigurationHerzschlagTests
{
    private static readonly string Konfigurationspfad = Path.Combine(Path.GetTempPath(), "kanbanE-konfig", "kanbanE.json");

    [Test]
    public void Wenn_der_Herzschlag_fehlt_dann_gilt_der_Standard_von_zwanzig_Sekunden()
    {
        var konfiguration = new KonfigurationLeser().Lies(Quelle(), Konfigurationspfad);

        Assert.That(konfiguration.HerzschlagInSekunden, Is.EqualTo(20));
    }

    [TestCase("1", 1)]
    [TestCase("30", 30)]
    [TestCase("60", 60)]
    public void Wenn_der_Herzschlag_in_der_Spanne_liegt_dann_wird_er_genommen(string wert, int erwartet)
    {
        var konfiguration = new KonfigurationLeser().Lies(Quelle(("herzschlag", wert)), Konfigurationspfad);

        Assert.That(konfiguration.HerzschlagInSekunden, Is.EqualTo(erwartet));
    }

    [TestCase("0")]
    [TestCase("-1")]
    [TestCase("61")]
    [TestCase("3600")]
    [TestCase("2147483")]
    [TestCase("2147483648")]
    [TestCase("1,5")]
    [TestCase("1.5")]
    [TestCase("abc")]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("1e3")]
    [TestCase("∞")]
    [TestCase("Infinity")]
    [TestCase("+5")]
    [TestCase(" 5")]
    public void Wenn_der_Herzschlag_ausserhalb_der_Spanne_oder_keine_ganze_Zahl_ist_dann_scheitert_der_Start_mit_Meldung(string wert)
    {
        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(Quelle(("herzschlag", wert)), Konfigurationspfad));

        Assert.That(fehler.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler.Message, Does.Contain("der Schlüssel herzschlag").And.Contain("zwischen 1 und 60"));
    }

    [Test]
    public void Wenn_der_Herzschlag_aus_Umgebung_und_Befehlszeile_kommt_dann_gilt_dieselbe_Spanne()
    {
        var umgebung = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["datenbank"] = "Server=x", ["port"] = "8080" })
            .AddInMemoryCollection(new Dictionary<string, string?> { ["HERZSCHLAG"] = "7" })
            .Build();
        var befehlszeile = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["datenbank"] = "Server=x", ["port"] = "8080" })
            .AddCommandLine(["--herzschlag=90"])
            .Build();

        Assert.That(new KonfigurationLeser().Lies(umgebung, Konfigurationspfad).HerzschlagInSekunden, Is.EqualTo(7));
        var fehler = Assert.Throws<StartVerweigertException>(() => new KonfigurationLeser().Lies(befehlszeile, Konfigurationspfad));
        Assert.That(fehler.Message, Does.Contain("herzschlag"));
    }

    private static IConfiguration Quelle(params (string Schluessel, string Wert)[] eintraege)
    {
        var alle = new List<(string Schluessel, string Wert)> { ("datenbank", "Server=x"), ("port", "8080") };
        alle.AddRange(eintraege);
        return new ConfigurationBuilder()
            .AddInMemoryCollection(alle.Select(e => new KeyValuePair<string, string?>(e.Schluessel, e.Wert)))
            .Build();
    }
}

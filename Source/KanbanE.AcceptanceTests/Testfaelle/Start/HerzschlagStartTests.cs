using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Start;

// R00107 K0c (B1060): der Herzschlag ist nur beim Start setzbar, aus Datei, Umgebung und Befehlszeile gleich, in ganzen Sekunden von 1 bis 60.
[TestFixture]
[Category("Akzeptanz")]
public sealed class HerzschlagStartTests
{
    [TestCase("datei", "0")]
    [TestCase("datei", "61")]
    [TestCase("datei", "abc")]
    [TestCase("umgebung", "61")]
    [TestCase("umgebung", "1,5")]
    [TestCase("umgebung", "")]
    [TestCase("befehlszeile", "0")]
    [TestCase("befehlszeile", "3600")]
    [TestCase("befehlszeile", "2147483648")]
    public async Task Wenn_der_Herzschlag_ausserhalb_der_Spanne_liegt_dann_scheitert_der_Start_mit_Exit_2_und_nennt_den_Schluessel(string quelle, string wert)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        IReadOnlyDictionary<string, string>? umgebung = null;
        IReadOnlyList<string>? argumente = null;
        if (quelle == "datei")
        {
            var schluessel = JsonNode.Parse(konfiguration.LiesDatei())!.AsObject();
            schluessel["herzschlag"] = wert;
            File.WriteAllText(konfiguration.Pfad, schluessel.ToJsonString());
        }
        else if (quelle == "umgebung")
        {
            umgebung = new Dictionary<string, string> { ["KANBANE_HERZSCHLAG"] = wert };
        }
        else
        {
            argumente = [$"--herzschlag={wert}"];
        }

        var fehler = Assert.CatchAsync<InvalidOperationException>(async () =>
        {
            await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, umgebung, argumente);
        });

        Assert.That(fehler!.Message, Does.Contain("Das Programm endete vor der Bereitschaft mit 2.").And.Contain("herzschlag"));
    }
}

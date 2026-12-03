using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Testumgebung;

[TestFixture]
public sealed class TestinstanzStartTests
{
    [TestCase(1)]
    [TestCase(2)]
    public async Task Wenn_ein_fremder_Listener_eigene_Startports_belegt_dann_antwortet_die_Instanz_auf_einem_neuen_Port(int kollisionen)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        using var fremdeListener = new FremdeListener();

        await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null,
            vorProgrammstart: kandidat => fremdeListener.BelegeBisZurAnzahl(kandidat, kollisionen));

        var auskunft = await instanz.RufeInstanzAsync();
        Assert.That(fremdeListener.VersuchtePorts, Has.Count.EqualTo(kollisionen + 1));
        Assert.That(fremdeListener.VersuchtePorts, Is.Unique);
        Assert.That(instanz.Port, Is.EqualTo(fremdeListener.VersuchtePorts[^1]).And.Not.EqualTo(port));
        Assert.That(auskunft.Adresse, Is.EqualTo($"https://127.0.0.1:{instanz.Port}"));
    }

    [Test]
    public async Task Wenn_alle_Startports_belegt_sind_dann_endet_der_Start_nach_drei_Versuchen_mit_allen_Portnummern()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        using var fremdeListener = new FremdeListener();

        var fehler = Assert.CatchAsync<InvalidOperationException>(async () =>
        {
            await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null,
                vorProgrammstart: kandidat => fremdeListener.BelegeBisZurAnzahl(kandidat, 3));
        });

        Assert.That(fremdeListener.VersuchtePorts, Has.Count.EqualTo(3));
        Assert.That(fremdeListener.VersuchtePorts, Is.Unique);
        Assert.That(fehler!.Message, Does.Contain("Das Programm endete vor der Bereitschaft mit 4."));
        Assert.That(fehler.Message, Does.Contain($"Versuchte Ports: {string.Join(", ", fremdeListener.VersuchtePorts)}."));
    }

    [Test]
    public async Task Wenn_der_belegte_Port_nicht_der_eigene_ist_dann_wird_Exit_4_nicht_wiederholt()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        using var belegung = Testport.Binde();
        belegung.Lausche();
        SetzeDateifeld(konfiguration, "port", belegung.Nummer);

        PruefeEinmaligenAbbruch(konfiguration, port, exitcode: 4, $"Port {belegung.Nummer} ");
    }

    [Test]
    public async Task Wenn_ein_Start_mit_einem_anderen_Exitcode_endet_dann_wird_er_nicht_wiederholt()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        SetzeDateifeld(konfiguration, "log-stufe", "keine-stufe");

        PruefeEinmaligenAbbruch(konfiguration, port, exitcode: 2, "log-stufe");
    }

    [Test]
    public async Task Wenn_ein_fest_vorgegebener_Port_belegt_ist_dann_bleibt_es_bei_Exit_4()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        using var belegung = Testport.Binde();
        belegung.Lausche();
        await using var konfiguration = Testkonfiguration.Schreibe(datenbank.Verbindungszeichenfolge, "127.0.0.1", belegung.Nummer);

        PruefeEinmaligenAbbruch(konfiguration, belegung.Nummer, exitcode: 4, $"Port {belegung.Nummer} ");
    }

    private static void SetzeDateifeld(Testkonfiguration konfiguration, string feld, JsonNode wert)
    {
        var schluessel = JsonNode.Parse(konfiguration.LiesDatei())!.AsObject();
        schluessel[feld] = wert;
        File.WriteAllText(konfiguration.Pfad, schluessel.ToJsonString());
    }

    private static void PruefeEinmaligenAbbruch(Testkonfiguration konfiguration, int port, int exitcode, string hinweis)
    {
        var versuchtePorts = new List<int>();
        var fehler = Assert.CatchAsync<InvalidOperationException>(async () =>
        {
            await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null, vorProgrammstart: versuchtePorts.Add);
        });

        Assert.That(versuchtePorts, Is.EqualTo(new[] { port }));
        Assert.That(fehler!.Message, Does.Contain($"Das Programm endete vor der Bereitschaft mit {exitcode}.").And.Contain(hinweis));
    }

    private sealed class FremdeListener : IDisposable
    {
        private readonly List<TcpListener> _belegungen = [];
        internal List<int> VersuchtePorts { get; } = [];

        public void BelegeBisZurAnzahl(int port, int kollisionen)
        {
            VersuchtePorts.Add(port);
            var sollPortBelegtWerden = _belegungen.Count < kollisionen;
            if (sollPortBelegtWerden)
            {
                var listener = new TcpListener(IPAddress.Loopback, port);
                _belegungen.Add(listener);
                listener.Start();
            }
        }

        public void Dispose()
        {
            foreach (var listener in _belegungen)
            {
                listener.Stop();
            }
        }
    }
}

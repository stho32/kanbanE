using KanbanE.AcceptanceTests.Testsprache.Start;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Start;

[TestFixture]
[Category("Akzeptanz")]
[Category("I0002")]
public class StartVerweigernTests
{
    [Test]
    [Category("erwartet rot")]
    public async Task Wenn_die_Vorprobe_den_Listener_findet_dann_nennt_das_Protokoll_Quelle_und_Fehlernummer()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        using var listener = Testport.Binde();
        listener.Lausche();
        var fehlernummer = listener.MissFehlernummerEinesZweitenBinds();

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, listener.Nummer);

        ausgang.DannMeldetDieVorprobeDenBelegtenPort(listener.Nummer, fehlernummer);
    }

    [Test]
    public async Task Wenn_der_Port_in_der_Konfiguration_fehlt_dann_fehlt_die_Portdiagnose_im_Protokoll()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, port: null);

        ausgang.DannFehltDiePortdiagnose();
    }

    [Test]
    public async Task Wenn_der_Webport_belegt_ist_dann_bleibt_die_Datenbank_leer()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var vorher = await StartfehlerDatenbank.ZaehleTabellenAsync(datenbank.Verbindungszeichenfolge);
        using var belegung = Testport.Binde();
        belegung.Lausche();
        var port = belegung.Nummer;

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, port);
        var nachher = await StartfehlerDatenbank.ZaehleTabellenAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(vorher, Is.Zero);
        Assert.That(nachher, Is.EqualTo(vorher));
        Assert.That(FreierPort.IstErreichbar(port), Is.True);
        ausgang.DannVerweigertKanbanEDenStart(4, $"Port {port} ");
        belegung.Dispose();
        await Startfehler.DannStartetKanbanEOhneFehler(datenbank.Verbindungszeichenfolge, port);
        Assert.That(await StartfehlerDatenbank.ZaehleJournalzeilenAsync(datenbank.Verbindungszeichenfolge), Is.Positive);
    }

    [Test]
    public async Task Wenn_die_ersten_Journaldaten_nicht_geschrieben_werden_koennen_dann_bleiben_Journal_und_Port_unberuehrt()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await StartfehlerDatenbank.LegeJournalOhneDauerMsAnAsync(datenbank.Verbindungszeichenfolge);
        var vorher = await StartfehlerDatenbank.ZaehleJournalzeilenAsync(datenbank.Verbindungszeichenfolge);
        using var portreservierung = FreierPort.Ermittle();
        var port = portreservierung.Nummer;

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, port);

        Assert.That(vorher, Is.Zero);
        Assert.That(await StartfehlerDatenbank.ZaehleJournalzeilenAsync(datenbank.Verbindungszeichenfolge), Is.EqualTo(vorher));
        Assert.That(FreierPort.IstErreichbar(port), Is.False);
        ausgang.DannVerweigertKanbanEDenStart(3, "Migration 0001_schemamigration.sql gescheitert: ");
    }

    [Test]
    public async Task Wenn_der_Datenbankserver_nicht_erreichbar_ist_dann_endet_der_Start_ohne_Geheimnisse()
    {
        using var serverport = Testport.Binde();
        const string passwort = "Marke-XY-42";
        var datenbank = Startfehler.UnerreichbareDatenbank(serverport, passwort);
        using var portreservierung = FreierPort.Ermittle();
        var port = portreservierung.Nummer;
        await using var konfiguration = Testkonfiguration.Schreibe(datenbank, "127.0.0.1", port);
        Assert.That(konfiguration.LiesDatei(), Does.Contain(passwort));

        var ausgang = await Startverweigerung.StarteAsync(konfiguration);

        ausgang.DannBleibtGeheim(passwort);
        ausgang.DannBleibtGeheim(datenbank);
        ausgang.DannVerweigertKanbanEDenStart(5, "Datenbank nicht erreichbar: ");
        Assert.That(FreierPort.IstErreichbar(port), Is.False);
    }

    [TestCase(null)]
    [TestCase(70000)]
    public async Task Wenn_der_Port_fehlt_oder_ungueltig_ist_dann_nennt_die_Startverweigerung_den_Schluessel(int? port)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, port);

        ausgang.DannVerweigertKanbanEDenStart(2, "Konfiguration: ", "port");
        Assert.That(await StartfehlerDatenbank.ZaehleTabellenAsync(datenbank.Verbindungszeichenfolge), Is.Zero);
    }

    [Test]
    public async Task Wenn_der_Port_privilegiert_ist_dann_nennt_die_Startverweigerung_den_Zugriff_ohne_Datenbankkontakt()
    {
        const int privilegierterPort = 443;
        Assume.That(KannBinden(privilegierterPort), Is.False, "Dieser Benutzer darf Port 443 binden.");
        await using var datenbank = await Testdatenbank.AnlegenAsync();

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, privilegierterPort);

        ausgang.DannVerweigertKanbanEDenStart(2, "Konfiguration: Adresse 127.0.0.1 Port 443 nicht bindbar: ", "Zugriff verweigert");
        Assert.That(await StartfehlerDatenbank.ZaehleTabellenAsync(datenbank.Verbindungszeichenfolge), Is.Zero);
    }

    [TestCase("192.0.2.71", "Adresse nicht auf diesem Rechner vorhanden")]
    [TestCase("kein-solcher-host.invalid", "nicht auflösbar")]
    public async Task Wenn_die_Adresse_dem_Rechner_fehlt_dann_nennt_die_Startverweigerung_die_Adresse_ohne_Datenbankkontakt(string adresse, string hinweis)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        using var portreservierung = FreierPort.Ermittle();
        var port = portreservierung.Nummer;

        var ausgang = await Startfehler.WennKanbanEStartet(datenbank.Verbindungszeichenfolge, port, adresse);

        ausgang.DannVerweigertKanbanEDenStart(2, $"Konfiguration: Adresse {adresse} ", hinweis);
        Assert.That(await StartfehlerDatenbank.ZaehleTabellenAsync(datenbank.Verbindungszeichenfolge), Is.Zero);
    }

    private static bool KannBinden(int port)
    {
        try
        {
            using var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
            socket.Bind(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, port));
            return true;
        }
        catch (System.Net.Sockets.SocketException)
        {
            return false;
        }
    }
}

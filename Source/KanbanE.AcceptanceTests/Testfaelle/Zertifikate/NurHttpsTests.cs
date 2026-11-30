using System.Globalization;
using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Zertifikate;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Zertifikate;

[TestFixture]
[Category("Akzeptanz")]
public class NurHttpsTests
{
    [Test]
    public async Task Wenn_ein_client_nur_dem_stammzertifikat_vertraut_dann_besteht_tls_ueber_hostname_loopback_und_lan_adresse()
    {
        await using var nurHttps = await NurHttps.GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen();
        var rechner = nurHttps.DerTestrechner();
        var instanz = await nurHttps.WennKanbanEStartet();

        foreach (var host in new[] { rechner.Hostname, rechner.Loopback, rechner.ErsteLanAdresse, "::1" })
        {
            var versuch = await instanz.VersucheInstanzUeberAsync(host);

            Assert.That(versuch.PruefungBestanden, Is.True, $"{host}: {versuch.Grund}");
            Assert.That(versuch.Auskunft?.Adresse, Does.StartWith("https://"), host);
        }
    }

    [Test]
    [Category("Auslieferung")]
    public async Task Wenn_der_client_ohne_stammzertifikat_oder_ueber_einen_namen_ausserhalb_des_zertifikats_ruft_dann_scheitert_tls()
    {
        await using var nurHttps = await NurHttps.GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen();
        var rechner = nurHttps.DerTestrechner();
        var instanz = await nurHttps.WennKanbanEStartet();

        var ohneStammzertifikat = await instanz.VersucheInstanzOhneStammzertifikatUeberAsync(rechner.Hostname);
        var ueberLocalhost = await instanz.VersucheInstanzUeberAsync("localhost");
        var positivkontrolle = await instanz.VersucheInstanzUeberAsync(rechner.Hostname);

        Assert.That(ohneStammzertifikat.PruefungBestanden, Is.False);
        Assert.That(ohneStammzertifikat.Auskunft, Is.Null);
        Assert.That(ueberLocalhost.PruefungBestanden, Is.False);
        Assert.That(ueberLocalhost.Auskunft, Is.Null);
        Assert.That(positivkontrolle.PruefungBestanden, Is.True, positivkontrolle.Grund);
    }

    [Test]
    [Category("Browser")]
    public async Task Wenn_ein_browser_die_startseite_ueber_den_hostnamen_oeffnet_dann_erscheint_sie_ohne_zertifikatsfehler()
    {
        await using var nurHttps = await NurHttps.GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen();
        var rechner = nurHttps.DerTestrechner();
        var instanz = await nurHttps.WennKanbanEStartet();

        var startseite = await instanz.OeffneOberflaecheUeberAsync(rechner.Hostname);
        var ohneSchluesselPin = await instanz.OeffneOberflaecheOhneSchluesselPinUeberAsync(rechner.Hostname);

        Assert.That(startseite.Titel, Is.EqualTo("kanbanE"));
        Assert.That(startseite.AlleDateienVonDerInstanzMit200, Is.True, startseite.Befund);
        Assert.That(startseite.KonsoleOhneFehler, Is.True, startseite.Befund);
        Assert.That(ohneSchluesselPin, Does.Contain("ERR_CERT_AUTHORITY_INVALID"));
    }

    [Test]
    public async Task Wenn_ein_client_klartext_sendet_dann_empfaengt_er_null_bytes_und_der_prozess_lauscht_nur_auf_einem_port()
    {
        await using var nurHttps = await NurHttps.GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen();
        var instanz = await nurHttps.WennKanbanEStartet();

        var klartext = await instanz.SendeKlartextAsync("/api/instanz");
        var lauschendePorts = instanz.LauschendePorts();

        Assert.That(klartext.AnzahlBytes, Is.EqualTo(0));
        Assert.That(klartext.VerbindungGeschlossen, Is.True);
        Assert.That(lauschendePorts, Is.EqualTo(new[] { nurHttps.Port }));
    }

    [Test]
    public async Task Wenn_umgebungsvariablen_weitere_klartext_endpunkte_verlangen_dann_lauscht_der_prozess_trotzdem_nur_auf_einem_port()
    {
        await using var nurHttps = await NurHttps.GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen();
        using var urlsPort = FreierPort.Ermittle();
        using var httpPortsPort = FreierPort.Ermittle();
        using var kestrelPort = FreierPort.Ermittle();
        var portAusUrls = urlsPort.Nummer;
        var portAusHttpPorts = httpPortsPort.Nummer;
        var portAusKestrelAbschnitt = kestrelPort.Nummer;
        var umgebung = new Dictionary<string, string>
        {
            ["ASPNETCORE_URLS"] = $"http://127.0.0.1:{portAusUrls}",
            ["ASPNETCORE_PREFERHOSTINGURLS"] = "true",
            ["ASPNETCORE_HTTP_PORTS"] = portAusHttpPorts.ToString(CultureInfo.InvariantCulture),
            ["Kestrel__Endpoints__Klartext__Url"] = $"http://127.0.0.1:{portAusKestrelAbschnitt}"
        };

        var instanz = await nurHttps.WennKanbanEMitUmgebungStartet(umgebung);
        var lauschendePorts = instanz.LauschendePorts();

        Assert.That(lauschendePorts, Is.EqualTo(new[] { nurHttps.Port }));
        Assert.That(FreierPort.IstErreichbar(portAusUrls), Is.False);
        Assert.That(FreierPort.IstErreichbar(portAusKestrelAbschnitt), Is.False);
    }

    [Test]
    public async Task Wenn_ausgabe_und_antworten_angesehen_werden_dann_enthaelt_keine_den_schluessel_der_zertifizierungsstelle()
    {
        await using var nurHttps = await NurHttps.GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen();
        var instanz = await nurHttps.WennKanbanEStartet();

        var antworten = new[]
        {
            await instanz.RufeAsync("/api/instanz"),
            await instanz.RufeAsync("/"),
            await instanz.RufeAsync("/api/gibt-es-nicht"),
            await instanz.RufeAsync("/zertifikate/ca.key")
        };
        var startzeile = await instanz.WarteAufStartzeileFuerAlleSchnittstellenAsync();
        var gesehen = new StringBuilder();
        gesehen.AppendJoin('\n', instanz.Konsolenausgabe());
        gesehen.AppendJoin('\n', antworten.Select(antwort => antwort.Inhalt));
        var gesehenerText = gesehen.ToString();
        var schluesselzeilen = nurHttps.SchluesselzeilenAus("ca.key");
        var caKeyText = Encoding.ASCII.GetString(nurHttps.LiesZertifikatsdatei("ca.key"));

        Assert.That(caKeyText, Does.Contain("PRIVATE KEY"));
        Assert.That(schluesselzeilen, Is.Not.Empty);
        Assert.That(caKeyText, Does.Contain(schluesselzeilen[0]));
        Assert.That(gesehenerText, Does.Not.Contain("PRIVATE KEY"));
        foreach (var zeile in schluesselzeilen)
        {
            Assert.That(gesehenerText, Does.Not.Contain(zeile));
        }

        Assert.That(antworten[3].Status, Is.EqualTo(404));
        Assert.That(startzeile.Text("adresse"), Is.EqualTo($"https://[::]:{nurHttps.Port}"));
    }

    [Test]
    public async Task Wenn_kanbane_mit_unveraenderten_adressen_erneut_startet_dann_bleiben_die_zertifikatsdateien_byte_gleich()
    {
        await using var nurHttps = await NurHttps.GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen();
        var rechner = nurHttps.DerTestrechner();
        await nurHttps.WennKanbanEStartet();
        string[] dateinamen = ["ca.key", "ca.pem", "server.key", "server.pem"];
        var vorher = dateinamen.Select(nurHttps.LiesZertifikatsdatei).ToList();

        await nurHttps.BeendeKanbanEAsync();
        var instanz = await nurHttps.WennKanbanEStartet();
        var nachher = dateinamen.Select(nurHttps.LiesZertifikatsdatei).ToList();
        var versuch = await instanz.VersucheInstanzUeberAsync(rechner.Hostname);

        Assert.That(nurHttps.DateienImZertifikatsordner(), Is.EqualTo(dateinamen));
        for (var index = 0; index < dateinamen.Length; index++)
        {
            Assert.That(nachher[index], Is.EqualTo(vorher[index]), dateinamen[index]);
        }

        Assert.That(versuch.PruefungBestanden, Is.True, versuch.Grund);
    }

    [Test]
    public async Task Wenn_der_zertifikatsordner_nicht_beschreibbar_ist_dann_endet_der_start_mit_exit_code_2_ohne_port()
    {
        await using var nurHttps = NurHttps.GegebenEinNichtBeschreibbarerZertifikatsordner();

        var abbruch = await nurHttps.WennKanbanEStartetUndAbbricht();

        PruefeStartabbruch(abbruch, nurHttps.Zertifikatsordner);
    }

    [Test]
    public async Task Wenn_das_stammzertifikat_ohne_schluessel_liegt_dann_endet_der_start_mit_exit_code_2_ohne_port()
    {
        await using var nurHttps = NurHttps.GegebenEinZertifikatsordnerMitStammzertifikatOhneSchluessel();

        var abbruch = await nurHttps.WennKanbanEStartetUndAbbricht();

        PruefeStartabbruch(abbruch, nurHttps.Zertifikatsordner);
        Assert.That(abbruch.Fehlerzeilen, Has.Some.Contains("ca.key"));
    }

    private static void PruefeStartabbruch(Startabbruch abbruch, string zertifikatsordner)
    {
        var befund = string.Join(" | ", abbruch.Fehlerzeilen);
        Assert.That(abbruch.ExitCode, Is.EqualTo(2), befund);
        Assert.That(abbruch.Fehlerzeilen, Has.Exactly(1).Contains(zertifikatsordner), befund);
        Assert.That(abbruch.PortNahmVerbindungAn, Is.False);
        Assert.That(abbruch.DateienNachher, Is.EqualTo(abbruch.DateienVorher));
    }
}

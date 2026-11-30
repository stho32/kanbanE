using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.BL.Migrationen;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Testfaelle;

[TestFixture]
[Category("Akzeptanz")]
public class GeruestProgrammStartenTests
{
    [Test]
    [Category("Auslieferung")]
    public async Task Wenn_das_programm_auf_leerer_datenbank_startet_dann_stehen_alle_migrationen_vor_der_ersten_antwort_im_journal()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();

        var journal = await geruest.LiesJournalAsync();
        var erwartete = new MigrationenAusRessourcen().Lesen();

        Assert.That(journal.Anzahl, Is.EqualTo(erwartete.Anzahl));
        for (var index = 0; index < erwartete.Anzahl; index++)
        {
            Assert.That(journal[index].Name, Is.EqualTo(erwartete[index].Name));
            Assert.That(journal[index].Pruefsumme, Is.EqualTo(erwartete[index].Pruefsumme));
            Assert.That(journal[index].EingespieltAm, Is.LessThan(instanz.ErsteAntwortAm));
        }
    }

    [Test]
    public async Task Wenn_das_programm_erneut_startet_dann_bleibt_das_journal_mit_seinen_zeitpunkten_unveraendert()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        await geruest.WennDasProgrammStartet();
        var vorDemNeustart = await geruest.LiesJournalAsync();

        await geruest.BeendeDasProgrammAsync();
        await geruest.WennDasProgrammStartet();
        var nachDemNeustart = await geruest.LiesJournalAsync();

        Assert.That(nachDemNeustart.Anzahl, Is.EqualTo(vorDemNeustart.Anzahl));
        for (var index = 0; index < vorDemNeustart.Anzahl; index++)
        {
            Assert.That(nachDemNeustart[index], Is.EqualTo(vorDemNeustart[index]));
        }
    }

    [Test]
    public async Task Wenn_datei_umgebung_und_argument_den_port_nennen_dann_gewinnt_das_argument()
    {
        using var dateiport = FreierPort.Ermittle();
        var portAusDatei = dateiport.Nummer;
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEineKonfigurationsdateiMitPort(portAusDatei);
        using var umgebungsport = FreierPort.Ermittle();
        using var argumentport = FreierPort.Ermittle();
        var portAusUmgebung = umgebungsport.Nummer;
        var portAusArgument = argumentport.Nummer;

        var instanz = await geruest.WennDasProgrammMitUmgebungUndArgumentStartet(portAusUmgebung, portAusArgument);

        var auskunft = await instanz.RufeInstanzAsync();
        Assert.That(auskunft.Adresse, Is.EqualTo($"https://127.0.0.1:{portAusArgument}"));
        Assert.That(FreierPort.IstErreichbar(portAusDatei), Is.False);
        Assert.That(FreierPort.IstErreichbar(portAusUmgebung), Is.False);
    }

    [Test]
    public async Task Wenn_das_argument_fehlt_dann_gewinnt_die_umgebung_vor_der_datei()
    {
        using var dateiport = FreierPort.Ermittle();
        var portAusDatei = dateiport.Nummer;
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEineKonfigurationsdateiMitPort(portAusDatei);
        using var umgebungsport = FreierPort.Ermittle();
        var portAusUmgebung = umgebungsport.Nummer;

        var instanz = await geruest.WennDasProgrammMitUmgebungUndArgumentStartet(portAusUmgebung, null);

        var auskunft = await instanz.RufeInstanzAsync();
        Assert.That(auskunft.Adresse, Is.EqualTo($"https://127.0.0.1:{portAusUmgebung}"));
        Assert.That(FreierPort.IstErreichbar(portAusDatei), Is.False);
    }

    [Test]
    public async Task Wenn_die_konfiguration_relativ_angegeben_wird_dann_findet_das_programm_sie()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammMitRelativerKonfigurationStartet();

        var auskunft = await instanz.RufeInstanzAsync();

        Assert.That(auskunft.Adresse, Is.EqualTo(instanz.Adresse));
    }

    [Test]
    public async Task Wenn_die_instanz_gerufen_wird_dann_nennt_sie_adresse_und_version_wie_die_startzeile()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();

        var auskunft = await instanz.RufeInstanzAsync();
        var startzeile = await instanz.WarteAufStartzeileAsync();

        Assert.That(auskunft.Adresse, Is.EqualTo(instanz.Adresse));
        Assert.That(auskunft.Version, Is.EqualTo("0.1.0"));
        Assert.That(startzeile.Text("adresse"), Is.EqualTo(instanz.Adresse));
        Assert.That(startzeile.Text("version"), Is.EqualTo(auskunft.Version));
    }

    [TestCase("/api/gibt-es-nicht")]
    [TestCase("/api/gibtsnicht.js")]
    [Category("Auslieferung")]
    public async Task Wenn_nach_der_einrichtung_ein_unbekannter_api_pfad_gerufen_wird_dann_antwortet_er_404_ohne_startseite(string pfad)
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();
        var einrichtung = await instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/einrichtung/superadmin", "{\"passwort\":\"korrekt-pferd-42\"}", "application/json"));

        var sitzung = einrichtung.GesetzteCookies.Single().Split(';')[0];

        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: sitzung));

        Assert.That(einrichtung.Status, Is.EqualTo(200));
        Assert.That(antwort.Status, Is.EqualTo(404));
        Assert.That(antwort.Inhalt, Does.Not.Contain("<html"));
        Assert.That(antwort.Inhalt, Does.Not.Contain("kanbanE"));
    }

    [Test]
    public async Task Wenn_die_startseite_gerufen_wird_dann_kommen_seite_und_dateien_aus_dem_programm()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();

        var seite = await instanz.RufeAsync("/");
        var stil = await instanz.RufeAsync("/kd-tokens.css");

        Assert.That(seite.Status, Is.EqualTo(200));
        Assert.That(seite.Inhalt, Does.Contain("<title>kanbanE</title>"));
        Assert.That(stil.Status, Is.EqualTo(200));
        Assert.That(stil.Inhalt, Does.Contain("--kd-font"));
    }

    [Test]
    [Category("Browser")]
    public async Task Wenn_ein_browser_die_oberflaeche_oeffnet_dann_zeigt_sie_den_titel_in_ibm_plex_sans_ohne_fehler()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();

        var startseite = await instanz.OeffneOberflaecheAsync();

        Assert.That(startseite.Titel, Is.EqualTo("kanbanE"));
        Assert.That(startseite.Schrift, Does.Contain("IBM Plex Sans"));
        Assert.That(startseite.AlleDateienVonDerInstanzMit200, Is.True, startseite.Befund);
        Assert.That(startseite.KonsoleOhneFehler, Is.True, startseite.Befund);
    }

    [Test]
    [Category("Browser")]
    public async Task Wenn_eine_antwort_waehrend_der_aufzaehlung_eintrifft_dann_bleibt_die_auswertung_stabil()
    {
        const string startadresse = "https://antworten.test/";
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        await using var kontext = await browser.NewContextAsync();
        var seite = await kontext.NewPageAsync();
        await seite.RouteAsync(startadresse + "**", route => route.FulfillAsync(new RouteFulfillOptions
        {
            ContentType = "text/html",
            Body = "<link rel=\"icon\" href=\"data:,\">"
        }));
        var dateien = BrowserTreiber.BeobachteDateien(seite);
        await seite.GotoAsync(startadresse);
        using var aufzaehlung = dateien.Momentaufnahme().Select(datei => datei.Url).GetEnumerator();
        Assert.That(aufzaehlung.MoveNext(), Is.True);
        Assert.That(aufzaehlung.Current, Is.EqualTo(startadresse));

        const string spaeteAdresse = startadresse + "spaet";
        await seite.RunAndWaitForResponseAsync(
            () => seite.EvaluateAsync("adresse => fetch(adresse).then(() => true)", spaeteAdresse),
            spaeteAdresse);

        Assert.That(dateien.Momentaufnahme().Select(datei => datei.Url), Is.EqualTo(new[] { startadresse, spaeteAdresse }));
        Assert.That(aufzaehlung.MoveNext(), Is.False);
    }

    [Test]
    public async Task Wenn_das_programm_laeuft_dann_startet_es_keinen_kindprozess_und_nennt_adresse_und_port()
    {
        await using var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        var instanz = await geruest.WennDasProgrammStartet();

        Assert.That(Prozessliste.Elternprozess(instanz.ProzessId), Is.EqualTo(Environment.ProcessId));
        Assert.That(Prozessliste.Kindprozesse(instanz.ProzessId), Is.Empty);

        var startzeile = await instanz.WarteAufStartzeileAsync();
        Assert.That(startzeile.Text("adresse"), Is.EqualTo(instanz.Adresse));
    }
}

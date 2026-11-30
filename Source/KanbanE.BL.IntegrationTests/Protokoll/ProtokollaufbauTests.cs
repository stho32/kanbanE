using System.Globalization;
using System.Text.Json;
using KanbanE.BL.Konfiguration;
using KanbanE.BL.Protokoll;
using KanbanE.BL.Start;
using Serilog.Context;
using Serilog.Debugging;

namespace KanbanE.BL.IntegrationTests.Protokoll;

[TestFixture]
[NonParallelizable] // Konsole und SelfLog werden für den ganzen Testprozess umgeleitet.
public class ProtokollaufbauTests
{
    private DirectoryInfo _wurzel = null!;
    private TextWriter _urspruenglicheKonsole = null!;
    private StringWriter _konsole = null!;

    [SetUp]
    public void LegeWurzelAnUndFangeDieKonsoleAb()
    {
        _wurzel = Directory.CreateTempSubdirectory("kanbanE-Protokollaufbau-");
        _urspruenglicheKonsole = Console.Out;
        _konsole = new StringWriter(CultureInfo.InvariantCulture);
        Console.SetOut(_konsole);
    }

    [TearDown]
    public void GibDieKonsoleFreiUndRaeumeAuf()
    {
        Console.SetOut(_urspruenglicheKonsole);
        _konsole.Dispose();
        _wurzel.Delete(recursive: true);
    }

    [Test]
    public void Wenn_die_stufe_information_ist_dann_stehen_information_zeilen_in_konsole_und_datei_gleich_und_keine_debug_zeile()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Protokollordner.Sicherstellen(ordner);

        using (var logger = Protokollaufbau.Baue(new Protokolleinstellungen(ordner, Protokollstufe.Information)))
        {
            logger.Debug("anfrage.beantwortet status={Status}", 200);
            logger.Information("start.bereit port={Port}", 51234);
        }

        var inDerKonsole = Zeilen(_konsole.ToString());
        var inDerDatei = Zeilen(File.ReadAllText(DateiVonHeute(ordner)));
        Assert.That(inDerKonsole, Has.Length.EqualTo(1));
        Assert.That(inDerDatei, Is.EqualTo(inDerKonsole));
        Assert.That(Lies(inDerKonsole[0]).GetProperty("ereignis").GetString(), Is.EqualTo("start.bereit"));
        Assert.That(_konsole.ToString() + File.ReadAllText(DateiVonHeute(ordner)), Does.Not.Contain("Debug"));
    }

    [Test]
    public void Wenn_die_stufe_debug_ist_dann_stehen_debug_und_information_in_konsole_und_datei()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Protokollordner.Sicherstellen(ordner);

        using (var logger = Protokollaufbau.Baue(new Protokolleinstellungen(ordner, Protokollstufe.Debug)))
        {
            logger.Debug("anfrage.beantwortet status={Status}", 200);
            logger.Information("start.bereit port={Port}", 51234);
        }

        var stufenInDerKonsole = Zeilen(_konsole.ToString()).Select(zeile => Lies(zeile).GetProperty("stufe").GetString());
        var stufenInDerDatei = Zeilen(File.ReadAllText(DateiVonHeute(ordner))).Select(zeile => Lies(zeile).GetProperty("stufe").GetString());
        Assert.That(stufenInDerKonsole, Is.EqualTo(new[] { "Debug", "Information" }));
        Assert.That(stufenInDerDatei, Is.EqualTo(new[] { "Debug", "Information" }));
    }

    [TestCase(Protokollstufe.Debug, 4)]
    [TestCase(Protokollstufe.Information, 3)]
    [TestCase(Protokollstufe.Warning, 2)]
    [TestCase(Protokollstufe.Error, 1)]
    public void Wenn_je_eine_zeile_jeder_stufe_kommt_dann_erscheinen_nur_die_ab_der_eingestellten_stufe(Protokollstufe stufe, int erwarteteZeilen)
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Protokollordner.Sicherstellen(ordner);

        using (var logger = Protokollaufbau.Baue(new Protokolleinstellungen(ordner, stufe)))
        {
            logger.Debug("a.debug");
            logger.Information("a.information");
            logger.Warning("a.warning");
            logger.Error("a.error");
        }

        Assert.That(Zeilen(_konsole.ToString()), Has.Length.EqualTo(erwarteteZeilen));
        Assert.That(Zeilen(File.ReadAllText(DateiVonHeute(ordner))), Has.Length.EqualTo(erwarteteZeilen));
    }

    [Test]
    public void Wenn_ein_logcontext_feld_gesetzt_ist_dann_steht_es_in_beiden_zeilen()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Protokollordner.Sicherstellen(ordner);

        using (var logger = Protokollaufbau.Baue(new Protokolleinstellungen(ordner, Protokollstufe.Information)))
        using (LogContext.PushProperty("anfrage", "0HN-Kennung:1"))
        {
            logger.Information("start.bereit port={Port}", 1);
        }

        Assert.That(Lies(Zeilen(_konsole.ToString())[0]).GetProperty("anfrage").GetString(), Is.EqualTo("0HN-Kennung:1"));
        Assert.That(Lies(Zeilen(File.ReadAllText(DateiVonHeute(ordner)))[0]).GetProperty("anfrage").GetString(), Is.EqualTo("0HN-Kennung:1"));
    }

    [Test]
    public void Wenn_der_logger_noch_laeuft_dann_kann_ein_anderer_leser_die_zeile_schon_in_der_datei_lesen()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Protokollordner.Sicherstellen(ordner);
        using var logger = Protokollaufbau.Baue(new Protokolleinstellungen(ordner, Protokollstufe.Information));

        logger.Information("start.bereit port={Port}", 7);

        Assert.That(LiesGeteilt(DateiVonHeute(ordner)), Does.Contain("start.bereit"));
    }

    [Test]
    public void Wenn_der_startlogger_schreibt_dann_nur_in_die_konsole_ab_information()
    {
        using (var logger = Protokollaufbau.BaueStartlogger())
        {
            logger.Debug("a.debug");
            logger.Information("start.verweigert code={Code}", 2);
        }

        var zeilen = Zeilen(_konsole.ToString());
        Assert.That(zeilen, Has.Length.EqualTo(1));
        Assert.That(Lies(zeilen[0]).GetProperty("code").GetInt32(), Is.EqualTo(2));
        Assert.That(Directory.GetFileSystemEntries(_wurzel.FullName), Is.Empty);
    }

    [Test]
    public void Wenn_der_ordner_fehlt_dann_legt_der_aufbau_ihn_selbst_an_und_schreibt_hinein()
    {
        var ordner = Path.Combine(_wurzel.FullName, "a", "log");

        using (var logger = Protokollaufbau.Baue(new Protokolleinstellungen(ordner, Protokollstufe.Information)))
        {
            logger.Information("start.bereit port={Port}", 1);
        }

        Assert.That(File.ReadAllText(DateiVonHeute(ordner)), Does.Contain("start.bereit"));
    }

    [Test]
    public void Wenn_die_tagesdatei_ein_verzeichnis_ist_dann_verweigert_der_aufbau_den_start_statt_still_nur_die_konsole_zu_bedienen()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Directory.CreateDirectory(DateiVonHeute(ordner));

        var fehler = Assert.Throws<StartVerweigertException>(() => Protokollaufbau.Baue(new Protokolleinstellungen(ordner, Protokollstufe.Information)));

        Assert.That(fehler.Message, Does.Contain("log-ordner"));
    }

    [Test]
    public void Wenn_die_dateisenke_selbst_scheitert_dann_steht_der_grund_auf_stderr()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        var urspruenglicheFehlerausgabe = Console.Error;
        using var fehlerausgabe = new StringWriter(CultureInfo.InvariantCulture);
        Console.SetError(fehlerausgabe);
        try
        {
            using var logger = Protokollaufbau.Baue(new Protokolleinstellungen(ordner, Protokollstufe.Information));
            SelfLog.WriteLine("Probe der Senkenfehler");
        }
        finally
        {
            SelfLog.Disable();
            Console.SetError(urspruenglicheFehlerausgabe);
        }

        Assert.That(fehlerausgabe.ToString(), Does.Contain("Probe der Senkenfehler"));
    }

    private static string DateiVonHeute(string ordner)
    {
        return Path.Combine(ordner, $"kanbanE-{DateTime.Now:yyyyMMdd}.json");
    }

    private static string LiesGeteilt(string pfad)
    {
        using var datei = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var leser = new StreamReader(datei);
        return leser.ReadToEnd();
    }

    private static string[] Zeilen(string text)
    {
        return text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    private static JsonElement Lies(string zeile)
    {
        return JsonDocument.Parse(zeile).RootElement.Clone();
    }
}

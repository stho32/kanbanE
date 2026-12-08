using KanbanE.BL.Ablage;
using KanbanE.BL.Instanz;
using KanbanE.BL.Konfiguration;
using KanbanE.BL.Protokoll;
using KanbanE.BL.Tests.Instanz;

namespace KanbanE.BL.IntegrationTests.Instanz;

[TestFixture]
[NonParallelizable] // Die Konsole wird fuer den ganzen Testprozess umgeleitet.
public class InstanzgesundheitProtokollTests
{
    private DirectoryInfo _wurzel = null!;
    private TextWriter _urspruenglicheKonsole = null!;
    private StringWriter _konsole = null!;

    [SetUp]
    public void LegeWurzelAnUndFangeDieKonsoleAb()
    {
        _wurzel = Directory.CreateTempSubdirectory("kanbanE-Instanzgesundheit-");
        _urspruenglicheKonsole = Console.Out;
        _konsole = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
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
    public async Task Wenn_die_pruefung_ok_fehler_fehler_ok_ergibt_dann_stehen_genau_zwei_zeilen_in_der_datei_mit_dem_typ_und_ohne_marke()
    {
        var ordner = Path.Combine(_wurzel.FullName, "log");
        Protokollordner.Sicherstellen(ordner);
        var folge = new Queue<Exception?>([null, new InvalidOperationException("marke-ausnahme-7"), new InvalidOperationException("marke-ausnahme-7"), null]);
        var datenbank = new DatenbankpruefungFake { Verhalten = _ => folge.Dequeue() is { } fehler ? throw fehler : Task.CompletedTask };
        var uhr = new Monotoneuhr(new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero));

        using (var logger = Protokollaufbau.Baue(new Protokolleinstellungen(ordner, Protokollstufe.Debug)))
        {
            var gesundheit = new Instanzgesundheit(uhr, datenbank, new EinrichtungsstandFake(), new AblagegesundheitFake { Verhalten = _ => throw new System.Security.SecurityException("marke-ausnahme-7") }, logger);
            for (var pruefung = 0; pruefung < 4; pruefung++)
            {
                await gesundheit.LiesAsync(CancellationToken.None);
                uhr.Vor(TimeSpan.FromSeconds(2));
            }
        }

        var datei = File.ReadAllText(Directory.GetFiles(ordner).Single());
        var zeilenAmWeg = datei.Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(zeile => zeile.Contains("datenbank.", StringComparison.Ordinal)).ToArray();
        Assert.That(zeilenAmWeg, Has.Length.EqualTo(2));
        Assert.That(zeilenAmWeg[0], Does.Contain("datenbank.nicht-erreichbar").And.Contain("InvalidOperationException").And.Contain("Warning"));
        Assert.That(zeilenAmWeg[1], Does.Contain("datenbank.wieder-erreichbar").And.Contain("Information"));
        Assert.That(datei + _konsole, Does.Not.Contain("marke-ausnahme-7"));
        Assert.That(datei, Does.Contain("SecurityException"), "Positivkontrolle: die Debug-Zeile des Ablageteils nennt den Typ, nie den Text.");
    }
}

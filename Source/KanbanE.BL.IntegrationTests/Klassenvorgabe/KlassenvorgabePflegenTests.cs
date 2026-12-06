using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe;

[TestFixture]
public sealed class KlassenvorgabePflegenTests
{
    private static readonly AngemeldeterBenutzer Superadmin = new(1, "superadmin", "sa", true, "", false, null, Zugangsart.Sitzung);
    private static readonly AngemeldeterBenutzer Mi = new(2, "mi", "mi", false, "", false, null, Zugangsart.Sitzung);
    private const string Marke = "Klassenname-nicht-im-Protokoll";

    [Test]
    public async Task Pflege_speichert_Zeit_und_Benutzer_und_protokolliert_nur_die_Kennung()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new KlassenRepository(verbindung);
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new KlassenvorgabePflegen(repository, new GestellteUhr(Jetzt), logger);

        var angelegt = await pflege.AnlegenAsync(Superadmin, "bug", $" {Marke} ", "red");
        Assert.That(angelegt.Klasse, Is.EqualTo(new Klasse("bug", Marke, "red")));
        var geaendert = await pflege.AendernAsync(Superadmin, "bug", Marke, "#B04A8C");
        Assert.That(geaendert.Klasse, Is.EqualTo(new Klasse("bug", Marke, "#b04a8c")));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { geaendert.Klasse }));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT GeaendertAm FROM dbo.Klassenvorgabe;"), Is.EqualTo(Jetzt));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT GeaendertVonBenutzerId FROM dbo.Klassenvorgabe;"), Is.EqualTo(Superadmin.Id));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "bug")).Fehlercode, Is.Null);
        Assert.That(await repository.LiesAsync(), Is.Empty);
        Assert.That(protokoll.Zeilen.Select(zeile => zeile.RenderMessage()), Is.EqualTo(new[]
        {
            "klasse.angelegt schluessel=\"bug\" benutzerId=1",
            "klasse.geaendert schluessel=\"bug\" benutzerId=1",
            "klasse.entfernt schluessel=\"bug\" benutzerId=1"
        }));
    }

    [Test]
    public async Task Fehlendes_Recht_und_schlechter_Kontrast_aendern_keine_Klasse()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new KlassenRepository(datenbank.Verbindungszeichenfolge);
        var instanz = Klassenthemen.Instanz;
        var themen = new Klassenthemen(instanz.Hell with { Anteil = 1 }, instanz.Dunkel with { Anteil = 1 });
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new KlassenvorgabePflegen(repository, new GestellteUhr(Jetzt), logger, themen);
        var bug = await pflege.AnlegenAsync(Superadmin, "bug", "Fehler", "red");
        Assert.That(bug.Klasse, Is.Not.Null);

        Assert.That((await pflege.AnlegenAsync(Mi, "Bug", "Andere", "#808080")).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.AendernAsync(Mi, "bug", "Andere", "blue")).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.EntfernenAsync(Mi, "bug")).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.AnlegenAsync(Superadmin, "neu", "Andere", "#808080")).Fehlercode, Is.EqualTo("klasse.farbe-kontrast"));
        Assert.That((await pflege.AendernAsync(Superadmin, "bug", "Andere", "#808080")).Fehlercode, Is.EqualTo("klasse.farbe-kontrast"));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "neu")).Fehlercode, Is.EqualTo("klasse.unbekannt"));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { bug.Klasse }));
        Assert.That(protokoll.Zeilen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Die_51_Klasse_wird_mit_klasse_zu_viele_abgewiesen_und_nicht_gespeichert()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new KlassenRepository(datenbank.Verbindungszeichenfolge);
        var pflege = new KlassenvorgabePflegen(repository, new GestellteUhr(Jetzt), Logger.None);
        for (var nummer = 0; nummer < 50; nummer++)
        {
            var angelegt = await pflege.AnlegenAsync(Superadmin, $"klasse{nummer}", $"Klasse {nummer}", "amber");
            Assert.That(angelegt.Fehlercode, Is.Null, $"klasse{nummer}");
        }

        var einundfuenfzigste = await pflege.AnlegenAsync(Superadmin, "klasse50", "Klasse 50", "amber");

        Assert.That(einundfuenfzigste.Fehlercode, Is.EqualTo("klasse.zu-viele"));
        Assert.That(await repository.LiesAsync(), Has.Count.EqualTo(50));
    }

    private sealed class Protokollprobe : ILogEventSink
    {
        public List<LogEvent> Zeilen { get; } = [];

        public void Emit(LogEvent logEvent) => Zeilen.Add(logEvent);
    }
}

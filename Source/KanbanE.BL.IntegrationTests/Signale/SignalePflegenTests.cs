using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Signale;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Signale;

[TestFixture]
public sealed class SignalePflegenTests
{
    private static readonly AngemeldeterBenutzer Superadmin = new(1, "superadmin", "sa", true, "", false, null, Zugangsart.Sitzung);
    private static readonly AngemeldeterBenutzer Mi = new(2, "mi", "mi", false, "", false, null, Zugangsart.Sitzung);
    private static readonly DateTimeOffset Jetzt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private const string Marke = "Markenbezeichnung-78e1";

    [Test]
    public async Task Anlegen_Aendern_Entfernen_speichert_Zeit_und_Benutzer_und_protokolliert_nur_die_Kennung()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new SignalRepository(datenbank.Verbindungszeichenfolge);
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new SignalePflegen(repository, new GestellteUhr(Jetzt), logger);
        Assert.That(await repository.LiesAsync(), Is.Empty);

        var angelegt = await pflege.AnlegenAsync(Superadmin, "fragen", $" {Marke} ", "violet");
        Assert.That(angelegt.Signal, Is.EqualTo(Fragen with { Bezeichnung = Marke }));
        var geaendert = await pflege.AendernAsync(Superadmin, "fragen", Marke, "blue");
        Assert.That(geaendert.Signal, Is.EqualTo(Fragen with { Bezeichnung = Marke, Farbe = "blue" }));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { geaendert.Signal }));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT GeaendertAm FROM dbo.Signaleinrichtung;"), Is.EqualTo(Jetzt));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT GeaendertVonBenutzerId FROM dbo.Signaleinrichtung;"), Is.EqualTo(Superadmin.Id));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "fragen")).Fehlercode, Is.Null);
        Assert.That(await repository.LiesAsync(), Is.Empty);

        Assert.That(protokoll.Zeilen.Select(zeile => zeile.RenderMessage()), Is.EqualTo(new[]
        {
            "signal.angelegt schluessel=\"fragen\" benutzerId=1",
            "signal.geaendert schluessel=\"fragen\" benutzerId=1",
            "signal.entfernt schluessel=\"fragen\" benutzerId=1"
        }));
    }

    [Test]
    public async Task Mi_und_eingebaute_oder_fehlende_Signale_werden_ohne_Zustandsaenderung_abgewiesen()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var uhr = new GestellteUhr(Jetzt);
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Passwort(new Zufall()), uhr);
        var angelegt = await anlegen.AnlegenAsync(Superadmin, new("mi", "mi", "Mi", "eigenes-testpasswort"));
        Assert.That(angelegt.Ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        var repository = new SignalRepository(datenbank.Verbindungszeichenfolge);
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new SignalePflegen(repository, uhr, logger);
        Assert.That((await pflege.AnlegenAsync(Superadmin, "fragen", Fragen.Bezeichnung, Fragen.Farbe)).Signal, Is.EqualTo(Fragen));

        Assert.That((await pflege.AnlegenAsync(Mi, "wartet", Wartet.Bezeichnung, Wartet.Farbe)).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.AendernAsync(Mi, "fragen", Wartet.Bezeichnung, Wartet.Farbe)).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.EntfernenAsync(Mi, "fragen")).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.AendernAsync(Superadmin, "due", "Neu", "blue")).Fehlercode, Is.EqualTo("signal.eingebaut"));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "due")).Fehlercode, Is.EqualTo("signal.eingebaut"));
        Assert.That((await pflege.AendernAsync(Superadmin, "weg", "Neu", "blue")).Fehlercode, Is.EqualTo("signal.unbekannt"));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "weg")).Fehlercode, Is.EqualTo("signal.unbekannt"));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Fragen }));
        Assert.That(protokoll.Zeilen, Has.Count.EqualTo(1), "Nur das ursprüngliche Anlegen ist erfolgreich.");
    }

    private sealed class Protokollprobe : ILogEventSink
    {
        public List<LogEvent> Zeilen { get; } = [];

        public void Emit(LogEvent logEvent) => Zeilen.Add(logEvent);
    }
}

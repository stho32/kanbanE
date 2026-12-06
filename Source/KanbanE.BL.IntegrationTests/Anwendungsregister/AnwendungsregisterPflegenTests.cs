using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungsregisterPflegenTests
{
    private static readonly AngemeldeterBenutzer Superadmin = new(1, "superadmin", "sa", true, "", false, null, Zugangsart.Sitzung);
    private static readonly AngemeldeterBenutzer Mi = new(2, "mi", "mi", false, "", false, null, Zugangsart.Sitzung);

    [Test]
    public async Task Wenn_der_Superadmin_pflegt_dann_speichert_er_und_das_Protokoll_nennt_nur_Kuerzel_und_Benutzer()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new AnwendungRepository(verbindung);
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new AnwendungsregisterPflegen(repository, new GestellteUhr(Jetzt), logger);

        var angelegt = await pflege.AnlegenAsync(Superadmin, "kd", " NameMarke ", "TextMarke");
        Assert.That(angelegt.Anwendung, Is.EqualTo(new Anwendung("kd", "NameMarke", "TextMarke")));
        var geaendert = await pflege.AendernAsync(Superadmin, "kd", "NeuerName", null);
        Assert.That(geaendert.Anwendung, Is.EqualTo(new Anwendung("kd", "NeuerName", null)));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { geaendert.Anwendung }));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT GeaendertAm FROM dbo.Anwendung;"), Is.EqualTo(Jetzt));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT GeaendertVonBenutzerId FROM dbo.Anwendung;"), Is.EqualTo(Superadmin.Id));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "kd")).Fehlercode, Is.Null);
        Assert.That(await repository.LiesAsync(), Is.Empty);
        Assert.That(protokoll.Zeilen.Select(zeile => zeile.RenderMessage()), Is.EqualTo(new[]
        {
            "anwendung.angelegt kuerzel=\"kd\" benutzerId=1",
            "anwendung.geaendert kuerzel=\"kd\" benutzerId=1",
            "anwendung.entfernt kuerzel=\"kd\" benutzerId=1"
        }));
    }

    [Test]
    public async Task Wenn_Recht_Handlungsziel_oder_gueltige_Werte_fehlen_dann_bleibt_das_Register_gleich()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new AnwendungRepository(datenbank.Verbindungszeichenfolge);
        var pflege = new AnwendungsregisterPflegen(repository, new GestellteUhr(Jetzt), Logger.None);
        var angelegt = await pflege.AnlegenAsync(Superadmin, "kd", "kanbanD", null);
        Assert.That(angelegt.Anwendung, Is.Not.Null);
        Assert.That((await pflege.AnlegenAsync(Mi, "Ungültig", "Neu", null)).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.AendernAsync(Mi, "kd", "Neu", null)).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.EntfernenAsync(Mi, "kd")).Fehlercode, Is.EqualTo("recht.fehlt"));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "gw")).Fehlercode, Is.EqualTo("anwendung.unbekannt"));
        Assert.That((await pflege.AendernAsync(Superadmin, "kd", "Neu", "")).Fehlercode, Is.EqualTo("anwendung.repository-ungueltig"));
        Assert.That((await pflege.AendernAsync(Superadmin, "kd", "", null)).Fehlercode, Is.EqualTo("anwendung.name-ungueltig"));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { angelegt.Anwendung }));
    }

    private sealed class Protokollprobe : ILogEventSink
    {
        public List<LogEvent> Zeilen { get; } = [];

        public void Emit(LogEvent logEvent) => Zeilen.Add(logEvent);
    }
}

using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.IntegrationTests.Benutzer.Keys;

[TestFixture]
public sealed class ApiKeyInteractorTests
{
    [Test]
    public async Task Wenn_ein_Benutzer_einen_Key_anlegt_dann_fliessen_Klartext_und_Kennung_in_getrennte_Ausgaenge()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var ct = CancellationToken.None;
        var jetzt = DateTimeOffset.UtcNow;
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, jetzt, ct);
        var benutzer = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var zufall = new Zufall();
        var neueSitzung = Sitzungswert.StelleAus(zufall.Bytes(Sitzungswert.ZufallInByte), jetzt);
        await benutzer.LegeSuperadminMitSitzungAnAsync(new Passworthash("Test-Hash"), neueSitzung, ct);
        var aufrufer = await new Sitzung(benutzer, TimeProvider.System).AufloesenAsync(neueSitzung.Wert, ct);
        Assert.That(aufrufer, Is.Not.Null);
        var senke = new Protokollsenke();
        using var protokoll = new LoggerConfiguration().WriteTo.Sink(senke).CreateLogger();
        var repository = new ApiKeyRepository(datenbank.Verbindungszeichenfolge);
        var interactor = new ApiKeyAnlegen(repository, zufall, TimeProvider.System, protokoll);

        var vorDerAnlage = await interactor.LiesEigeneAsync(aufrufer!, ct);
        var ungueltig = await interactor.AnlegenAsync(aufrufer!, " \t ", ct);
        var angelegt = await interactor.AnlegenAsync(aufrufer!, "  Testname  ", ct);
        var vergeben = await interactor.AnlegenAsync(aufrufer!, "Testname", ct);

        Assert.That(vorDerAnlage.Anzahl, Is.Zero);
        Assert.That(ungueltig.Ausgang, Is.EqualTo(Keyanlegeausgang.Ungueltig));
        Assert.That(angelegt.Ausgang, Is.EqualTo(Keyanlegeausgang.Angelegt));
        Assert.That(angelegt.Eintrag?.Name, Is.EqualTo("Testname"));
        Assert.That(angelegt.Schluessel?.Length, Is.EqualTo(47));
        Assert.That(vergeben.Ausgang, Is.EqualTo(Keyanlegeausgang.NameVergeben));
        Assert.That(vergeben.Schluessel, Is.Null);
        Assert.That((await interactor.LiesEigeneAsync(aufrufer!, ct)).Anzahl, Is.EqualTo(1));
        var zeile = senke.Ereignisse.Single();
        Assert.That(zeile.MessageTemplate.Text, Does.StartWith("key.angelegt"));
        Assert.That(zeile.Properties.Keys, Is.EqualTo(new[] { "KeyId" }));
        Assert.That(((ScalarValue)zeile.Properties["KeyId"]).Value, Is.EqualTo(angelegt.Eintrag?.Id));

        var identitaet = await new Schluesselaufloesung(repository, new GestellteUhr(jetzt), protokoll)
            .AufloesenAsync(angelegt.Schluessel!, ct);
        Assert.That(identitaet.Benutzer?.Id, Is.EqualTo(aufrufer!.Id));
        Assert.That(identitaet.Benutzer?.KeyId, Is.EqualTo(angelegt.Eintrag?.Id));
        Assert.That(identitaet.Benutzer?.Zugang, Is.EqualTo(Zugangsart.Key));
        Assert.That(identitaet.Benutzer?.IdHash, Is.Empty);
    }

    private sealed class Protokollsenke : ILogEventSink
    {
        public List<LogEvent> Ereignisse { get; } = [];

        public void Emit(LogEvent logEvent) => Ereignisse.Add(logEvent);
    }
}

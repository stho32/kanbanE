using System.Collections.Concurrent;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.IntegrationTests.Benutzer.Keys;

// R00101 K2, K5; Angriffsmatrix I0029 B3, C1, C3: Interactor und Auflösung gegen SQL Server, Abfragen gezählt.
[TestFixture]
public sealed class ApiKeyWiderrufenInteractorTests
{
    private static readonly DateTimeOffset Beginn = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Test]
    public async Task Wenn_mi_zweimal_widerruft_dann_antworten_beide_mit_Widerrufen_und_der_erste_Zeitpunkt_und_eine_Protokollzeile_bleiben()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync("Marke-Widerruf");

        var erster = await welt.Interactor.AusfuehrenAsync(welt.Mi, factory.Eintrag.Id.ToString(), Ct);
        welt.Uhr.Jetzt = Beginn.AddMinutes(5);
        var zweiter = await welt.Interactor.AusfuehrenAsync(welt.Mi, factory.Eintrag.Id.ToString(), Ct);

        Assert.That((erster, zweiter), Is.EqualTo((Keywiderrufausgang.Widerrufen, Keywiderrufausgang.Widerrufen)));
        var eintrag = await welt.EinzigerKeyAsync();
        Assert.That(eintrag.WiderrufenAm, Is.EqualTo(Beginn));
        var zeile = welt.Senke.Ereignisse.Single();
        Assert.That(zeile.MessageTemplate.Text, Is.EqualTo("key.widerrufen keyId={KeyId}"));
        Assert.That(zeile.Properties.Keys, Is.EqualTo(new[] { "KeyId" }));
        Assert.That(((ScalarValue)zeile.Properties["KeyId"]).Value, Is.EqualTo(factory.Eintrag.Id));
        Assert.That(zeile.RenderMessage(), Does.Not.Contain("Marke-Widerruf"));
    }

    [Test]
    public async Task Wenn_die_Kennung_keine_eigene_ist_dann_ist_sie_unbekannt_und_der_Key_lebt()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync("factory");
        var fremderAufrufer = welt.Mi with { Id = welt.Mi.Id + 1000 };

        var vonFremdem = await welt.Interactor.AusfuehrenAsync(fremderAufrufer, factory.Eintrag.Id.ToString(), Ct);
        var nieVergeben = await welt.Interactor.AusfuehrenAsync(welt.Mi, Guid.NewGuid().ToString(), Ct);

        Assert.That((vonFremdem, nieVergeben), Is.EqualTo((Keywiderrufausgang.Unbekannt, Keywiderrufausgang.Unbekannt)));
        Assert.That((await welt.EinzigerKeyAsync()).WiderrufenAm, Is.Null);
        Assert.That(welt.Senke.Ereignisse, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Kennung_keine_GUID_der_Form_D_ist_dann_ist_sie_unbekannt_ohne_Datenbankbefehl()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync("factory");
        var eigene = factory.Eintrag.Id;
        using var zaehler = new Befehlszaehler(welt.Datenbank.Verbindungszeichenfolge);
        var kennungen = new[]
        {
            "abc", "", " ", new string('9', 4096), "00000000-0000-0000-0000-00000000000", eigene.ToString("N"), eigene.ToString("B"),
            eigene.ToString("P"), $" {eigene}", $"{eigene} ", $"{eigene}\n", eigene.ToString()[..35], $"{eigene}/"
        };

        var vorher = zaehler.Stand;
        var ausgaenge = new List<Keywiderrufausgang>();
        foreach (var kennung in kennungen)
        {
            ausgaenge.Add(await welt.Interactor.AusfuehrenAsync(welt.Mi, kennung, Ct));
        }

        Assert.That(ausgaenge, Is.All.EqualTo(Keywiderrufausgang.Unbekannt));
        Assert.That(zaehler.Stand - vorher, Is.Zero);
        var eintrag = await welt.EinzigerKeyAsync();
        Assert.That(eintrag.WiderrufenAm, Is.Null, "Kontrolle: keine Schreibweise hat den eigenen Key getroffen");
        var vorKontrolle = zaehler.Stand;
        Assert.That(await welt.Interactor.AusfuehrenAsync(welt.Mi, eigene.ToString(), Ct), Is.EqualTo(Keywiderrufausgang.Widerrufen));
        Assert.That(zaehler.Stand - vorKontrolle, Is.GreaterThan(0), "Positivkontrolle: der Zähler zählt einen echten Widerruf");
    }

    [Test]
    public async Task Wenn_ein_Key_mehrfach_aufgeloest_und_dann_widerrufen_wird_dann_kostet_jede_Aufloesung_genau_eine_Abfrage()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync("factory");
        var sensor = await welt.LegeKeyAnAsync("sensor");
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var aufloesung = new Schluesselaufloesung(welt.Repository, welt.Uhr, protokoll);
        using var zaehler = new Befehlszaehler(welt.Datenbank.Verbindungszeichenfolge);

        Assert.That(await ZaehleAsync(zaehler, () => aufloesung.AufloesenAsync(factory.Schluessel, Ct)),
            Is.EqualTo(1L), "Die Auflösung liest einmal und vermerkt nichts: der Vermerk ist ein eigener Schritt nach der Kopfauflösung.");
        var abfragenJeAufloesung = new List<long>();
        foreach (var aufruf in Enumerable.Range(0, 30))
        {
            abfragenJeAufloesung.Add(await ZaehleAsync(zaehler, () => aufloesung.AufloesenAsync(factory.Schluessel, Ct)));
        }
        welt.Uhr.Jetzt = Beginn.AddMinutes(6);
        await welt.Interactor.AusfuehrenAsync(welt.Mi, factory.Eintrag.Id.ToString(), Ct);
        welt.Uhr.Jetzt = Beginn.AddMinutes(16);
        var nachDemWiderruf = new List<Keyaufloesung>();
        var abfragenNachDemWiderruf = new List<long>();
        foreach (var aufruf in Enumerable.Range(0, 3))
        {
            abfragenNachDemWiderruf.Add(await ZaehleAsync(zaehler, async () => nachDemWiderruf.Add(await aufloesung.AufloesenAsync(factory.Schluessel, Ct))));
        }
        var nieVergeben = await aufloesung.AufloesenAsync(Schluesselwert.StelleAus(new byte[32]), Ct);
        var nachbar = await aufloesung.AufloesenAsync(sensor.Schluessel, Ct);

        Assert.That(abfragenJeAufloesung, Is.All.EqualTo(1L), "Positivkontrolle: vor dem Widerruf löst jeder Aufruf mit einer Abfrage auf");
        Assert.That(abfragenNachDemWiderruf, Is.All.EqualTo(1L));
        Assert.That(nachDemWiderruf, Is.All.EqualTo(new Keyaufloesung(null, Schluesselaufloesung.WiderrufenerKey)));
        Assert.That(nieVergeben, Is.EqualTo(new Keyaufloesung(null, Schluesselaufloesung.UnbekannterKey)));
        Assert.That(nachbar.Benutzer?.KeyId, Is.EqualTo(sensor.Eintrag.Id), "der Nachbar-Key löst weiter auf");
        var gespeichert = await welt.Repository.FindeBenutzerZumKeyAsync(factory.Hash, Ct);
        Assert.That(gespeichert?.ZuletztBenutztAm, Is.Null, "Auflösen allein vermerkt keine Nutzung (R00111 K15: Vermerk erst nach der Kopfauflösung)");
    }

    [Test]
    public async Task Wenn_zwanzig_Aufloesungen_dieselbe_alte_Minute_gelesen_haben_dann_schreibt_nur_eine_die_neue_Minute()
    {
        await using var welt = await WeltAsync();
        var factory = await welt.LegeKeyAnAsync("factory");
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var uhr = welt.Uhr;
        var vierAufrufe = new Schluesselaufloesung(welt.Repository, uhr, protokoll);
        using var zaehler = new Befehlszaehler(welt.Datenbank.Verbindungszeichenfolge);
        var minutenwechsel = new[] { 5, 40, 59, 60 };
        var jeAufruf = new List<long>();
        foreach (var sekunde in minutenwechsel)
        {
            uhr.Jetzt = Beginn.AddMinutes(34).AddSeconds(sekunde);
            jeAufruf.Add(await ZaehleAsync(zaehler, () => AufloesenUndVermerkenAsync(vierAufrufe, factory.Schluessel)));
        }

        Assert.That(jeAufruf, Is.EqualTo(new[] { 2L, 1L, 1L, 2L }));
        var vorDemWechsel = await welt.Repository.FindeBenutzerZumKeyAsync(factory.Hash, Ct);
        Assert.That(vorDemWechsel?.ZuletztBenutztAm, Is.EqualTo(Beginn.AddMinutes(35)));

        var bereit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var aenderungen = new ConcurrentBag<int>();
        var gelesen = 0;
        var gleichzeitig = new Schluesselaufloesung(async (hash, ct) =>
        {
            var zeile = await welt.Repository.FindeBenutzerZumKeyAsync(hash, ct);
            if (Interlocked.Increment(ref gelesen) == 20)
            {
                bereit.SetResult();
            }

            await freigabe.Task;
            return zeile;
        }, async (keyId, minute, personId, ct) =>
        {
            aenderungen.Add(await welt.Repository.VermerkeNutzungAsync(keyId, minute, personId, ct));
        }, uhr, protokoll);
        uhr.Jetzt = Beginn.AddMinutes(36);
        var aufrufe = Enumerable.Range(0, 20).Select(_ => AufloesenUndVermerkenAsync(gleichzeitig, factory.Schluessel)).ToArray();
        try
        {
            await bereit.Task.WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            freigabe.TrySetResult();
        }

        var aufgeloest = await Task.WhenAll(aufrufe);
        Assert.That(aufgeloest.Select(eintrag => eintrag.Benutzer?.KeyId), Is.All.EqualTo(factory.Eintrag.Id));
        Assert.That(aenderungen, Has.Count.EqualTo(20));
        Assert.That(aenderungen.Sum(), Is.EqualTo(1));
        uhr.Jetzt = Beginn.AddMinutes(20);
        Assert.That(await ZaehleAsync(zaehler, () => AufloesenUndVermerkenAsync(vierAufrufe, factory.Schluessel)), Is.EqualTo(1));
        Assert.That((await welt.Repository.FindeBenutzerZumKeyAsync(factory.Hash, Ct))?.ZuletztBenutztAm,
            Is.EqualTo(Beginn.AddMinutes(36)));
    }

    [Test]
    public async Task Wenn_der_Vermerk_einen_SQL_Fehler_hat_dann_gelingt_die_Aufloesung_mit_genau_einer_Warnung_ohne_Inhalte()
    {
        await using var welt = await WeltAsync();
        const string keyname = "Marke-Nutzung";
        var factory = await welt.LegeKeyAnAsync(keyname);
        using var protokoll = new LoggerConfiguration().WriteTo.Sink(welt.Senke).CreateLogger();
        protokoll.Information("Marke-Positivkontrolle");
        var aufloesung = new Schluesselaufloesung(welt.Repository.FindeBenutzerZumKeyAsync,
            (keyId, minute, _, ct) => welt.Repository.VermerkeNutzungAsync(keyId, minute, -1, ct), welt.Uhr, protokoll);

        var ergebnis = await AufloesenUndVermerkenAsync(aufloesung, factory.Schluessel);

        Assert.That(ergebnis.Benutzer?.Kuerzel, Is.EqualTo("mi"));
        Assert.That((await welt.Repository.FindeBenutzerZumKeyAsync(factory.Hash, Ct))?.ZuletztBenutztAm, Is.Null);
        Assert.That(welt.Senke.Ereignisse.First().RenderMessage(), Is.EqualTo("Marke-Positivkontrolle"));
        var warnung = welt.Senke.Ereignisse.Single(zeile => zeile.Level == LogEventLevel.Warning);
        Assert.That(warnung.MessageTemplate.Text, Is.EqualTo("key.nutzung-nicht-vermerkt keyId={KeyId} grund={Grund}"));
        Assert.That(warnung.Properties.Keys, Is.EquivalentTo(new[] { "KeyId", "Grund" }));
        Assert.That(((ScalarValue)warnung.Properties["KeyId"]).Value, Is.EqualTo(factory.Eintrag.Id));
        Assert.That(((ScalarValue)warnung.Properties["Grund"]).Value, Is.EqualTo("datenbankfehler"));
        Assert.That(warnung.RenderMessage(), Does.Not.Contain(keyname).And.Not.Contain(factory.Schluessel).And.Not.Contain(factory.Hash));
        Assert.That(warnung.Exception, Is.Null);
    }

    private static async Task<Keyaufloesung> AufloesenUndVermerkenAsync(Schluesselaufloesung aufloesung, string schluessel)
    {
        var ergebnis = await aufloesung.AufloesenAsync(schluessel, Ct);
        if (ergebnis.Nutzung is not null)
        {
            await aufloesung.VermerkeNutzungAsync(ergebnis.Nutzung, ergebnis.Benutzer?.HandelndePersonId, Ct);
        }

        return ergebnis;
    }

    private static async Task<long> ZaehleAsync(Befehlszaehler zaehler, Func<Task> aktion)
    {
        var vorher = zaehler.Stand;
        await aktion();
        return zaehler.Stand - vorher;
    }

    private static async Task<Welt> WeltAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        try
        {
            await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, Beginn, Ct);
            await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                     VALUES (N'mi', N'Person mi', 1, SYSDATETIMEOFFSET());

                INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                     VALUES (SCOPE_IDENTITY(), N'mi', 'Test-Hash', 0, 0, SYSDATETIMEOFFSET());
                """);
            var id = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi'");
            var mi = new AngemeldeterBenutzer(id, "mi", "mi", false, "", false, null, Zugangsart.Sitzung);
            var senke = new Protokollsenke();
            var protokoll = new LoggerConfiguration().WriteTo.Sink(senke).CreateLogger();
            var uhr = new GestellteZeit { Jetzt = Beginn };
            var repository = new ApiKeyRepository(datenbank.Verbindungszeichenfolge);
            return new Welt(datenbank, repository, new ApiKeyWiderrufen(repository, uhr, protokoll), mi, senke, uhr);
        }
        catch
        {
            await datenbank.DisposeAsync();
            throw;
        }
    }

    private sealed class Welt(Testdatenbank datenbank, ApiKeyRepository repository, ApiKeyWiderrufen interactor,
        AngemeldeterBenutzer mi, Protokollsenke senke, GestellteZeit uhr) : IAsyncDisposable
    {
        public Testdatenbank Datenbank => datenbank;

        public ApiKeyRepository Repository => repository;

        public ApiKeyWiderrufen Interactor => interactor;

        public AngemeldeterBenutzer Mi => mi;

        public Protokollsenke Senke => senke;

        public GestellteZeit Uhr => uhr;

        public async Task<(Keyeintrag Eintrag, string Schluessel, string Hash)> LegeKeyAnAsync(string name)
        {
            var eintrag = new Keyeintrag(Guid.NewGuid(), name, Beginn, null);
            var schluessel = Schluesselwert.StelleAus(new Zufall().Bytes(Schluesselwert.ZufallInByte));
            var hash = Schluesselwert.HashVon(schluessel);
            var ausgang = await repository.LegeAnAsync(mi.Id, eintrag, hash, Ct);
            Assert.That(ausgang, Is.EqualTo(Keyanlegeausgang.Angelegt));
            return (eintrag, schluessel, hash);
        }

        public async Task<Keyeintrag> EinzigerKeyAsync()
        {
            var eintraege = new List<Keyeintrag>();
            foreach (var key in await repository.LiesEigeneAsync(mi.Id, Ct))
            {
                eintraege.Add(key);
            }

            return eintraege.Single();
        }

        public ValueTask DisposeAsync() => datenbank.DisposeAsync();
    }

    private sealed class GestellteZeit : TimeProvider
    {
        public DateTimeOffset Jetzt { get; set; }

        public override DateTimeOffset GetUtcNow() => Jetzt;
    }

    private sealed class Protokollsenke : ILogEventSink
    {
        public List<LogEvent> Ereignisse { get; } = [];

        public void Emit(LogEvent logEvent) => Ereignisse.Add(logEvent);
    }
}

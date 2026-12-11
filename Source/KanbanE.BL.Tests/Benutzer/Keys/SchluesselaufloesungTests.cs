using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Keys;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.Tests.Benutzer.Keys;

[TestFixture]
public sealed class SchluesselaufloesungTests
{
    private static readonly DateTimeOffset Minute = new(2026, 12, 8, 10, 34, 0, TimeSpan.Zero);
    private static readonly string GueltigerSchluessel = Schluesselwert.StelleAus(new byte[32]);

    [Test]
    public async Task Wenn_vier_Aufloesungen_zwei_Minuten_beruehren_dann_gibt_es_vier_Lesungen_und_zwei_Vermerke()
    {
        var uhr = new GestellteUhr(Minute.AddSeconds(5));
        var datenquelle = new ZaehlendeNutzung();
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.MerkeAsync, uhr, protokoll);

        foreach (var zeit in new[] { Minute.AddSeconds(5), Minute.AddSeconds(40), Minute.AddSeconds(59), Minute.AddMinutes(1) })
        {
            uhr.Jetzt = zeit;
            var ergebnis = await aufloesung.AufloesenAsync(GueltigerSchluessel, default);
            Assert.That(ergebnis.Benutzer?.EigenePersonId, Is.EqualTo(datenquelle.PersonId));
            await aufloesung.VermerkeNutzungAsync(ergebnis.Nutzung!, datenquelle.PersonId, default);
        }

        Assert.That(datenquelle.Lesungen, Is.EqualTo(4));
        Assert.That(datenquelle.Vermerke, Is.EqualTo(new[]
        {
            (datenquelle.KeyId, Minute, (int?)datenquelle.PersonId),
            (datenquelle.KeyId, Minute.AddMinutes(1), (int?)datenquelle.PersonId)
        }));
        uhr.Jetzt = Minute.AddMinutes(-14);
        var zurueck = await aufloesung.AufloesenAsync(GueltigerSchluessel, default);
        await aufloesung.VermerkeNutzungAsync(zurueck.Nutzung!, datenquelle.PersonId, default);
        Assert.That(datenquelle.Vermerke, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task Wenn_in_derselben_Minute_die_Person_wechselt_dann_wird_nicht_neu_vermerkt()
    {
        var datenquelle = new ZaehlendeNutzung();
        datenquelle.Vermerke.Add((datenquelle.KeyId, Minute, datenquelle.PersonId + 1));
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.MerkeAsync, new GestellteUhr(Minute), protokoll);

        var ergebnis = await aufloesung.AufloesenAsync(GueltigerSchluessel, default);
        await aufloesung.VermerkeNutzungAsync(ergebnis.Nutzung!, datenquelle.PersonId, default);

        Assert.That(datenquelle.Vermerke, Has.Count.EqualTo(1), "die Person des ersten Aufrufs der Minute bleibt (PO 7)");
    }

    [Test]
    public async Task Wenn_ein_Aufruf_abgewiesen_wird_dann_vermerkt_der_Zeitpunkt_ohne_Person()
    {
        var datenquelle = new ZaehlendeNutzung();
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.MerkeAsync, new GestellteUhr(Minute), protokoll);

        var ergebnis = await aufloesung.AufloesenAsync(GueltigerSchluessel, default);
        await aufloesung.VermerkeNutzungAsync(ergebnis.Nutzung!, null, default);

        Assert.That(datenquelle.Vermerke, Is.EqualTo(new[] { (datenquelle.KeyId, Minute, (int?)null) }));
    }

    [Test]
    public async Task Wenn_die_Aufloesung_ohne_Vermerk_endet_dann_schreibt_sie_nichts()
    {
        var datenquelle = new ZaehlendeNutzung();
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.MerkeAsync, new GestellteUhr(Minute), protokoll);

        await aufloesung.AufloesenAsync(GueltigerSchluessel, default);

        Assert.That(datenquelle.Vermerke, Is.Empty, "der Vermerk ist ein eigener Schritt nach der Kopfauflösung");
    }

    [TestCase("falsch", true, false, 0)]
    [TestCase("unbekannt", false, false, 1)]
    [TestCase("widerrufen", true, true, 1)]
    public async Task Wenn_die_Aufloesung_scheitert_dann_vermerkt_sie_nichts(string variante, bool bekannt, bool widerrufen, int lesungen)
    {
        var datenquelle = new ZaehlendeNutzung { Bekannt = bekannt, Widerrufen = widerrufen };
        using var protokoll = new LoggerConfiguration().CreateLogger();
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.MerkeAsync, new GestellteUhr(Minute), protokoll);
        var wert = GueltigerSchluessel;
        if (variante == "falsch")
        {
            wert = "falsch";
        }

        var ergebnis = await aufloesung.AufloesenAsync(wert, default);

        Assert.That(ergebnis.Benutzer, Is.Null);
        Assert.That(datenquelle.Lesungen, Is.EqualTo(lesungen));
        Assert.That(datenquelle.Vermerke, Is.Empty);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Vermerk_blockiert_dann_unterscheidet_die_Aufloesung_Frist_und_Aufruferabbruch(bool aufruferBrichtAb)
    {
        var uhr = new GestellteUhr(Minute);
        var datenquelle = new ZaehlendeNutzung();
        var senke = new Nutzungssenke();
        using var protokoll = new LoggerConfiguration().WriteTo.Sink(senke).CreateLogger();
        protokoll.Information("Marke-Positivkontrolle");
        using var aufrufer = new CancellationTokenSource();
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync,
            (_, _, _, ct) => Task.Delay(Timeout.InfiniteTimeSpan, ct), uhr, protokoll);

        var aufgeloest = await aufloesung.AufloesenAsync(GueltigerSchluessel, aufrufer.Token);
        var laeuft = aufloesung.VermerkeNutzungAsync(aufgeloest.Nutzung!, datenquelle.PersonId, aufrufer.Token);
        try
        {
            uhr.Jetzt = Minute.AddMilliseconds(1999);
            Assert.That(laeuft.IsCompleted, Is.False, "Eine Frist kürzer als zwei Sekunden ist falsch.");
            if (aufruferBrichtAb)
            {
                aufrufer.Cancel();
                Assert.CatchAsync<OperationCanceledException>(async () => await laeuft.WaitAsync(TimeSpan.FromSeconds(5)));
                Assert.That(senke.Zeilen.Select(zeile => zeile.RenderMessage()), Is.EqualTo(new[] { "Marke-Positivkontrolle" }));
                return;
            }

            uhr.Jetzt = Minute.AddSeconds(2);
            await laeuft.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.That(aufgeloest.Benutzer?.KeyId, Is.EqualTo(datenquelle.KeyId));
            Assert.That(senke.Zeilen.First().RenderMessage(), Is.EqualTo("Marke-Positivkontrolle"));
            var warnung = senke.Zeilen.Single(zeile => zeile.Level == LogEventLevel.Warning);
            Assert.That(warnung.MessageTemplate.Text, Is.EqualTo("key.nutzung-nicht-vermerkt keyId={KeyId} grund={Grund}"));
            Assert.That(warnung.Properties.Keys, Is.EquivalentTo(new[] { "KeyId", "Grund" }));
            Assert.That(((ScalarValue)warnung.Properties["KeyId"]).Value, Is.EqualTo(datenquelle.KeyId));
            Assert.That(((ScalarValue)warnung.Properties["Grund"]).Value, Is.EqualTo("zeitueberschreitung"));
            Assert.That(warnung.Exception, Is.Null);
        }
        finally
        {
            aufrufer.Cancel();
        }
    }

    [Test]
    public async Task Wenn_die_Form_falsch_ist_dann_wird_die_Datenquelle_nicht_aufgerufen()
    {
        var datenquelle = new ZaehlenderSuchweg(null);
        var aufloesung = OhneNutzung(datenquelle);

        var ergebnis = await aufloesung.AufloesenAsync("kein Schlüssel", CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Keyaufloesung(null, "key.form")));
        Assert.That(datenquelle.Hashes, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Form_stimmt_dann_wird_genau_einmal_nach_dem_Hash_gesucht()
    {
        var datenquelle = new ZaehlenderSuchweg(null);
        var aufloesung = OhneNutzung(datenquelle);
        var wert = Schluesselwert.StelleAus(new byte[32]);

        var ergebnis = await aufloesung.AufloesenAsync(wert, CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Keyaufloesung(null, "key.unbekannt")));
        Assert.That(datenquelle.Hashes, Is.EqualTo(new[] { Schluesselwert.HashVon(wert) }));
    }

    [Test]
    public async Task Wenn_der_Key_gefunden_wird_dann_enthaelt_seine_Identitaet_keinen_Sitzungswert()
    {
        var keyId = Guid.NewGuid();
        var datenquelle = new ZaehlenderSuchweg(new Keybenutzer(8, "mi", "mi", false, 9, keyId, true, false));
        var aufloesung = OhneNutzung(datenquelle);

        var ergebnis = await aufloesung.AufloesenAsync(Schluesselwert.StelleAus(new byte[32]), CancellationToken.None);

        var erwartet = new AngemeldeterBenutzer(8, "mi", "mi", false, "", true, 9, Zugangsart.Key, keyId);
        Assert.That(ergebnis, Is.EqualTo(new Keyaufloesung(erwartet, null, new Keynutzung(keyId, null))));
        Assert.That(datenquelle.Hashes, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Key_widerrufen_ist_dann_gibt_es_keinen_Benutzer_und_der_Grund_ist_key_widerrufen()
    {
        var datenquelle = new ZaehlenderSuchweg(new Keybenutzer(8, "mi", "mi", false, 9, Guid.NewGuid(), false, true));
        var aufloesung = OhneNutzung(datenquelle);

        var ergebnis = await aufloesung.AufloesenAsync(Schluesselwert.StelleAus(new byte[32]), CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Keyaufloesung(null, "key.widerrufen")));
        Assert.That(datenquelle.Hashes, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_offener_Strom_den_Key_prueft_dann_liefert_die_Pruefung_den_Benutzer_und_vermerkt_nie()
    {
        var uhr = new GestellteUhr(Minute.AddSeconds(5));
        var datenquelle = new ZaehlendeNutzung();
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.LiesNachKeyIdAsync, datenquelle.MerkeAsync, uhr, Logger.None);

        for (var takt = 0; takt < 3; takt++)
        {
            var benutzer = await aufloesung.PruefeAsync(datenquelle.KeyId, CancellationToken.None);
            Assert.That(benutzer?.KeyId, Is.EqualTo(datenquelle.KeyId), $"Prüfung {takt + 1}");
            Assert.That(benutzer?.Zugang, Is.EqualTo(Zugangsart.Key));
        }

        Assert.That(datenquelle.LesungenNachKeyId, Is.EqualTo(3), "genau eine Abfrage je Prüfung");
        Assert.That(datenquelle.Vermerke, Is.Empty, "die Prüfung vermerkt nie eine Nutzung");

        var geoeffnet = await aufloesung.AufloesenAsync(GueltigerSchluessel, CancellationToken.None);
        Assert.That(geoeffnet.Benutzer, Is.Not.Null);
        await aufloesung.VermerkeNutzungAsync(geoeffnet.Nutzung!, datenquelle.PersonId, CancellationToken.None);
        Assert.That(datenquelle.Vermerke, Has.Count.EqualTo(1), "Positivkontrolle: ein Vermerk schreibt einmal");
    }

    [TestCase("widerrufen")]
    [TestCase("unbekannt")]
    public async Task Wenn_der_Key_widerrufen_oder_unbekannt_ist_dann_liefert_die_Pruefung_keinen_Benutzer(string fall)
    {
        var datenquelle = new ZaehlendeNutzung { Bekannt = fall != "unbekannt", Widerrufen = fall == "widerrufen" };
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.LiesNachKeyIdAsync, datenquelle.MerkeAsync,
            new GestellteUhr(Minute), Logger.None);

        var benutzer = await aufloesung.PruefeAsync(datenquelle.KeyId, CancellationToken.None);

        Assert.That(benutzer, Is.Null);
        Assert.That(datenquelle.Vermerke, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_Key_zwischen_zwei_Pruefungen_widerrufen_wird_dann_wirkt_es_bei_der_zweiten()
    {
        var datenquelle = new ZaehlendeNutzung();
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.LiesNachKeyIdAsync, datenquelle.MerkeAsync,
            new GestellteUhr(Minute), Logger.None);

        var vorher = await aufloesung.PruefeAsync(datenquelle.KeyId, CancellationToken.None);
        datenquelle.Widerrufen = true;
        var nachher = await aufloesung.PruefeAsync(datenquelle.KeyId, CancellationToken.None);

        Assert.That(vorher, Is.Not.Null);
        Assert.That(nachher, Is.Null, "kein Zwischenspeicher: der Widerruf gilt sofort");
        Assert.That(datenquelle.LesungenNachKeyId, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_Pruefung_die_Passwortpflicht_liest_dann_traegt_der_Benutzer_sie()
    {
        var datenquelle = new ZaehlendeNutzung { MussPasswortAendern = true };
        var aufloesung = new Schluesselaufloesung(datenquelle.LiesAsync, datenquelle.LiesNachKeyIdAsync, datenquelle.MerkeAsync,
            new GestellteUhr(Minute), Logger.None);

        var benutzer = await aufloesung.PruefeAsync(datenquelle.KeyId, CancellationToken.None);

        Assert.That(benutzer?.MussPasswortAendern, Is.True);
    }

    private static Schluesselaufloesung OhneNutzung(ZaehlenderSuchweg datenquelle) =>
        new(datenquelle.FindeAsync, (_, _, _, _) => Task.CompletedTask, new GestellteUhr(Minute), Logger.None);

    private sealed class ZaehlenderSuchweg(Keybenutzer? benutzer)
    {
        public List<string> Hashes { get; } = [];

        public Task<Keybenutzer?> FindeAsync(string hash, CancellationToken ct)
        {
            Hashes.Add(hash);
            return Task.FromResult(benutzer);
        }
    }

    private sealed class ZaehlendeNutzung
    {
        public Guid KeyId { get; } = Guid.NewGuid();
        public int PersonId { get; } = 9;
        public bool Bekannt { get; init; } = true;
        public bool Widerrufen { get; set; }
        public bool MussPasswortAendern { get; init; }
        public int Lesungen { get; private set; }
        public int LesungenNachKeyId { get; private set; }
        public List<(Guid KeyId, DateTimeOffset Minute, int? PersonId)> Vermerke { get; } = [];

        public Task<Keybenutzer?> LiesAsync(string hash, CancellationToken ct)
        {
            Lesungen++;
            if (!Bekannt)
            {
                return Task.FromResult<Keybenutzer?>(null);
            }

            var identitaet = new Keybenutzer(8, "mi", "mi", false, PersonId, KeyId, MussPasswortAendern, Widerrufen);
            if (Vermerke.Count == 0)
            {
                return Task.FromResult<Keybenutzer?>(identitaet);
            }

            var letzter = Vermerke[^1];
            return Task.FromResult<Keybenutzer?>(identitaet with { ZuletztBenutztAm = letzter.Minute, ZuletztAlsPersonId = letzter.PersonId });
        }

        public async Task<Keybenutzer?> LiesNachKeyIdAsync(Guid keyId, CancellationToken ct)
        {
            var vorher = Lesungen;
            var gefunden = await LiesAsync("", ct);
            Lesungen = vorher;
            LesungenNachKeyId++;
            if (keyId != KeyId)
            {
                return null;
            }

            return gefunden;
        }

        public Task MerkeAsync(Guid keyId, DateTimeOffset minute, int? personId, CancellationToken ct)
        {
            Vermerke.Add((keyId, minute, personId));
            return Task.CompletedTask;
        }
    }

    private sealed class Nutzungssenke : ILogEventSink
    {
        public List<LogEvent> Zeilen { get; } = [];

        public void Emit(LogEvent logEvent) => Zeilen.Add(logEvent);
    }
}

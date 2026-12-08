using KanbanE.BL.Ablage;
using KanbanE.BL.IntegrationTests.Benutzer;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.IntegrationTests.Ablage;

public sealed class AblagezustandTests
{
    private static readonly DateTimeOffset Anfang = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_die_ansicht_fuenfmal_in_60_sekunden_gerufen_wird_dann_wird_fuenfmal_die_erreichbarkeit_aber_einmal_die_schreibbarkeit_geprueft()
    {
        var uhr = new GestellteUhr(Anfang);
        var system = new ZaehlendesSystem();
        var zustand = new Ablagezustand(KeineSonderorte(), system, uhr, Log.Logger);
        var zeile = Zeile(1, Testpfad("a"));

        var erster = await zustand.LiesAsync(zeile, default);
        for (var aufruf = 2; aufruf <= 5; aufruf++)
        {
            uhr.Jetzt = Anfang.AddSeconds(aufruf * 10);
            await zustand.LiesAsync(zeile, default);
        }
        uhr.Jetzt = Anfang.AddSeconds(59);
        var nach59 = await zustand.LiesAsync(zeile, default);
        var probenNach59 = system.Proben;
        uhr.Jetzt = Anfang.AddSeconds(61);
        var nach61 = await zustand.LiesAsync(zeile, default);

        Assert.That(erster, Is.EqualTo(new Ablagezustandsbild(true, true, Anfang)));
        Assert.That(nach59.GeprueftAm, Is.EqualTo(Anfang));
        Assert.That(probenNach59, Is.EqualTo(1));
        Assert.That(system.Erreichbarkeitspruefungen, Is.EqualTo(7));
        Assert.That(system.Proben, Is.EqualTo(2));
        Assert.That(nach61, Is.EqualTo(new Ablagezustandsbild(true, true, Anfang.AddSeconds(61))));
    }

    [Test]
    public async Task Wenn_ein_anderer_ordner_aktuell_ist_dann_wird_er_frisch_geprueft_und_uebernimmt_kein_gemerktes_ergebnis()
    {
        var uhr = new GestellteUhr(Anfang);
        var system = new ZaehlendesSystem { SchreibbarAusser = Testpfad("b") };
        var zustand = new Ablagezustand(KeineSonderorte(), system, uhr, Log.Logger);

        var a = await zustand.LiesAsync(Zeile(1, Testpfad("a")), default);
        uhr.Jetzt = Anfang.AddSeconds(5);
        var b = await zustand.LiesAsync(Zeile(2, Testpfad("b")), default);

        Assert.That(a.Schreibbar, Is.True);
        Assert.That(b, Is.EqualTo(new Ablagezustandsbild(true, false, Anfang.AddSeconds(5))));
        Assert.That(system.Proben, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_schreibprobe_haengt_dann_antwortet_die_ansicht_nach_10_sekunden_mit_nicht_schreibbar_und_startet_keine_zweite_probe()
    {
        var uhr = new GestellteUhr(Anfang);
        using var freigabe = new ManualResetEventSlim();
        var system = new ZaehlendesSystem { BeiProbe = () => freigabe.Wait(TimeSpan.FromSeconds(20)) };
        var zustand = new Ablagezustand(KeineSonderorte(), system, uhr, Log.Logger);
        var zeile = Zeile(1, Testpfad("a"));
        try
        {
            var erste = zustand.LiesAsync(zeile, default);
            var zweite = zustand.LiesAsync(zeile, default);
            await WarteBisAsync(() => system.Proben == 1 && uhr.AnzahlOffenerZeitgeber == 2);
            uhr.Jetzt = Anfang.AddSeconds(9);
            Assert.That(erste.IsCompleted, Is.False);
            uhr.Jetzt = Anfang.AddSeconds(10);

            var ergebnisse = await Task.WhenAll(erste, zweite).WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(ergebnisse.Select(bild => bild.Schreibbar), Is.EqualTo(new[] { false, false }));
            uhr.Jetzt = Anfang.AddSeconds(75);
            var spaeter = zustand.LiesAsync(zeile, default);
            await WarteBisAsync(() => uhr.AnzahlOffenerZeitgeber == 1);
            uhr.Jetzt = Anfang.AddSeconds(85);
            Assert.That((await spaeter.WaitAsync(TimeSpan.FromSeconds(5))).Schreibbar, Is.False);
            Assert.That(system.Proben, Is.EqualTo(1));
        }
        finally
        {
            freigabe.Set();
        }
    }

    [Test]
    public async Task Wenn_die_verweisaufloesung_haengt_dann_antwortet_die_ansicht_nach_10_sekunden_mit_nicht_erreichbar()
    {
        var uhr = new GestellteUhr(Anfang);
        using var freigabe = new ManualResetEventSlim();
        var system = new ZaehlendesSystem { BeiAufloesung = () => freigabe.Wait(TimeSpan.FromSeconds(20)) };
        var zustand = new Ablagezustand(KeineSonderorte(), system, uhr, Log.Logger);
        try
        {
            var lesen = zustand.LiesAsync(Zeile(1, Testpfad("a")), default);
            await WarteBisAsync(() => uhr.AnzahlOffenerZeitgeber == 1);
            uhr.Jetzt = Anfang.AddSeconds(9);
            Assert.That(lesen.IsCompleted, Is.False);
            uhr.Jetzt = Anfang.AddSeconds(10);

            var bild = await lesen.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(bild, Is.EqualTo(new Ablagezustandsbild(false, false, null)));
            Assert.That(system.Proben, Is.Zero);
        }
        finally
        {
            freigabe.Set();
        }
    }

    [Test]
    public async Task Wenn_der_aufgeloeste_ordner_ein_geschuetzter_ort_ist_dann_ist_er_nicht_schreibbar_und_es_gibt_keine_probe()
    {
        var uhr = new GestellteUhr(Anfang);
        var system = new ZaehlendesSystem { Verweisziel = Testpfad("geschuetzt/unter") };
        var orte = new GeschuetzteOrte(OperatingSystem.IsWindows(), [Testpfad("geschuetzt")], [], []);
        var zustand = new Ablagezustand(orte, system, uhr, Log.Logger);

        var bild = await zustand.LiesAsync(Zeile(1, Testpfad("a")), default);

        Assert.That(bild, Is.EqualTo(new Ablagezustandsbild(true, false, null)));
        Assert.That(system.Proben, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_ordner_wegfaellt_und_wiederkommt_dann_steht_je_wechsel_genau_eine_zeile_im_protokoll()
    {
        var uhr = new GestellteUhr(Anfang);
        var system = new ZaehlendesSystem();
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().MinimumLevel.Debug().WriteTo.Sink(protokoll).CreateLogger();
        var zustand = new Ablagezustand(KeineSonderorte(), system, uhr, logger);
        var zeile = Zeile(1, Testpfad("Marke-Ablage-4711"));

        await zustand.LiesAsync(zeile, default);
        system.Fehlt = true;
        var weg = new List<Ablagezustandsbild>();
        for (var aufruf = 0; aufruf < 3; aufruf++)
        {
            weg.Add(await zustand.LiesAsync(zeile, default));
        }
        system.Fehlt = false;
        await zustand.LiesAsync(zeile, default);
        await zustand.LiesAsync(zeile, default);

        Assert.That(weg.Select(bild => (bild.Erreichbar, bild.Schreibbar)), Is.All.EqualTo((false, false)));
        Assert.That(protokoll.Zeilen.Select(zeile => $"{zeile.Level}|{zeile.MessageTemplate.Text}|{zeile.Properties["Ablage"]}"), Is.EqualTo(new[]
        {
            "Warning|ablage.nicht-erreichbar ablage={Ablage}|1",
            "Information|ablage.wieder-erreichbar ablage={Ablage}|1"
        }));
        Assert.That(protokoll.Zeilen.Select(zeile => zeile.RenderMessage()), Has.None.Contain("Marke-Ablage-4711"), "Das Protokoll nennt die AblageId, nie den Pfad.");
    }

    [Test]
    public async Task Wenn_die_untersuchung_haengt_dann_laeuft_je_ablage_genau_eine_auch_ueber_die_frist_hinaus_und_jede_antwort_ist_nicht_erreichbar()
    {
        var uhr = new GestellteUhr(Anfang);
        using var freigabe = new ManualResetEventSlim();
        var haengendeAblage = Testpfad("a");
        var system = new ZaehlendesSystem { BeiAufloesungVon = pfad => { if (pfad == haengendeAblage) freigabe.Wait(TimeSpan.FromSeconds(30)); } };
        var zustand = new Ablagezustand(KeineSonderorte(), system, uhr, Log.Logger);
        var zeile = Zeile(1, haengendeAblage);
        try
        {
            var antworten = new List<Task<Ablagezustandsbild>>();
            for (var sekunde = 0; sekunde <= 70; sekunde++)
            {
                uhr.Jetzt = Anfang.AddSeconds(sekunde);
                antworten.Add(zustand.LiesAsync(zeile, default));
            }
            var andere = await zustand.LiesAsync(Zeile(2, Testpfad("b")), default).WaitAsync(TimeSpan.FromSeconds(5));
            uhr.Jetzt = Anfang.AddSeconds(81);
            var bilder = await Task.WhenAll(antworten).WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(bilder.Select(bild => bild.Erreichbar), Is.All.False);
            Assert.That(system.AufloesungenVon(haengendeAblage), Is.EqualTo(1), "Je AblageId laeuft genau eine Untersuchung, auch nach der 10-s-Frist.");
            Assert.That(andere.Erreichbar, Is.True, "Eine andere Ablage untersucht sofort.");
            Assert.That(system.AufloesungenVon(Testpfad("b")), Is.EqualTo(1));
            Assert.That(zustand.LaufendeUntersuchungen, Is.EqualTo(1));

            freigabe.Set();
            await WarteBisAsync(() => zustand.LaufendeUntersuchungen == 0);
            var danach = await zustand.LiesAsync(zeile, default).WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(danach.Erreichbar, Is.True);
            Assert.That(system.AufloesungenVon(haengendeAblage), Is.EqualTo(2), "Nach dem Ende der haengenden Untersuchung startet der naechste Aufruf genau eine neue.");
        }
        finally
        {
            freigabe.Set();
        }
    }

    [Test]
    public async Task Wenn_die_untersuchung_haengt_und_spaeter_endet_dann_steht_je_richtung_genau_eine_zeile_im_protokoll()
    {
        var uhr = new GestellteUhr(Anfang);
        using var freigabe = new ManualResetEventSlim();
        var system = new ZaehlendesSystem { BeiAufloesung = () => freigabe.Wait(TimeSpan.FromSeconds(30)) };
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().MinimumLevel.Debug().WriteTo.Sink(protokoll).CreateLogger();
        var zustand = new Ablagezustand(KeineSonderorte(), system, uhr, logger);
        var zeile = Zeile(1, Testpfad("Marke-Ablage-4711"));
        try
        {
            var erste = new List<Task<Ablagezustandsbild>>();
            foreach (var sekunde in new[] { 0, 1, 2 })
            {
                uhr.Jetzt = Anfang.AddSeconds(sekunde);
                erste.Add(zustand.LiesAsync(zeile, default));
            }
            uhr.Jetzt = Anfang.AddSeconds(12);
            await Task.WhenAll(erste).WaitAsync(TimeSpan.FromSeconds(5));
            var spaeter = zustand.LiesAsync(zeile, default);
            freigabe.Set();

            var bild = await spaeter.WaitAsync(TimeSpan.FromSeconds(5));
            await zustand.LiesAsync(zeile, default).WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(bild.Erreichbar, Is.True);
            Assert.That(protokoll.Zeilen.Select(eintrag => $"{eintrag.Level}|{eintrag.MessageTemplate.Text}"), Is.EqualTo(new[]
            {
                "Warning|ablage.nicht-erreichbar ablage={Ablage}",
                "Information|ablage.wieder-erreichbar ablage={Ablage}"
            }));
        }
        finally
        {
            freigabe.Set();
        }
    }

    [Test]
    public async Task Wenn_die_schreibprobe_130_sekunden_haengt_dann_gibt_es_eine_probe_keine_haengende_untersuchung_und_jede_antwort_ist_nicht_schreibbar()
    {
        var uhr = new GestellteUhr(Anfang);
        using var freigabe = new ManualResetEventSlim();
        var system = new ZaehlendesSystem { BeiProbe = () => freigabe.Wait(TimeSpan.FromSeconds(30)) };
        var zustand = new Ablagezustand(KeineSonderorte(), system, uhr, Log.Logger);
        var zeile = Zeile(1, Testpfad("a"));
        try
        {
            var antworten = new List<Task<Ablagezustandsbild>>();
            for (var sekunde = 0; sekunde <= 130; sekunde += 10)
            {
                uhr.Jetzt = Anfang.AddSeconds(sekunde);
                antworten.Add(zustand.LiesAsync(zeile, default));
            }
            for (var sekunde = 131; sekunde <= 200 && !antworten.TrueForAll(antwort => antwort.IsCompleted); sekunde++)
            {
                uhr.Jetzt = Anfang.AddSeconds(sekunde);
                await Task.Delay(20);
            }

            var bilder = await Task.WhenAll(antworten).WaitAsync(TimeSpan.FromSeconds(5));

            await WarteBisAsync(() => zustand.LaufendeUntersuchungen == 0);

            Assert.That(bilder.Select(bild => bild.Schreibbar), Is.All.False);
            Assert.That(system.Proben, Is.EqualTo(1));
        }
        finally
        {
            freigabe.Set();
        }
    }

    private static Ablagezeile Zeile(int id, string pfad) => new(id, pfad, Anfang, new Ablagefestleger(1, "sa"), null);

    private static GeschuetzteOrte KeineSonderorte() => new(OperatingSystem.IsWindows(), [], [], []);

    private static string Testpfad(string name) => Path.Combine(Path.GetTempPath(), name);

    private static async Task WarteBisAsync(Func<bool> bedingung)
    {
        var ende = DateTime.UtcNow.AddSeconds(5);
        while (!bedingung() && DateTime.UtcNow < ende)
        {
            await Task.Delay(10);
        }
        Assert.That(bedingung(), Is.True, "Der Zustand trat nicht ein.");
    }

    private sealed class ZaehlendesSystem : IAblagedateisystem
    {
        private int _proben;
        public int Proben => Volatile.Read(ref _proben);
        public int Erreichbarkeitspruefungen { get; private set; }
        public bool Fehlt { get; set; }
        public string? Verweisziel { get; init; }
        public string? SchreibbarAusser { get; init; }
        public Action? BeiProbe { get; init; }
        public Action? BeiAufloesung { get; init; }
        public Action<string>? BeiAufloesungVon { get; init; }
        public int Aufloesungen => _aufloesungen.Values.Sum();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _aufloesungen = new();

        public int AufloesungenVon(string pfad) => _aufloesungen.GetValueOrDefault(pfad);

        public string LoeseVerweiseAuf(string pfad)
        {
            _aufloesungen.AddOrUpdate(pfad, 1, (_, bisher) => bisher + 1);
            BeiAufloesungVon?.Invoke(pfad);
            BeiAufloesung?.Invoke();
            if (Verweisziel is null)
            {
                return pfad;
            }
            return Verweisziel;
        }

        public Ablageort Art(string pfad)
        {
            Erreichbarkeitspruefungen++;
            if (Fehlt)
            {
                return Ablageort.Fehlt;
            }
            return Ablageort.Ordner;
        }

        public bool Schreibprobe(string ordner, CancellationToken frist)
        {
            Interlocked.Increment(ref _proben);
            BeiProbe?.Invoke();
            return ordner != SchreibbarAusser;
        }
    }

    private sealed class Protokollprobe : ILogEventSink
    {
        public List<LogEvent> Zeilen { get; } = [];
        public void Emit(LogEvent logEvent) => Zeilen.Add(logEvent);
    }
}

using KanbanE.BL.Ablage;
using KanbanE.BL.Instanz;
using Serilog;

namespace KanbanE.BL.Tests.Instanz;

[TestFixture]
public class InstanzgesundheitTests
{
    private static readonly DateTimeOffset Anfang = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Sekunde = TimeSpan.FromSeconds(1);

    [Test]
    public async Task Wenn_datenbank_und_ablage_benutzbar_sind_dann_nennt_die_gesundheit_beide_ok_und_die_einrichtung_abgeschlossen()
    {
        var welt = new Welt();

        var gesundheit = await welt.Gesundheit.LiesAsync(default);

        Assert.That(gesundheit, Is.EqualTo(new Gesundheit(Einrichtungsschritt.Abgeschlossen, Datenbankgesundheit.Ok, Ablagegesundheit.Ok)));
        Assert.That((welt.Datenbank.Aufrufe, welt.Einrichtung.Lesungen, welt.Ablage.Aufrufe), Is.EqualTo((1, 1, 1)));
    }

    [TestCase(false, null)]
    [TestCase(true, Einrichtungsschritt.Abgeschlossen)]
    public async Task Wenn_die_datenbank_fehlt_dann_ist_die_ablage_fehler_und_weder_einrichtungsstand_noch_ablage_werden_gelesen(bool abschlussGemerkt, Einrichtungsschritt? erwartet)
    {
        var welt = new Welt();
        welt.Datenbank.Verhalten = _ => throw new InvalidOperationException("marke-ausnahme-7");
        welt.Einrichtung.IstAbschlussGemerkt = abschlussGemerkt;

        var gesundheit = await welt.Gesundheit.LiesAsync(default);

        Assert.That(gesundheit, Is.EqualTo(new Gesundheit(erwartet, Datenbankgesundheit.Fehler, Ablagegesundheit.Fehler)));
        Assert.That((welt.Einrichtung.Lesungen, welt.Ablage.Aufrufe), Is.EqualTo((0, 0)));
    }

    [Test]
    public async Task Wenn_hundert_aufrufe_zugleich_eintreffen_dann_wird_je_teil_genau_einmal_geprueft_und_alle_antworten_sind_gleich()
    {
        var welt = new Welt();
        var tor = new TaskCompletionSource();
        welt.Datenbank.Verhalten = _ => tor.Task;

        var aufrufe = Enumerable.Range(0, 100).Select(_ => welt.Gesundheit.LiesAsync(default)).ToArray();
        await WarteBisAsync(() => welt.Datenbank.Aufrufe == 1);
        tor.SetResult();
        var antworten = await Task.WhenAll(aufrufe).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(antworten, Is.All.EqualTo(new Gesundheit(Einrichtungsschritt.Abgeschlossen, Datenbankgesundheit.Ok, Ablagegesundheit.Ok)));
        Assert.That((welt.Datenbank.Aufrufe, welt.Einrichtung.Lesungen, welt.Ablage.Aufrufe), Is.EqualTo((1, 1, 1)));
    }

    [Test]
    public async Task Wenn_nach_hundert_gleichzeitigen_aufrufen_bei_1_9_und_bei_2_1_sekunden_gerufen_wird_dann_sind_es_zwei_pruefungen()
    {
        var welt = new Welt();

        await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => welt.Gesundheit.LiesAsync(default)));
        welt.Uhr.Vor(TimeSpan.FromSeconds(1.9));
        await welt.Gesundheit.LiesAsync(default);
        var nach19 = (welt.Datenbank.Aufrufe, welt.Ablage.Aufrufe);
        welt.Uhr.Vor(TimeSpan.FromSeconds(0.2));
        await welt.Gesundheit.LiesAsync(default);

        Assert.That(nach19, Is.EqualTo((1, 1)));
        Assert.That((welt.Datenbank.Aufrufe, welt.Einrichtung.Lesungen, welt.Ablage.Aufrufe), Is.EqualTo((2, 2, 2)));
    }

    [TestCase(1.99, 1)]
    [TestCase(2.0, 2)]
    public async Task Wenn_das_gedaechtnis_genau_an_der_grenze_gelesen_wird_dann_gilt_es_bis_unter_zwei_sekunden(double sekunden, int pruefungen)
    {
        var welt = new Welt();

        await welt.Gesundheit.LiesAsync(default);
        welt.Uhr.Vor(TimeSpan.FromSeconds(sekunden));
        await welt.Gesundheit.LiesAsync(default);

        Assert.That(welt.Datenbank.Aufrufe, Is.EqualTo(pruefungen));
    }

    [Test]
    public async Task Wenn_die_wanduhr_um_eine_stunde_zurueckspringt_dann_laeuft_nach_zwei_sekunden_monotoner_zeit_eine_neue_pruefung()
    {
        var welt = new Welt();
        await welt.Gesundheit.LiesAsync(default);

        welt.Uhr.WanduhrSpringt(TimeSpan.FromHours(-1));
        await welt.Gesundheit.LiesAsync(default);
        var sofort = welt.Datenbank.Aufrufe;
        welt.Uhr.Vor(TimeSpan.FromSeconds(2.1));
        await welt.Gesundheit.LiesAsync(default);

        Assert.That(sofort, Is.EqualTo(1));
        Assert.That(welt.Datenbank.Aufrufe, Is.EqualTo(2), "Das Ergebnis darf bei einem Rueckwaertssprung der Wanduhr nicht einfrieren.");
    }

    [Test]
    public async Task Wenn_die_wanduhr_um_eine_stunde_vorspringt_dann_gibt_es_hoechstens_eine_zusaetzliche_pruefung()
    {
        var welt = new Welt();
        await welt.Gesundheit.LiesAsync(default);

        welt.Uhr.WanduhrSpringt(TimeSpan.FromHours(1));
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => welt.Gesundheit.LiesAsync(default)));
        var vorUndNach = welt.Datenbank.Aufrufe;
        welt.Uhr.Vor(TimeSpan.FromSeconds(2.1));
        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => welt.Gesundheit.LiesAsync(default)));

        Assert.That(vorUndNach, Is.EqualTo(1), "Ein Vorwaertssprung der Wanduhr darf kein Gedaechtnis ablaufen lassen.");
        Assert.That(welt.Datenbank.Aufrufe, Is.EqualTo(2));
    }

    [TestCase(false, null)]
    [TestCase(true, Einrichtungsschritt.Abgeschlossen)]
    public async Task Wenn_die_datenbankpruefung_haengt_dann_antwortet_jeder_aufruf_spaetestens_bei_3_sekunden_und_es_startet_keine_zweite(bool abschlussGemerkt, Einrichtungsschritt? erwartet)
    {
        var welt = new Welt();
        welt.Einrichtung.IstAbschlussGemerkt = abschlussGemerkt;
        var haengt = new TaskCompletionSource();
        welt.Datenbank.Verhalten = _ => haengt.Task;
        var aufrufe = new List<Task<Gesundheit>> { welt.Gesundheit.LiesAsync(default) };
        await WarteBisAsync(() => welt.Datenbank.Aufrufe == 1);

        foreach (var schritt in new[] { 1.0, 1.0, 0.9 })
        {
            welt.Uhr.Vor(TimeSpan.FromSeconds(schritt));
            aufrufe.Add(welt.Gesundheit.LiesAsync(default));
        }
        var vor3 = aufrufe.Count(aufruf => aufruf.IsCompleted);
        welt.Uhr.Vor(TimeSpan.FromSeconds(0.1));
        var antworten = await Task.WhenAll(aufrufe).WaitAsync(TimeSpan.FromSeconds(5));
        welt.Uhr.Vor(TimeSpan.FromSeconds(0.1));
        var spaeter = await welt.Gesundheit.LiesAsync(default).WaitAsync(TimeSpan.FromSeconds(5));

        var erwartetFehler = new Gesundheit(erwartet, Datenbankgesundheit.Fehler, Ablagegesundheit.Fehler);
        Assert.That(vor3, Is.Zero, "Vor 3 s antwortet niemand.");
        Assert.That(antworten, Is.All.EqualTo(erwartetFehler));
        Assert.That(spaeter, Is.EqualTo(erwartetFehler));
        Assert.That(welt.Datenbank.Aufrufe, Is.EqualTo(1));
        haengt.SetResult();
        await WarteAufAsync(welt, gesundheit => gesundheit.Datenbank == Datenbankgesundheit.Ok);
        Assert.That(welt.Datenbank.Aufrufe, Is.EqualTo(1), "Nach dem Ende der haengenden Pruefung gilt ihr Ergebnis; es startet keine zweite.");
    }

    [Test]
    public async Task Wenn_die_ablagepruefung_haengt_dann_nennt_die_antwort_nach_3_sekunden_datenbank_ok_und_ablage_fehler()
    {
        var welt = new Welt();
        var haengt = new TaskCompletionSource<Ablagegesundheit>();
        welt.Ablage.Verhalten = _ => haengt.Task;

        var aufruf = welt.Gesundheit.LiesAsync(default);
        await WarteBisAsync(() => welt.Ablage.Aufrufe == 1);
        welt.Uhr.Vor(TimeSpan.FromSeconds(3));
        var antwort = await aufruf.WaitAsync(TimeSpan.FromSeconds(5));
        var zweite = welt.Gesundheit.LiesAsync(default);
        var zweiteAntwort = await zweite.WaitAsync(TimeSpan.FromSeconds(5));
        haengt.SetResult(Ablagegesundheit.Ok);

        var erwartet = new Gesundheit(Einrichtungsschritt.Abgeschlossen, Datenbankgesundheit.Ok, Ablagegesundheit.Fehler);
        Assert.That(antwort, Is.EqualTo(erwartet));
        Assert.That(zweiteAntwort, Is.EqualTo(erwartet));
        Assert.That(welt.Ablage.Aufrufe, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_erste_aufrufer_abbricht_dann_bekommen_die_uebrigen_neunundneunzig_die_regulaere_antwort()
    {
        var welt = new Welt();
        var tor = new TaskCompletionSource();
        welt.Datenbank.Verhalten = _ => tor.Task;
        using var abbruch = new CancellationTokenSource();

        var erster = welt.Gesundheit.LiesAsync(abbruch.Token);
        var uebrige = Enumerable.Range(0, 99).Select(_ => welt.Gesundheit.LiesAsync(default)).ToArray();
        await WarteBisAsync(() => welt.Datenbank.Aufrufe == 1);
        await abbruch.CancelAsync();
        tor.SetResult();
        var antworten = await Task.WhenAll(uebrige).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.CatchAsync<OperationCanceledException>(async () => await erster.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.That(antworten, Is.All.EqualTo(new Gesundheit(Einrichtungsschritt.Abgeschlossen, Datenbankgesundheit.Ok, Ablagegesundheit.Ok)));
        Assert.That(welt.Datenbank.LetztesToken.IsCancellationRequested, Is.False, "Die Pruefung bindet sich nicht an den Abbruch des ersten Aufrufers.");
        Assert.That(welt.Datenbank.LetztesToken, Is.Not.EqualTo(abbruch.Token));
    }

    [Test]
    public async Task Wenn_alle_aufrufer_abbrechen_dann_laeuft_die_pruefung_zu_ende_und_der_naechste_sieht_ihr_ergebnis()
    {
        var welt = new Welt();
        var tor = new TaskCompletionSource();
        welt.Datenbank.Verhalten = _ => tor.Task;
        var abbrueche = Enumerable.Range(0, 10).Select(_ => new CancellationTokenSource()).ToArray();

        var aufrufe = abbrueche.Select(abbruch => welt.Gesundheit.LiesAsync(abbruch.Token)).ToArray();
        await WarteBisAsync(() => welt.Datenbank.Aufrufe == 1);
        foreach (var abbruch in abbrueche)
        {
            await abbruch.CancelAsync();
        }
        tor.SetResult();
        var naechster = await welt.Gesundheit.LiesAsync(default).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(naechster, Is.EqualTo(new Gesundheit(Einrichtungsschritt.Abgeschlossen, Datenbankgesundheit.Ok, Ablagegesundheit.Ok)));
        Assert.That(welt.Datenbank.Aufrufe, Is.EqualTo(1));
        Assert.That(aufrufe.Count(aufruf => aufruf.IsCanceled), Is.EqualTo(10));
    }

    [TestCase(typeof(InvalidOperationException), false)]
    [TestCase(typeof(TimeoutException), true)]
    [TestCase(typeof(System.Net.Sockets.SocketException), false)]
    [TestCase(typeof(OperationCanceledException), true)]
    public async Task Wenn_die_datenbankpruefung_mit_einer_ausnahme_endet_dann_meldet_die_antwort_fehler_und_die_ausnahme_bleibt_nicht_im_gedaechtnis_kleben(Type ausnahme, bool alsFehlgeschlagenerTask)
    {
        var welt = new Welt();
        var fehler = (Exception)Activator.CreateInstance(ausnahme)!;
        welt.Datenbank.Verhalten = _ => alsFehlgeschlagenerTask ? Task.FromException(fehler) : throw fehler;

        var gestoert = await welt.Gesundheit.LiesAsync(default);
        welt.Datenbank.Verhalten = _ => Task.CompletedTask;
        welt.Uhr.Vor(TimeSpan.FromSeconds(2.1));
        var gesund = await welt.Gesundheit.LiesAsync(default);

        Assert.That(gestoert, Is.EqualTo(new Gesundheit(null, Datenbankgesundheit.Fehler, Ablagegesundheit.Fehler)));
        Assert.That(gesund, Is.EqualTo(new Gesundheit(Einrichtungsschritt.Abgeschlossen, Datenbankgesundheit.Ok, Ablagegesundheit.Ok)));
    }

    [Test]
    public async Task Wenn_der_einrichtungsstand_wegen_der_datenbank_wirft_dann_ist_die_einrichtung_unbekannt_und_der_aufruf_hat_keine_ausnahme()
    {
        var welt = new Welt();
        welt.Einrichtung.Wirft = new InvalidOperationException("marke-ausnahme-7");

        var gesundheit = await welt.Gesundheit.LiesAsync(default);

        Assert.That(gesundheit, Is.EqualTo(new Gesundheit(null, Datenbankgesundheit.Fehler, Ablagegesundheit.Fehler)));
        Assert.That(welt.Ablage.Aufrufe, Is.Zero);
    }

    [Test]
    public async Task Wenn_die_ablageteil_mit_einer_unerwarteten_ausnahme_endet_dann_meldet_die_antwort_ablage_fehler_ohne_ausnahme()
    {
        var welt = new Welt();
        welt.Ablage.Verhalten = _ => throw new System.Security.SecurityException("marke-ausnahme-7");

        var gesundheit = await welt.Gesundheit.LiesAsync(default);

        Assert.That(gesundheit, Is.EqualTo(new Gesundheit(Einrichtungsschritt.Abgeschlossen, Datenbankgesundheit.Ok, Ablagegesundheit.Fehler)));
    }

    [TestCase(Einrichtungsschritt.Offen)]
    [TestCase(Einrichtungsschritt.Ablage)]
    public async Task Wenn_die_einrichtung_noch_nicht_abgeschlossen_ist_dann_ist_die_ablage_offen_und_das_dateisystem_wird_nicht_beruehrt(Einrichtungsschritt schritt)
    {
        var welt = new Welt();
        welt.Einrichtung.Schritt = schritt;

        var gesundheit = await welt.Gesundheit.LiesAsync(default);

        Assert.That(gesundheit, Is.EqualTo(new Gesundheit(schritt, Datenbankgesundheit.Ok, Ablagegesundheit.Offen)));
        Assert.That(welt.Ablage.Aufrufe, Is.Zero);
    }

    [Test]
    public async Task Wenn_die_einrichtung_abgeschlossen_ist_und_die_ablagezeile_fehlt_dann_ist_die_ablage_fehler_und_nie_offen()
    {
        var welt = new Welt();
        welt.Ablage.Verhalten = _ => Task.FromResult(Ablagegesundheit.Offen);

        var gesundheit = await welt.Gesundheit.LiesAsync(default);

        Assert.That(gesundheit.Ablage, Is.EqualTo(Ablagegesundheit.Fehler));
    }

    [Test]
    public async Task Wenn_der_gemerkte_zustand_verworfen_wird_dann_prueft_der_naechste_aufruf_sofort_neu()
    {
        var welt = new Welt();
        await welt.Gesundheit.LiesAsync(default);

        welt.Gesundheit.Verwerfe();
        await welt.Gesundheit.LiesAsync(default);

        Assert.That(welt.Datenbank.Aufrufe, Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_datenbank_ausfaellt_und_wiederkommt_dann_stehen_genau_zwei_zeilen_im_protokoll_und_nie_der_ausnahmetext()
    {
        var welt = new Welt();
        var ergebnisse = new Queue<Exception?>([null, new InvalidOperationException("marke-ausnahme-7"), new InvalidOperationException("marke-ausnahme-7"), null]);
        welt.Datenbank.Verhalten = _ => ergebnisse.Dequeue() is { } fehler ? throw fehler : Task.CompletedTask;

        for (var pruefung = 0; pruefung < 4; pruefung++)
        {
            await welt.Gesundheit.LiesAsync(default);
            welt.Uhr.Vor(TimeSpan.FromSeconds(2));
        }

        Assert.That(welt.Protokoll.Vorlagen(), Is.EqualTo(new[]
        {
            "Warning|datenbank.nicht-erreichbar ursache={Typ}",
            "Information|datenbank.wieder-erreichbar"
        }));
        Assert.That(welt.Protokoll.Zeilen[0].Properties["Typ"].ToString(), Is.EqualTo("\"InvalidOperationException\""));
        Assert.That(welt.Protokoll.Zeilen.Select(zeile => zeile.RenderMessage()), Has.None.Contain("marke-ausnahme-7"));
        Assert.That(welt.Protokoll.Zeilen.Select(zeile => zeile.Exception), Is.All.Null);
    }

    [Test]
    public async Task Wenn_die_datenbank_dauerhaft_fehlt_dann_steht_trotz_vieler_pruefungen_nur_eine_zeile_im_protokoll()
    {
        var welt = new Welt();
        welt.Datenbank.Verhalten = _ => throw new InvalidOperationException("marke-ausnahme-7");

        for (var sekunde = 0; sekunde < 60; sekunde++)
        {
            await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => welt.Gesundheit.LiesAsync(default)));
            welt.Uhr.Vor(Sekunde);
        }

        Assert.That(welt.Datenbank.Aufrufe, Is.GreaterThan(20));
        Assert.That(welt.Protokoll.Vorlagen(), Is.EqualTo(new[] { "Warning|datenbank.nicht-erreichbar ursache={Typ}" }));
    }

    private static async Task WarteBisAsync(Func<bool> bedingung)
    {
        var ende = DateTime.UtcNow.AddSeconds(5);
        while (!bedingung() && DateTime.UtcNow < ende)
        {
            await Task.Delay(10);
        }
        Assert.That(bedingung(), Is.True, "Der Zustand trat nicht ein.");
    }

    private static async Task WarteAufAsync(Welt welt, Func<Gesundheit, bool> bedingung)
    {
        var ende = DateTime.UtcNow.AddSeconds(5);
        var gesundheit = await welt.Gesundheit.LiesAsync(default);
        while (!bedingung(gesundheit) && DateTime.UtcNow < ende)
        {
            await Task.Delay(10);
            gesundheit = await welt.Gesundheit.LiesAsync(default);
        }
        Assert.That(bedingung(gesundheit), Is.True, "Die Gesundheit erreichte den Zustand nicht.");
    }

    private sealed class Welt
    {
        public Welt()
        {
            Protokoll = new Protokollsammler();
            var logger = new LoggerConfiguration().MinimumLevel.Debug().WriteTo.Sink(Protokoll).CreateLogger();
            Gesundheit = new Instanzgesundheit(Uhr, Datenbank, Einrichtung, Ablage, logger);
        }

        public Monotoneuhr Uhr { get; } = new(Anfang);

        public DatenbankpruefungFake Datenbank { get; } = new();

        public EinrichtungsstandFake Einrichtung { get; } = new();

        public AblagegesundheitFake Ablage { get; } = new();

        public Protokollsammler Protokoll { get; }

        public Instanzgesundheit Gesundheit { get; }
    }
}

using KanbanE.BL.Ablage;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Ablage;

public sealed class AblagegesundheitTests
{
    [Test]
    public async Task Wenn_noch_keine_ablage_festgelegt_ist_dann_ist_sie_offen_und_das_dateisystem_bleibt_unberuehrt()
    {
        await using var welt = await Welt.StarteAsync();

        var gesundheit = await welt.Ablage.GesundheitAsync(CancellationToken.None);

        Assert.That(gesundheit, Is.EqualTo(Ablagegesundheit.Offen));
        Assert.That(welt.System.Zugriffe, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_ordner_erreichbar_und_beschreibbar_ist_dann_ist_die_ablage_ok()
    {
        await using var welt = await Welt.StarteAsync();
        await welt.LegeOrdnerFestAsync("a");

        var gesundheit = await welt.Ablage.GesundheitAsync(CancellationToken.None);

        Assert.That(gesundheit, Is.EqualTo(Ablagegesundheit.Ok));
        Assert.That(welt.System.Zugriffe, Is.GreaterThan(0));
    }

    [Test]
    public async Task Wenn_der_ordner_entfernt_wird_dann_ist_die_ablage_fehler()
    {
        await using var welt = await Welt.StarteAsync();
        var ordner = await welt.LegeOrdnerFestAsync("a");
        Directory.Delete(ordner);

        var gesundheit = await welt.Ablage.GesundheitAsync(CancellationToken.None);

        Assert.That(gesundheit, Is.EqualTo(Ablagegesundheit.Fehler));
    }

    [Test]
    public async Task Wenn_der_ordner_schreibgeschuetzt_ist_dann_ist_die_ablage_fehler_und_ein_nachbar_bleibt_ok()
    {
        Assume.That(Environment.IsPrivilegedProcess, Is.False, "Mit Wurzelrechten ist kein Ordner schreibgeschuetzt.");
        await using var welt = await Welt.StarteAsync();
        var ordner = await welt.LegeOrdnerFestAsync("a");
        var nachbar = Directory.CreateDirectory(Path.Combine(welt.Wurzel, "nachbar")).FullName;
        File.SetUnixFileMode(ordner, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            var gesundheit = await welt.Ablage.GesundheitAsync(CancellationToken.None);
            var nachbarGesundheit = await welt.WechsleAufAsync(nachbar);

            Assert.That(gesundheit, Is.EqualTo(Ablagegesundheit.Fehler));
            Assert.That(nachbarGesundheit, Is.EqualTo(Ablagegesundheit.Ok), "Positivkontrolle: derselbe Aufbau mit beschreibbarem Ordner ist ok.");
        }
        finally
        {
            File.SetUnixFileMode(ordner, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Test]
    public async Task Wenn_der_ordner_haengt_dann_teilen_der_anonyme_weg_und_die_ansicht_des_superadmins_eine_einzige_untersuchung()
    {
        using var freigabe = new ManualResetEventSlim();
        var uhr = new GestellteUhr(new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero));
        await using var welt = await Welt.StarteAsync(uhr);
        await welt.LegeOrdnerFestAsync("a");
        var vorher = welt.System.Aufloesungen;
        welt.System.BeiAufloesung = () => freigabe.Wait(TimeSpan.FromSeconds(30));
        try
        {
            var aufrufe = new List<Task>();
            for (var abruf = 0; abruf < 6; abruf++)
            {
                aufrufe.Add(welt.Ablage.GesundheitAsync(CancellationToken.None));
                aufrufe.Add(welt.Ablage.LiesAuskunftAsync(welt.Admin, CancellationToken.None));
            }
            await WarteBisAsync(() => welt.System.Aufloesungen > vorher);
            for (var sekunden = 0; sekunden < 120 && !aufrufe.TrueForAll(aufruf => aufruf.IsCompleted); sekunden++)
            {
                uhr.Jetzt = uhr.Jetzt.AddSeconds(1);
                await Task.Delay(20);
            }
            await Task.WhenAll(aufrufe).WaitAsync(TimeSpan.FromSeconds(10));

            Assert.That(welt.System.Aufloesungen - vorher, Is.EqualTo(1));
        }
        finally
        {
            freigabe.Set();
        }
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

    [Test]
    public void Das_ergebnis_kennt_nur_die_drei_woerter_und_keinen_pfad()
    {
        Assert.That(Enum.GetNames<Ablagegesundheit>(), Is.EqualTo(new[] { "Offen", "Ok", "Fehler" }));
    }

    private sealed class Welt : IAsyncDisposable
    {
        private readonly Testdatenbank _datenbank;
        private readonly AblageRepository _repository;
        private readonly AngemeldeterBenutzer _admin;

        private Welt(Testdatenbank datenbank, AblageRepository repository, AngemeldeterBenutzer admin, TimeProvider uhr)
        {
            _datenbank = datenbank;
            _repository = repository;
            _admin = admin;
            Wurzel = Directory.CreateTempSubdirectory("kanbanE-ablagegesundheit-").FullName;
            System = new ZaehlendesDateisystem(new Ablagedateisystem());
            Ablage = new Ablageordner(repository, new GeschuetzteOrte(OperatingSystem.IsWindows(), [], [], []), System, uhr);
        }

        public string Wurzel { get; }

        public ZaehlendesDateisystem System { get; }

        public Ablageordner Ablage { get; }

        public static async Task<Welt> StarteAsync(TimeProvider? uhr = null)
        {
            var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
            var (repository, admin) = await AblageordnerTests.BereiteVorAsync(datenbank.Verbindungszeichenfolge);
            return new Welt(datenbank, repository, admin, uhr ?? TimeProvider.System);
        }

        public AngemeldeterBenutzer Admin => _admin;

        public async Task<string> LegeOrdnerFestAsync(string name)
        {
            var ordner = Directory.CreateDirectory(Path.Combine(Wurzel, name)).FullName;
            var festgelegt = await Ablage.FestlegenAsync(_admin, ordner);
            Assert.That(festgelegt.Ausgang, Is.EqualTo(Ablageausgang.Festgelegt));
            return ordner;
        }

        public async Task<Ablagegesundheit> WechsleAufAsync(string ordner)
        {
            var aktuell = (await _repository.LiesZeilenAsync(CancellationToken.None)).Aktuelle!;
            var gewechselt = await Ablage.AendernAsync(_admin, aktuell.Id, ordner);
            Assert.That(gewechselt.Ausgang, Is.EqualTo(Ablageausgang.Festgelegt));
            return await Ablage.GesundheitAsync(CancellationToken.None);
        }

        public async ValueTask DisposeAsync()
        {
            Directory.Delete(Wurzel, true);
            await _datenbank.DisposeAsync();
        }
    }

    internal sealed class ZaehlendesDateisystem(IAblagedateisystem innen) : IAblagedateisystem
    {
        private int _zugriffe;
        private int _aufloesungen;

        public int Zugriffe => Volatile.Read(ref _zugriffe);

        public int Aufloesungen => Volatile.Read(ref _aufloesungen);

        public Action? BeiAufloesung { get; set; }

        public string LoeseVerweiseAuf(string pfad)
        {
            Interlocked.Increment(ref _zugriffe);
            Interlocked.Increment(ref _aufloesungen);
            BeiAufloesung?.Invoke();
            return innen.LoeseVerweiseAuf(pfad);
        }

        public Ablageort Art(string pfad)
        {
            Interlocked.Increment(ref _zugriffe);
            return innen.Art(pfad);
        }

        public bool Schreibprobe(string ordner, CancellationToken frist)
        {
            Interlocked.Increment(ref _zugriffe);
            return innen.Schreibprobe(ordner, frist);
        }
    }
}

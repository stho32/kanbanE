using KanbanE.BL.Ablage;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Ablage;

public sealed class AblageordnerTests
{
    [Test]
    public async Task RechtUndVermerkWerdenVorDemDateisystemGeprueft()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (repository, admin) = await BereiteVorAsync(datenbank.Verbindungszeichenfolge);
        var system = new GestelltesAblagedateisystem();
        var ablage = new Ablageordner(repository, Orte(), system, TimeProvider.System);

        var fremd = await ablage.FestlegenAsync(admin with { IstSuperadmin = false }, "/tmp/ablage");
        Assert.That(fremd.Ausgang, Is.EqualTo(Ablageausgang.RechtFehlt));
        var ungueltig = await ablage.FestlegenAsync(admin, "relativ");
        Assert.That(ungueltig.Ausgang, Is.EqualTo(Ablageausgang.PfadUngueltig));
        Assert.That(system.Zugriffe, Is.Zero);
        Assert.That(await ablage.LiesAsync(), Is.Null);

        Assert.That((await ablage.FestlegenAsync(admin, "/tmp/ablage")).Pfad, Is.EqualTo("/tmp/ablage"));
        var zugriffeNachErfolg = system.Zugriffe;
        var erneut = await ablage.FestlegenAsync(admin, "relativ");
        Assert.That(erneut.Ausgang, Is.EqualTo(Ablageausgang.Abgeschlossen));
        Assert.That(system.Zugriffe, Is.EqualTo(zugriffeNachErfolg));
    }

    [Test]
    public async Task ZweiterInteractorKannZwischenProbeUndVermerkGewinnen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (repository, admin) = await BereiteVorAsync(datenbank.Verbindungszeichenfolge);
        var zweiter = new Ablageordner(repository, Orte(), new GestelltesAblagedateisystem(), TimeProvider.System);
        Ablagefestlegung? gewinner = null;
        var erster = new Ablageordner(repository, Orte(), new GestelltesAblagedateisystem(beiProbe: () =>
        {
            gewinner = zweiter.FestlegenAsync(admin, "/tmp/zweiter").GetAwaiter().GetResult();
        }), TimeProvider.System);

        var ergebnis = await erster.FestlegenAsync(admin, "/tmp/erster");

        Assert.That(gewinner?.Ausgang, Is.EqualTo(Ablageausgang.Festgelegt));
        Assert.That(ergebnis.Ausgang, Is.EqualTo(Ablageausgang.Abgeschlossen));
        Assert.That(await repository.LiesAsync(default), Is.EqualTo("/tmp/zweiter"));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Ablage"), Is.EqualTo(1));
    }

    [TestCase("/opt/geschuetzt/unter", "NichtErlaubt")]
    [TestCase("/tmp/datei\u202E", "PfadUngueltig")]
    public async Task PrueftAufgeloestenPfadVorDemSchreiben(string ziel, string ausgang)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (repository, admin) = await BereiteVorAsync(datenbank.Verbindungszeichenfolge);
        var system = new GestelltesAblagedateisystem(ziel);
        var ablage = new Ablageordner(repository, Orte(), system, TimeProvider.System);

        var ergebnis = await ablage.FestlegenAsync(admin, "/tmp/ablage");

        Assert.That(ergebnis.Ausgang.ToString(), Is.EqualTo(ausgang));
        Assert.That(system.Proben, Is.Zero);
        Assert.That(await ablage.LiesAsync(), Is.Null);
    }

    private static GeschuetzteOrte Orte() => new(false, ["/opt/geschuetzt"], [], []);

    internal static async Task<(AblageRepository Repository, AngemeldeterBenutzer Admin)> BereiteVorAsync(string verbindung)
    {
        await new Einrichtung(new BenutzerRepository(verbindung), new Zufall(), TimeProvider.System)
            .SuperadminFestlegenAsync("korrekt-pferd-42");
        var id = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer"))!;
        return (new AblageRepository(verbindung), new AngemeldeterBenutzer(id, "superadmin", "SA", true, ""));
    }

    private sealed class GestelltesAblagedateisystem(string? ziel = null, Action? beiProbe = null) : IAblagedateisystem
    {
        public int Zugriffe { get; private set; }
        public int Proben { get; private set; }

        public string LoeseVerweiseAuf(string pfad)
        {
            Zugriffe++;
            return ziel ?? pfad;
        }

        public Ablageort Art(string pfad)
        {
            Zugriffe++;
            return Ablageort.Ordner;
        }

        public bool Schreibprobe(string ordner, CancellationToken frist)
        {
            Zugriffe++;
            Proben++;
            beiProbe?.Invoke();
            return true;
        }
    }
}

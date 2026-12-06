using KanbanE.BL.Ablage;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Instanz;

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

        var pfad = Testpfad("ablage");
        var fremd = await ablage.FestlegenAsync(admin with { IstSuperadmin = false }, pfad);
        Assert.That(fremd.Ausgang, Is.EqualTo(Ablageausgang.RechtFehlt));
        var ungueltig = await ablage.FestlegenAsync(admin, "relativ");
        Assert.That(ungueltig.Ausgang, Is.EqualTo(Ablageausgang.PfadUngueltig));
        Assert.That(system.Zugriffe, Is.Zero);
        Assert.That(await ablage.LiesAsync(), Is.Null);

        Assert.That((await ablage.FestlegenAsync(admin, pfad)).Pfad, Is.EqualTo(pfad));
        var zugriffeNachErfolg = system.Zugriffe;
        var erneut = await ablage.FestlegenAsync(admin, "relativ");
        Assert.That(erneut.Ausgang, Is.EqualTo(Ablageausgang.Abgeschlossen));
        Assert.That(system.Zugriffe, Is.EqualTo(zugriffeNachErfolg));
    }

    [Test]
    public async Task EinrichtungFolgtAusschliesslichDemVermerk()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var uhr = TimeProvider.System;
        var einrichtung = new Einrichtung(new BenutzerRepository(verbindung), new Zufall(), uhr);
        var repository = new AblageRepository(verbindung);
        var system = new GestelltesAblagedateisystem();
        var ablage = new Ablageordner(repository, Orte(), system, uhr);
        var stand = new Einrichtungsstand(einrichtung, ablage);

        Assert.That(await stand.LiesAsync(), Is.EqualTo(Einrichtungsschritt.Offen));
        await einrichtung.SuperadminFestlegenAsync("korrekt-pferd-42");
        Assert.That(await stand.LiesAsync(), Is.EqualTo(Einrichtungsschritt.Ablage));

        var id = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer"))!;
        Assert.That(await repository.VermerkeAsync(Testpfad("nicht-angelegter-testordner"), id, uhr.GetUtcNow(), default), Is.True);
        Assert.That(await stand.LiesAsync(), Is.EqualTo(Einrichtungsschritt.Abgeschlossen));
        Assert.That(await stand.LiesAsync(), Is.EqualTo(Einrichtungsschritt.Abgeschlossen));
        Assert.That(system.Zugriffe, Is.Zero);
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
            gewinner = zweiter.FestlegenAsync(admin, Testpfad("zweiter")).GetAwaiter().GetResult();
        }), TimeProvider.System);

        var ergebnis = await erster.FestlegenAsync(admin, Testpfad("erster"));

        Assert.That(gewinner?.Ausgang, Is.EqualTo(Ablageausgang.Festgelegt));
        Assert.That(ergebnis.Ausgang, Is.EqualTo(Ablageausgang.Abgeschlossen));
        Assert.That(await repository.LiesAsync(default), Is.EqualTo(Testpfad("zweiter")));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Ablage"), Is.EqualTo(1));
    }

    [TestCase("geschuetzt/unter", Ablageausgang.NichtErlaubt)]
    [TestCase("datei\u202E", Ablageausgang.PfadUngueltig)]
    public async Task PrueftAufgeloestenPfadVorDemSchreiben(string zielname, Ablageausgang ausgang)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (repository, admin) = await BereiteVorAsync(datenbank.Verbindungszeichenfolge);
        var system = new GestelltesAblagedateisystem(Testpfad(zielname));
        var ablage = new Ablageordner(repository, Orte(), system, TimeProvider.System);

        var ergebnis = await ablage.FestlegenAsync(admin, Testpfad("ablage"));

        Assert.That(ergebnis.Ausgang, Is.EqualTo(ausgang));
        Assert.That(system.Proben, Is.Zero);
        Assert.That(await ablage.LiesAsync(), Is.Null);
    }

    [Test]
    public async Task Wenn_der_superadmin_die_ablage_ansieht_dann_bekommt_er_aktuelle_zeile_zustand_und_fruehere()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (repository, admin) = await BereiteVorAsync(datenbank.Verbindungszeichenfolge);
        var system = new GestelltesAblagedateisystem();
        var ablage = new Ablageordner(repository, Orte(), system, TimeProvider.System);
        await ablage.FestlegenAsync(admin, Testpfad("ablage"));

        var abfrage = await ablage.LiesAuskunftAsync(admin);

        Assert.That(abfrage.Ausgang, Is.EqualTo(Ablageabfrageausgang.Gelesen));
        var auskunft = abfrage.Auskunft!;
        Assert.That((auskunft.Aktuelle.Id, auskunft.Aktuelle.Pfad, auskunft.Aktuelle.FestgelegtVon.Kuerzel), Is.EqualTo((1, Testpfad("ablage"), "sa")));
        Assert.That((auskunft.Zustand.Erreichbar, auskunft.Zustand.Schreibbar), Is.EqualTo((true, true)));
        Assert.That(auskunft.Fruehere.Anzahl, Is.Zero);
    }

    [Test]
    public async Task Wenn_ein_gewoehnlicher_benutzer_die_ablage_ansieht_dann_fehlt_das_recht_ohne_datenbank_und_ohne_dateisystem()
    {
        var system = new GestelltesAblagedateisystem();
        var unerreichbar = new AblageRepository("Server=127.0.0.1,1;Database=gibt-es-nicht;Connect Timeout=1;User Id=x;Password=y");
        var ablage = new Ablageordner(unerreichbar, Orte(), system, TimeProvider.System);
        var mi = new AngemeldeterBenutzer(2, "mi", "MI", false, "", false, null, Zugangsart.Sitzung);

        var abfrage = await ablage.LiesAuskunftAsync(mi);

        Assert.That(abfrage, Is.EqualTo(new Ablageabfrage(Ablageabfrageausgang.RechtFehlt)));
        Assert.That(system.Zugriffe, Is.Zero);
    }

    [Test]
    public async Task Wenn_noch_kein_ordner_festgelegt_ist_dann_meldet_die_auskunft_nicht_festgelegt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (repository, admin) = await BereiteVorAsync(datenbank.Verbindungszeichenfolge);
        var ablage = new Ablageordner(repository, Orte(), new GestelltesAblagedateisystem(), TimeProvider.System);

        var abfrage = await ablage.LiesAuskunftAsync(admin);

        Assert.That(abfrage, Is.EqualTo(new Ablageabfrage(Ablageabfrageausgang.NichtFestgelegt)));
    }

    private static GeschuetzteOrte Orte() => new(OperatingSystem.IsWindows(), [Testpfad("geschuetzt")], [], []);

    private static string Testpfad(string name) => Path.Combine(Path.GetTempPath(), name);

    internal static async Task<(AblageRepository Repository, AngemeldeterBenutzer Admin)> BereiteVorAsync(string verbindung)
    {
        await new Einrichtung(new BenutzerRepository(verbindung), new Zufall(), TimeProvider.System)
            .SuperadminFestlegenAsync("korrekt-pferd-42");
        var id = (int)(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.Benutzer"))!;
        return (new AblageRepository(verbindung), new AngemeldeterBenutzer(id, "superadmin", "SA", true, "", false, null, Zugangsart.Sitzung));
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

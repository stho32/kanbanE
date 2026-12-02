using KanbanE.BL.Ablage;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Ablage;

public sealed class AblageAendernTests
{
    [Test]
    public async Task Wenn_auf_einen_neuen_ordner_gewechselt_wird_dann_ist_er_aktuell_der_alte_abgeloest_und_der_alte_wird_nicht_beruehrt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (ablage, system, admin, verbindung) = await EingerichtetAsync(datenbank);

        var ergebnis = await ablage.AendernAsync(admin, 1, Testpfad("b"));

        Assert.That(ergebnis, Is.EqualTo(new Ablagefestlegung(Ablageausgang.Festgelegt, Testpfad("b"), 2)));
        Assert.That(await ZeilenAsync(verbindung), Is.EqualTo($"1|{Testpfad("a")}|abgeloest;2|{Testpfad("b")}|aktuell"));
        Assert.That(system.BeruehrtePfade, Has.None.EqualTo(Testpfad("a")));
    }

    [Test]
    public async Task Wenn_zurueck_auf_einen_frueheren_ordner_gewechselt_wird_dann_wird_seine_zeile_wieder_aktuell_ohne_neue_zeile()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (ablage, _, admin, verbindung) = await EingerichtetAsync(datenbank);
        await ablage.AendernAsync(admin, 1, Testpfad("b"));

        var zurueck = await ablage.AendernAsync(admin, 2, Testpfad("a") + "/");

        Assert.That(zurueck, Is.EqualTo(new Ablagefestlegung(Ablageausgang.Festgelegt, Testpfad("a"), 1)));
        Assert.That(await ZeilenAsync(verbindung), Is.EqualTo($"1|{Testpfad("a")}|aktuell;2|{Testpfad("b")}|abgeloest"));
    }

    [Test]
    public async Task Wenn_ein_gewoehnlicher_benutzer_aendert_dann_fehlt_das_recht_vor_jeder_pruefung()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (ablage, system, admin, verbindung) = await EingerichtetAsync(datenbank);
        var zugriffeVorher = system.Zugriffe;

        var ergebnis = await ablage.AendernAsync(admin with { IstSuperadmin = false }, 1, "relativ");

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Ablageausgang.RechtFehlt));
        Assert.That(system.Zugriffe, Is.EqualTo(zugriffeVorher));
        Assert.That(await ZeilenAsync(verbindung), Is.EqualTo($"1|{Testpfad("a")}|aktuell"));
    }

    [TestCase(7, "b")]
    [TestCase(7, "relativ")]
    [TestCase(0, "b")]
    [TestCase(-1, "b")]
    public async Task Wenn_bisher_nicht_mehr_der_aktuelle_ordner_ist_dann_inzwischen_geaendert_ohne_dateisystem(int bisher, string ziel)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (ablage, system, admin, verbindung) = await EingerichtetAsync(datenbank);
        var zugriffeVorher = system.Zugriffe;
        var pfad = ziel == "relativ" ? ziel : Testpfad(ziel);

        var ergebnis = await ablage.AendernAsync(admin, bisher, pfad);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Ablageausgang.InzwischenGeaendert));
        Assert.That(system.Zugriffe, Is.EqualTo(zugriffeVorher));
        Assert.That(await ZeilenAsync(verbindung), Is.EqualTo($"1|{Testpfad("a")}|aktuell"));
    }

    [TestCase("a", Ablageausgang.Unveraendert)]
    [TestCase("a/", Ablageausgang.Unveraendert)]
    [TestCase("x/../a", Ablageausgang.Unveraendert)]
    [TestCase("a/x", Ablageausgang.Ineinander)]
    [TestCase("b/y", Ablageausgang.Ineinander)]
    [TestCase("", Ablageausgang.NichtErlaubt)]
    [TestCase("relativ", Ablageausgang.PfadUngueltig)]
    [TestCase("geschuetzt/unter", Ablageausgang.NichtErlaubt)]
    public async Task Wenn_ein_ungeeignetes_ziel_genannt_wird_dann_bleibt_der_ordner_ohne_schreibprobe(string ziel, Ablageausgang ausgang)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (ablage, system, admin, verbindung) = await EingerichtetAsync(datenbank);
        await ablage.AendernAsync(admin, 1, Testpfad("b"));
        await ablage.AendernAsync(admin, 2, Testpfad("a"));
        var probenVorher = system.Proben;
        var pfad = ziel == "relativ" ? ziel : Testpfad(ziel);

        var ergebnis = await ablage.AendernAsync(admin, 1, pfad);

        Assert.That(ergebnis.Ausgang, Is.EqualTo(ausgang));
        Assert.That(system.Proben, Is.EqualTo(probenVorher));
        Assert.That(await ZeilenAsync(verbindung), Is.EqualTo($"1|{Testpfad("a")}|aktuell;2|{Testpfad("b")}|abgeloest"));
    }

    [TestCase("ab")]
    [TestCase("a-neu")]
    [TestCase("bb")]
    public async Task Wenn_ein_nachbar_mit_gleichem_anfang_genannt_wird_dann_wird_er_angenommen(string ziel)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (ablage, _, admin, _) = await EingerichtetAsync(datenbank);
        await ablage.AendernAsync(admin, 1, Testpfad("b"));
        await ablage.AendernAsync(admin, 2, Testpfad("a"));

        var ergebnis = await ablage.AendernAsync(admin, 1, Testpfad(ziel));

        Assert.That(ergebnis, Is.EqualTo(new Ablagefestlegung(Ablageausgang.Festgelegt, Testpfad(ziel), 3)));
    }

    [Test]
    public async Task Wenn_zwei_aenderungen_zwischen_pruefung_und_schreiben_laufen_dann_gewinnt_genau_eine()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (_, _, admin, verbindung) = await EingerichtetAsync(datenbank);
        var repository = new AblageRepository(verbindung);
        var zweiter = new Ablageordner(repository, Orte(), new ZaehlendesAblagedateisystem(), TimeProvider.System);
        Ablagefestlegung? gewinner = null;
        var erster = new Ablageordner(repository, Orte(), new ZaehlendesAblagedateisystem(beiProbe: () =>
        {
            gewinner = zweiter.AendernAsync(admin, 1, Testpfad("c")).GetAwaiter().GetResult();
        }), TimeProvider.System);

        var verlierer = await erster.AendernAsync(admin, 1, Testpfad("b"));

        Assert.That(gewinner?.Ausgang, Is.EqualTo(Ablageausgang.Festgelegt));
        Assert.That(verlierer.Ausgang, Is.EqualTo(Ablageausgang.InzwischenGeaendert));
        Assert.That(await ZeilenAsync(verbindung), Is.EqualTo($"1|{Testpfad("a")}|abgeloest;2|{Testpfad("c")}|aktuell"));
    }

    [Test]
    public async Task Wenn_das_einfuegen_nach_dem_abloesen_scheitert_dann_bleibt_der_alte_ordner_aktuell()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (ablage, _, admin, verbindung) = await EingerichtetAsync(datenbank);
        await Datenbank.FuehreAusAsync(verbindung, """
            CREATE TRIGGER dbo.AblageTestabbruch ON dbo.Ablage
            AFTER INSERT
            AS
            THROW 51000, 'Absichtlicher Abbruch im Test', 1;
            """);

        Assert.ThrowsAsync<SqlException>(async () => await ablage.AendernAsync(admin, 1, Testpfad("b")));

        Assert.That(await ZeilenAsync(verbindung), Is.EqualTo($"1|{Testpfad("a")}|aktuell"));
    }

    [TestCase(49, "neu", Ablageausgang.Festgelegt)]
    [TestCase(50, "neu", Ablageausgang.ZuViele)]
    [TestCase(51, "neu", Ablageausgang.ZuViele)]
    [TestCase(50, "archiv-7", Ablageausgang.Festgelegt)]
    public async Task Wenn_viele_ordner_vermerkt_sind_dann_gilt_die_grenze_50_nur_fuer_neue(int ordner, string ziel, Ablageausgang ausgang)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var (ablage, _, admin, verbindung) = await EingerichtetAsync(datenbank);
        await Datenbank.FuehreAusAsync(verbindung, $"""
            INSERT INTO dbo.Ablage (Pfad, FestgelegtAm, FestgelegtVonBenutzerId, AbgeloestAm, AbgeloestVonBenutzerId)
                 SELECT CONCAT(N'{Testpfad("archiv-")}', n.Nummer), SYSDATETIMEOFFSET(), {admin.Id}, SYSDATETIMEOFFSET(), {admin.Id}
                   FROM (SELECT TOP ({ordner - 1}) ROW_NUMBER() OVER (ORDER BY object_id) AS Nummer FROM sys.all_objects) n;
            """);

        var ergebnis = await ablage.AendernAsync(admin, 1, Testpfad(ziel));

        Assert.That(ergebnis.Ausgang, Is.EqualTo(ausgang));
        var erwarteteZeilen = ordner;
        if (ergebnis.Ausgang == Ablageausgang.Festgelegt && ziel == "neu")
        {
            erwarteteZeilen++;
        }
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Ablage"), Is.EqualTo(erwarteteZeilen));
    }

    private static async Task<(Ablageordner Ablage, ZaehlendesAblagedateisystem System, AngemeldeterBenutzer Admin, string Verbindung)> EingerichtetAsync(
        Testdatenbank datenbank)
    {
        var verbindung = datenbank.Verbindungszeichenfolge;
        var (repository, admin) = await AblageordnerTests.BereiteVorAsync(verbindung);
        var system = new ZaehlendesAblagedateisystem();
        var ablage = new Ablageordner(repository, Orte(), system, TimeProvider.System);
        var festgelegt = await ablage.FestlegenAsync(admin, Testpfad("a"));
        Assert.That(festgelegt.Ausgang, Is.EqualTo(Ablageausgang.Festgelegt));
        system.BeruehrtePfade.Clear();
        return (ablage, system, admin, verbindung);
    }

    private static async Task<string> ZeilenAsync(string verbindung)
    {
        var zeilen = await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CONCAT(Id, '|', Pfad, '|', CASE WHEN AbgeloestAm IS NULL THEN 'aktuell' ELSE 'abgeloest' END), ';') WITHIN GROUP (ORDER BY Id)
              FROM dbo.Ablage
            """);
        return (string)zeilen!;
    }

    private static GeschuetzteOrte Orte() => new(OperatingSystem.IsWindows(), [Testpfad("geschuetzt")], [], []);

    private static string Testpfad(string name) => Path.TrimEndingDirectorySeparator(Path.Combine(Path.GetTempPath(), "ablage-aendern", name));

    private sealed class ZaehlendesAblagedateisystem(Action? beiProbe = null) : IAblagedateisystem
    {
        public int Zugriffe { get; private set; }
        public int Proben { get; private set; }
        public List<string> BeruehrtePfade { get; } = [];

        public string LoeseVerweiseAuf(string pfad)
        {
            Zugriffe++;
            return pfad;
        }

        public Ablageort Art(string pfad)
        {
            Zugriffe++;
            BeruehrtePfade.Add(pfad);
            return Ablageort.Ordner;
        }

        public bool Schreibprobe(string ordner, CancellationToken frist)
        {
            Zugriffe++;
            Proben++;
            BeruehrtePfade.Add(ordner);
            beiProbe?.Invoke();
            return true;
        }
    }
}

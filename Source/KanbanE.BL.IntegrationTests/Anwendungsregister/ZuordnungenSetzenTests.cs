using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using static KanbanE.BL.IntegrationTests.Anwendungsregister.Zuordnungswelt;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0662 (R00057 K3, K4; Angriffsmatrix I0202 A1, A2, B4, B5, H1): Recht, Regeln und Protokoll beim Setzen der Zuordnungen.
[TestFixture]
public sealed class ZuordnungenSetzenTests
{
    [Test]
    public async Task K3_Wenn_der_Superadmin_die_Liste_setzt_dann_antwortet_die_Leseform_und_das_Protokoll_nennt_nur_Kuerzel_und_Anzahl()
    {
        await using var welt = await AnlegenAsync();
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var setzen = new ZuordnungenSetzen(new ZuordnungRepository(welt.Verbindung), logger);

        var ergebnis = await setzen.SetzeAsync(welt.Welt.Superadmin, "kd",
            [Eintrag("gitnas", "MarkePfad203.git", true), Eintrag("github", "MarkePfad203.git", false)]);

        Assert.That(ergebnis.Fehlercode, Is.Null);
        Assert.That(ergebnis.Anwendung!.KlonAdresse, Is.EqualTo("ssh://gitnas/srv/git/MarkePfad203.git"));
        Assert.That(ergebnis.Anwendung.Remotes.Select(zuordnung => zuordnung.Remote), Is.EqualTo(new[] { "github", "gitnas" }));
        Assert.That(protokoll.Zeilen.Select(zeile => zeile.RenderMessage()),
            Is.EqualTo(new[] { $"anwendung.remotes-gesetzt kuerzel=\"kd\" anzahl=2 benutzerId={welt.Welt.Superadmin.Id}" }), "H1: weder Pfad noch Basis");
    }

    [Test]
    public async Task A1_Wenn_Mi_oder_ein_Key_setzt_dann_gibt_es_kein_Recht_vor_den_Regeln_und_nichts_aendert_sich()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true));
        var vorher = await welt.GespeicherteAsync();
        var setzen = welt.Setzen();
        var keyDesSuperadmins = welt.Welt.Superadmin with { Zugang = Zugangsart.Key };

        foreach (var benutzer in new[] { welt.Welt.Mi, keyDesSuperadmins })
        {
            Assert.That((await setzen.SetzeAsync(benutzer, "kd", [Eintrag("github", "a.git", true)])).Fehlercode, Is.EqualTo("recht.fehlt"));
            Assert.That((await setzen.SetzeAsync(benutzer, "ungültig!", [Eintrag("xx", "../a", false)])).Fehlercode, Is.EqualTo("recht.fehlt"), "Recht vor Regeln");
        }

        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task K4_Wenn_die_Liste_die_Regeln_verletzt_dann_kommt_der_Grund_und_kd_behaelt_beide_Zuordnungen()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true), Eintrag("github", "kanbanD.git", false));
        var vorher = await welt.GespeicherteAsync();
        var gitnasZweimal = new[] { Eintrag("gitnas", "a.git", true), Eintrag("gitnas", "b.git", false) };

        (string Anwendung, Zuordnungseingabe[] Liste, string Code)[] faelle =
        [
            ("kd", [Eintrag("gitnas", "a.git", true), Eintrag("github", "a.git", true)], "anwendung.klonquelle-ungueltig"),
            ("kd", [Eintrag("gitnas", "a.git", false)], "anwendung.klonquelle-ungueltig"),
            ("kd", [Eintrag("gitnas", "../x", true)], "anwendung.pfad-ungueltig"),
            ("kd", [Eintrag("gitnas", "/x", true)], "anwendung.pfad-ungueltig"),
            ("kd", [Eintrag("gitnas", "-oProxyCommand=x", true)], "anwendung.pfad-ungueltig"),
            ("kd", gitnasZweimal, "anwendung.remote-doppelt"),
            ("kd", [Eintrag("xx", "a.git", true)], "anwendung.remote-unbekannt"),
            ("kd", [Eintrag("GITNAS", "a.git", true)], "anwendung.remote-unbekannt"),
            ("kd", [Eintrag("gitnas\n", "a.git", true)], "anwendung.remote-unbekannt"),
            ("zz", [Eintrag("gitnas", "a.git", true)], "anwendung.unbekannt"),
            ("KD", [Eintrag("gitnas", "a.git", true)], "anwendung.kuerzel-ungueltig"),
            ("kd", [.. Enumerable.Range(0, 21).Select(nummer => Eintrag($"r{nummer}", "a.git", nummer == 0))], "anwendung.zuordnungen-zu-viele")
        ];
        foreach (var (anwendung, liste, code) in faelle)
        {
            var ergebnis = await welt.Setzen().SetzeAsync(welt.Welt.Superadmin, anwendung, liste);
            Assert.That(ergebnis.Fehlercode, Is.EqualTo(code), $"{anwendung} {code}");
            Assert.That(ergebnis.Anwendung, Is.Null);
        }

        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(vorher), "kd behält beide Zuordnungen");
        var pfad200 = new string('a', 99) + "/" + new string('b', 100);
        Assert.That((await welt.SetzeAsync("kd", Eintrag("gitnas", pfad200, true))).Fehlercode, Is.Null, "genau 200 Zeichen");
        Assert.That((await welt.SetzeAsync("kd", Eintrag("gitnas", pfad200 + "c", true))).Fehlercode, Is.EqualTo("anwendung.pfad-ungueltig"), "201");
    }

    [Test]
    public async Task B4_Wenn_die_Liste_ueber_der_Obergrenze_liegt_dann_wird_sie_abgewiesen_ohne_die_Datenbank_zu_fragen()
    {
        await using var welt = await AnlegenAsync();
        using var zaehler = new Abfragezaehler(welt.Verbindung);
        var vorher = zaehler.Messe();

        var ergebnis = await welt.SetzeAsync("kd", [.. Enumerable.Range(0, 800).Select(nummer => Eintrag($"r{nummer}", "a.git", nummer == 0))]);

        Assert.That(ergebnis.Fehlercode, Is.EqualTo("anwendung.zuordnungen-zu-viele"));
        Assert.That(Abfragezaehler.Unterschied(vorher, zaehler.Messe()).Values, Is.All.Zero);
    }

    [Test]
    public async Task K3_Wenn_danach_der_Name_der_Anwendung_ueber_den_bestehenden_Weg_geaendert_wird_dann_bleiben_die_Zuordnungen()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true));
        var pflege = new KanbanE.BL.Anwendungsregister.AnwendungsregisterPflegen(welt.Anwendungen, new GestellteUhr(DateTimeOffset.UnixEpoch), Logger.None);

        var geaendert = await pflege.AendernAsync(welt.Welt.Superadmin, "kd", "kanbanD neu", null);

        Assert.That(geaendert.Fehlercode, Is.Null);
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>gitnas:kanbanD.git:1" }));
    }

    private sealed class Protokollprobe : ILogEventSink
    {
        public List<LogEvent> Zeilen { get; } = [];

        public void Emit(LogEvent logEvent) => Zeilen.Add(logEvent);
    }
}

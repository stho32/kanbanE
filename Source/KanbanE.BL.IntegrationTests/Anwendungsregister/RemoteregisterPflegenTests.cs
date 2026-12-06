using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0655 (R00056 K1–K5; Angriffsmatrix I0202 A1, A2, H1, H2): Recht, Regeln, Speichern und Protokoll der Remotes, ohne Namen und Basis im Protokoll.
[TestFixture]
public sealed class RemoteregisterPflegenTests
{
    private static readonly AngemeldeterBenutzer Superadmin = new(1, "superadmin", "sa", true, "", false, null, Zugangsart.Sitzung);
    private static readonly AngemeldeterBenutzer SuperadminMitKey = Superadmin with { Zugang = Zugangsart.Key };
    private static readonly AngemeldeterBenutzer Mi = new(2, "mi", "mi", false, "", false, null, Zugangsart.Sitzung);
    private const string Marke = "MarkeBasis203";

    [Test]
    public async Task Wenn_der_Superadmin_pflegt_dann_speichert_er_und_das_Protokoll_nennt_nur_Kuerzel_und_Benutzer()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new RemoteregisterPflegen(repository, new GestellteUhr(Jetzt), logger);
        var auskunft = new Remoteauskunft(repository);

        var angelegt = await pflege.AnlegenAsync(Superadmin, "gitnas", " GitNAS ", $"ssh://gitnas/{Marke}/");
        Assert.That(angelegt.Remote, Is.EqualTo(new GitRemoteeingabe("gitnas", "GitNAS", $"ssh://gitnas/{Marke}/")), "der Name wird getrimmt");
        var geaendert = await pflege.AendernAsync(Superadmin, "gitnas", "nas", "GitNAS", "ssh://gitnas2/git/");
        Assert.That(geaendert.Remote, Is.EqualTo(new GitRemoteeingabe("nas", "GitNAS", "ssh://gitnas2/git/")), "auch das Kürzel ändert sich");
        Assert.That(await Liste(auskunft), Is.EqualTo(new[] { new GitRemote("nas", "GitNAS", "ssh://gitnas2/git/") }));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT GeaendertAm FROM dbo.GitRemote;"), Is.EqualTo(Jetzt));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT GeaendertVonBenutzerId FROM dbo.GitRemote;"), Is.EqualTo(1));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "nas")).Fehlercode, Is.Null);
        Assert.That(await Liste(auskunft), Is.Empty);

        Assert.That(protokoll.Zeilen.Select(zeile => zeile.RenderMessage()), Is.EqualTo(new[]
        {
            "remote.angelegt kuerzel=\"gitnas\" benutzerId=1",
            "remote.geaendert kuerzel=\"nas\" benutzerId=1",
            "remote.entfernt kuerzel=\"nas\" benutzerId=1"
        }), "H1: kein Name, keine Basis, keine Marke");
    }

    [Test]
    public async Task Wenn_eine_Basis_abgewiesen_wird_dann_nennt_das_Protokoll_Grund_und_Laenge_aber_nie_den_Wert()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new RemoteregisterPflegen(repository, new GestellteUhr(Jetzt), logger);
        var mitPasswort = $"https://user:{Marke}@github.com/o/";
        var fremd = $"ext::sh -c {Marke}";

        Assert.That((await pflege.AnlegenAsync(Superadmin, "github", "GitHub", mitPasswort)).Fehlercode, Is.EqualTo("remote.basis-zugangsdaten"));
        Assert.That((await pflege.AnlegenAsync(Superadmin, "github", "GitHub", fremd)).Fehlercode, Is.EqualTo("remote.basis-ungueltig"));
        Assert.That((await pflege.AnlegenAsync(Superadmin, "github", "GitHub", new string('x', 16000))).Fehlercode, Is.EqualTo("remote.basis-ungueltig"));
        Assert.That((await pflege.AendernAsync(Superadmin, "github", "github", "GitHub", mitPasswort)).Fehlercode, Is.EqualTo("remote.basis-zugangsdaten"));

        var zeilen = protokoll.Zeilen.Select(zeile => zeile.RenderMessage()).ToArray();
        Assert.That(zeilen, Is.EqualTo(new[]
        {
            $"remote.abgewiesen grund=\"remote.basis-zugangsdaten\" laenge={mitPasswort.Length}",
            $"remote.abgewiesen grund=\"remote.basis-ungueltig\" laenge={fremd.Length}",
            "remote.abgewiesen grund=\"remote.basis-ungueltig\" laenge=16000",
            $"remote.abgewiesen grund=\"remote.basis-zugangsdaten\" laenge={mitPasswort.Length}"
        }));
        Assert.That(string.Concat(zeilen), Does.Not.Contain(Marke), "H2");
        Assert.That(await Liste(new Remoteauskunft(repository)), Is.Empty, "nichts gespeichert");
    }

    [Test]
    public async Task Wenn_Mi_oder_ein_Key_pflegt_dann_gibt_es_kein_Recht_und_nichts_aendert_sich()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new RemoteregisterPflegen(repository, new GestellteUhr(Jetzt), logger);
        await pflege.AnlegenAsync(Superadmin, "gitnas", "GitNAS", "ssh://gitnas/srv/git/");
        var vorher = await Liste(new Remoteauskunft(repository));
        var zeilenVorher = protokoll.Zeilen.Count;

        foreach (var benutzer in new[] { Mi, SuperadminMitKey })
        {
            Assert.That((await pflege.AnlegenAsync(benutzer, "ungueltig!", "x", "x")).Fehlercode, Is.EqualTo("recht.fehlt"), "Recht vor Regeln");
            Assert.That((await pflege.AendernAsync(benutzer, "gitnas", "gitnas", "Neu", "ssh://anders/")).Fehlercode, Is.EqualTo("recht.fehlt"));
            Assert.That((await pflege.EntfernenAsync(benutzer, "gitnas")).Fehlercode, Is.EqualTo("recht.fehlt"));
        }

        Assert.That(await Liste(new Remoteauskunft(repository)), Is.EqualTo(vorher));
        Assert.That(protokoll.Zeilen, Has.Count.EqualTo(zeilenVorher), "der Endpunkt protokolliert die Abweisung des Rechts, nicht diese Stelle");
    }

    [Test]
    public async Task Wenn_Werte_oder_Handlungsziel_nicht_stimmen_dann_nennt_die_Abweisung_den_Grund_und_das_Register_bleibt()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        var pflege = new RemoteregisterPflegen(repository, new GestellteUhr(Jetzt), Logger.None);
        await pflege.AnlegenAsync(Superadmin, "gitnas", "GitNAS", "ssh://gitnas/srv/git/");
        await pflege.AnlegenAsync(Superadmin, "github", "GitHub", "git@github.com:organisation/");
        var vorher = await Liste(new Remoteauskunft(repository));

        Assert.That((await pflege.AnlegenAsync(Superadmin, "GITNAS", "x", "ssh://x/")).Fehlercode, Is.EqualTo("remote.kuerzel-ungueltig"));
        Assert.That((await pflege.AnlegenAsync(Superadmin, "gl", " ", "ssh://x/")).Fehlercode, Is.EqualTo("remote.name-ungueltig"));
        Assert.That((await pflege.AnlegenAsync(Superadmin, "gitnas", "Anderes", "ssh://x/")).Fehlercode, Is.EqualTo("remote.kuerzel-vergeben"));
        Assert.That((await pflege.AnlegenAsync(Superadmin, "gl", "GITNAS", "ssh://x/")).Fehlercode, Is.EqualTo("remote.name-vergeben"));
        Assert.That((await pflege.AendernAsync(Superadmin, "xx", "xx", "Neu", "ssh://x/")).Fehlercode, Is.EqualTo("remote.unbekannt"));
        Assert.That((await pflege.AendernAsync(Superadmin, "GITNAS", "gitnas", "Neu", "ssh://x/")).Fehlercode, Is.EqualTo("remote.kuerzel-ungueltig"), "das bisherige");
        Assert.That((await pflege.AendernAsync(Superadmin, "gitnas", "github", "GitNAS", "ssh://x/")).Fehlercode, Is.EqualTo("remote.kuerzel-vergeben"));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "xx")).Fehlercode, Is.EqualTo("remote.unbekannt"));
        Assert.That((await pflege.EntfernenAsync(Superadmin, "gitnas ")).Fehlercode, Is.EqualTo("remote.kuerzel-ungueltig"));

        Assert.That(await Liste(new Remoteauskunft(repository)), Is.EqualTo(vorher));
    }

    private static async Task<GitRemote[]> Liste(Remoteauskunft auskunft) => [.. await auskunft.LiesAsync()];

    private sealed class Protokollprobe : ILogEventSink
    {
        public List<LogEvent> Zeilen { get; } = [];

        public void Emit(LogEvent logEvent) => Zeilen.Add(logEvent);
    }
}

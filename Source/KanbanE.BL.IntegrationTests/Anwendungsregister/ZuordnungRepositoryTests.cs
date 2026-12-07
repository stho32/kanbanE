using KanbanE.BL.Anwendungsregister.Remotes;
using static KanbanE.BL.IntegrationTests.Anwendungsregister.Zuordnungswelt;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0659 (R00057 K3, K4; Angriffsmatrix I0202 W2, W3): die Liste einer Anwendung wird als Ganzes ersetzt, unter der Sperre, ohne Mischung.
[TestFixture]
public sealed class ZuordnungRepositoryTests
{
    [Test]
    public async Task Wenn_eine_Liste_gesetzt_wird_dann_ersetzt_sie_die_alte_ganz_und_eine_leere_Liste_loescht_alle()
    {
        await using var welt = await AnlegenAsync();
        var repository = new ZuordnungRepository(welt.Verbindung);

        var erste = await repository.SetzeAsync("kd", [Eintrag("gitnas", "kanbanD.git", true), Eintrag("github", "kanbanD.git", false)]);
        Assert.That(erste.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg));
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>github:kanbanD.git:0", "kd>gitnas:kanbanD.git:1" }));

        var zweite = await repository.SetzeAsync("kd", [Eintrag("github", "o/kd.git", true)]);
        Assert.That(zweite.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg));
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>github:o/kd.git:1" }), "genau diese Zeile, die alten sind weg");

        var leer = await repository.SetzeAsync("kd", []);
        Assert.That(leer.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg));
        Assert.That(await welt.GespeicherteAsync(), Is.Empty);
        Assert.That(leer.Anwendung!.Remotes, Is.Empty);
        Assert.That(leer.Anwendung.KlonAdresse, Is.Null);
    }

    [Test]
    public async Task Wenn_ein_Remote_unbekannt_oder_die_Anwendung_unbekannt_ist_dann_bleibt_der_Bestand_unveraendert()
    {
        await using var welt = await AnlegenAsync();
        var repository = new ZuordnungRepository(welt.Verbindung);
        await repository.SetzeAsync("kd", [Eintrag("gitnas", "kanbanD.git", true)]);
        await repository.SetzeAsync("gw", [Eintrag("github", "gw.git", true)]);
        var vorher = await welt.GespeicherteAsync();

        var unbekannterRemote = await repository.SetzeAsync("kd", [Eintrag("github", "a.git", true), Eintrag("xx", "b.git", false)]);
        var unbekannteAnwendung = await repository.SetzeAsync("zz", [Eintrag("github", "a.git", true)]);
        var abgeloest = await repository.SetzeAsync("kd ", [Eintrag("github", "a.git", true)]);

        Assert.That(unbekannterRemote.Ausgang, Is.EqualTo(Zuordnungsausgang.RemoteUnbekannt));
        Assert.That(unbekannteAnwendung.Ausgang, Is.EqualTo(Zuordnungsausgang.AnwendungUnbekannt));
        Assert.That(abgeloest.Ausgang, Is.EqualTo(Zuordnungsausgang.AnwendungUnbekannt), "das Kürzel mit Leerzeichen trifft nie kd");
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_ein_Remote_waehrend_des_Zuordnens_umbenannt_wird_dann_haengt_die_Zuordnung_an_dem_Remote_der_beim_Aufloesen_galt()
    {
        await using var welt = await AnlegenAsync();
        Task<Remoteausgang>? umbenennen = null;
        var repository = new ZuordnungRepository(welt.Verbindung, async _ =>
        {
            umbenennen = welt.Remotes.AendernAsync("gitnas", Gitnas with { Kuerzel = "nas" }, 1, DateTimeOffset.UnixEpoch);
            await Task.Delay(300);
            Assert.That(umbenennen.IsCompleted, Is.False, "das Umbenennen wartet auf die Sperre des Zuordnens");
        }, null);

        var stand = await repository.SetzeAsync("kd", [Eintrag("gitnas", "kanbanD.git", true)]);

        Assert.That(stand.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg));
        Assert.That(await umbenennen!, Is.EqualTo(Remoteausgang.Erfolg));
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>nas:kanbanD.git:1" }), "derselbe Remote, jetzt unter dem neuen Kürzel");
        var nachher = await welt.Anwendungen.LiesAnsichtAsync("kd");
        Assert.That(nachher!.KlonAdresse, Is.EqualTo("ssh://gitnas/srv/git/kanbanD.git"));
    }

    [Test]
    public async Task Wenn_ein_Remote_umbenannt_und_der_alte_Name_neu_vergeben_wurde_dann_trifft_das_Zuordnen_nie_den_umbenannten()
    {
        await using var welt = await AnlegenAsync();
        await welt.Remotes.AendernAsync("gitnas", Gitnas with { Kuerzel = "nas" }, 1, DateTimeOffset.UnixEpoch);
        await welt.Remotes.AnlegenAsync(new("gitnas", "Zweites GitNAS", "ssh://gitnas-zwei/git/"), 1, DateTimeOffset.UnixEpoch);

        var stand = await new ZuordnungRepository(welt.Verbindung).SetzeAsync("kd", [Eintrag("gitnas", "kanbanD.git", true)]);

        Assert.That(stand.Anwendung!.KlonAdresse, Is.EqualTo("ssh://gitnas-zwei/git/kanbanD.git"), "das Kürzel wird beim Setzen aufgelöst, nicht früher");
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>gitnas:kanbanD.git:1" }));
    }

    [Test]
    public async Task M2_Wenn_der_gesehene_Remote_nicht_mehr_der_ist_den_das_Kuerzel_heute_trifft_dann_ist_die_Liste_abgewiesen_und_der_Bestand_unveraendert()
    {
        await using var welt = await AnlegenAsync();
        var repository = new ZuordnungRepository(welt.Verbindung);
        var gesehen = new Remotestand(Github.Name, Github.Basis);
        Assert.That((await repository.SetzeAsync("gw", [Eintrag("github", "gw.git", true) with { Gesehen = gesehen }])).Ausgang,
            Is.EqualTo(Zuordnungsausgang.Erfolg), "Positivkontrolle: der Remote ist derselbe");
        await welt.Remotes.AendernAsync("github", Github with { Kuerzel = "github2" }, 1, DateTimeOffset.UnixEpoch);
        await welt.Remotes.AnlegenAsync(new("github", "Fremdes GitHub", "ssh://fremd/git/"), 1, DateTimeOffset.UnixEpoch);
        var vorher = await welt.GespeicherteAsync();

        var neuerRemote = await repository.SetzeAsync("kd", [Eintrag("github", "kd.git", true) with { Gesehen = gesehen }]);
        var nurName = await repository.SetzeAsync("kd", [Eintrag("github", "kd.git", true) with { Gesehen = gesehen with { Basis = "ssh://fremd/git/" } }]);

        Assert.That(neuerRemote.Ausgang, Is.EqualTo(Zuordnungsausgang.RemoteGeaendert), "das Kürzel trifft heute einen anderen Remote");
        Assert.That(nurName.Ausgang, Is.EqualTo(Zuordnungsausgang.RemoteGeaendert), "ein gleiches Teilstück genügt nicht: Name und Basis müssen beide stimmen");
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(vorher), "nichts gespeichert");
        var bewusst = await repository.SetzeAsync("kd", [Eintrag("github", "kd.git", true) with { Gesehen = new Remotestand("Fremdes GitHub", "ssh://fremd/git/") }]);
        Assert.That(bewusst.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg), "nach bewusster Auswahl des neuen Remotes");
        Assert.That(bewusst.Anwendung!.KlonAdresse, Is.EqualTo("ssh://fremd/git/kd.git"));
    }

    [Test]
    public async Task Wenn_zwei_Listen_fuer_dieselbe_Anwendung_gleichzeitig_kommen_dann_gewinnt_die_zweite_ganz_und_es_gibt_genau_eine_Klonquelle()
    {
        await using var welt = await AnlegenAsync();
        Task<Zuordnungsstand>? zweite = null;
        var repository = new ZuordnungRepository(welt.Verbindung, null, async _ =>
        {
            zweite = new ZuordnungRepository(welt.Verbindung).SetzeAsync("kd", [Eintrag("github", "zwei.git", true)]);
            await Task.Delay(300);
            Assert.That(zweite.IsCompleted, Is.False, "die zweite wartet zwischen Löschen und Einfügen der ersten");
        });

        var erste = await repository.SetzeAsync("kd", [Eintrag("gitnas", "eins.git", true), Eintrag("github", "eins.git", false)]);
        var danach = await zweite!;

        Assert.That(erste.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg));
        Assert.That(danach.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg), "weder 2601 am Index der Klonquelle noch ein 500");
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>github:zwei.git:1" }), "genau eine der beiden Listen, nie eine Mischung");
    }

    [Test]
    public async Task Wenn_zwei_Anwendungen_dieselben_Remotes_in_gleicher_Folge_sperren_dann_gibt_es_keine_Verklemmung()
    {
        await using var welt = await AnlegenAsync();
        var liste = new[] { Eintrag("github", "x.git", true), Eintrag("gitnas", "x.git", false) };
        var umgekehrt = new[] { Eintrag("gitnas", "y.git", true), Eintrag("github", "y.git", false) };

        var laeufe = Enumerable.Range(0, 10).SelectMany(_ => new[]
        {
            new ZuordnungRepository(welt.Verbindung).SetzeAsync("kd", liste), new ZuordnungRepository(welt.Verbindung).SetzeAsync("gw", umgekehrt)
        }).ToArray();
        var staende = await Task.WhenAll(laeufe);

        Assert.That(staende.Select(stand => stand.Ausgang), Is.All.EqualTo(Zuordnungsausgang.Erfolg), "keine Verklemmung 1205, kein 500");
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[]
        {
            "gw>github:y.git:0", "gw>gitnas:y.git:1", "kd>github:x.git:1", "kd>gitnas:x.git:0"
        }));
    }
}

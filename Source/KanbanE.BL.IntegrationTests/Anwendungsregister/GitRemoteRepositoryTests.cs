using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0654 (R00056 K1, K2, K4; Angriffsmatrix I0202 W6, W7): das Register der Remotes gegen SQL Server — binäre Kürzel, Eindeutigkeit von Kürzel
// und Name, Obergrenze 20 unter der Sperre, Ändern über die Id.
[TestFixture]
public sealed class GitRemoteRepositoryTests
{
    internal static readonly GitRemoteeingabe Gitnas = new("gitnas", "GitNAS", "ssh://gitnas/srv/git/");
    internal static readonly GitRemoteeingabe Github = new("github", "GitHub", "git@github.com:organisation/");

    [Test]
    public async Task Wenn_Remotes_angelegt_werden_dann_liest_SQL_sie_verlustfrei_binaer_nach_Kuerzel_geordnet()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        Assert.That(await repository.LiesAsync(), Is.Empty);

        Assert.That(await repository.AnlegenAsync(Gitnas, 1, Jetzt), Is.EqualTo(Remoteausgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(Github, 1, Jetzt), Is.EqualTo(Remoteausgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(new("10", "Zehn", "https://example.com/z/"), 1, Jetzt), Is.EqualTo(Remoteausgang.Erfolg));

        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[]
        {
            new GitRemote("10", "Zehn", "https://example.com/z/"), new GitRemote("github", "GitHub", "git@github.com:organisation/"),
            new GitRemote("gitnas", "GitNAS", "ssh://gitnas/srv/git/")
        }));
    }

    [Test]
    public async Task Wenn_Kuerzel_oder_Name_vergeben_sind_dann_unterscheidet_SQL_beide_und_der_Bestand_bleibt()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        Assert.That(await repository.AnlegenAsync(Gitnas, 1, Jetzt), Is.EqualTo(Remoteausgang.Erfolg));

        Assert.That(await repository.AnlegenAsync(Gitnas, 1, Jetzt), Is.EqualTo(Remoteausgang.KuerzelVergeben));
        Assert.That(await repository.AnlegenAsync(Github with { Name = "GITNAS" }, 1, Jetzt), Is.EqualTo(Remoteausgang.NameVergeben));
        Assert.That(await repository.AnlegenAsync(Github with { Name = "UQ_GitRemote_Kuerzel" }, 1, Jetzt), Is.EqualTo(Remoteausgang.Erfolg),
            "ein Name, der wie ein Schlüsselname aussieht, ist nur ein Name");
        Assert.That(await repository.AnlegenAsync(new("xx", "UQ_GitRemote_Kuerzel", "https://x.example/"), 1, Jetzt), Is.EqualTo(Remoteausgang.NameVergeben),
            "W4: die Meldung nennt den doppelten Namen in Klammern, verletzt ist der Index des Namens");
        Assert.That((await repository.LiesAsync()).Select(remote => remote.Kuerzel), Is.EqualTo(new[] { "github", "gitnas" }));
    }

    [Test]
    public async Task Wenn_20_Remotes_bestehen_dann_wird_der_21_abgewiesen()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        await Lege19RemotesAnAsync(repository);

        Assert.That(await repository.AnlegenAsync(Gitnas, 1, Jetzt), Is.EqualTo(Remoteausgang.Erfolg), "der 20.");
        Assert.That(await repository.AnlegenAsync(Github, 1, Jetzt), Is.EqualTo(Remoteausgang.ZuViele), "der 21.");
        Assert.That(await repository.LiesAsync(), Has.Count.EqualTo(20));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Zaehlen_und_Einfuegen_ueberlappen_dann_haelt_SQL_die_Sperre_und_der_zweite_wird_abgewiesen(bool beiDerObergrenze)
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new GitRemoteRepository(verbindung);
        var zweiter = Gitnas with { Name = "Anderer Name" };
        var erwartet = Remoteausgang.KuerzelVergeben;
        var anzahl = 1;
        if (beiDerObergrenze)
        {
            await Lege19RemotesAnAsync(repository);
            zweiter = Github;
            erwartet = Remoteausgang.ZuViele;
            anzahl = 20;
        }

        var gezaehlt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var fortsetzen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pausiert = new GitRemoteRepository(verbindung, ct =>
        {
            gezaehlt.SetResult();
            return fortsetzen.Task.WaitAsync(ct);
        });
        var ersterLauf = pausiert.AnlegenAsync(Gitnas, 1, Jetzt);
        Task<Remoteausgang> zweiterLauf;
        try
        {
            var naechster = await Task.WhenAny(ersterLauf, gezaehlt.Task).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(naechster, Is.SameAs(gezaehlt.Task), "die Transaktion steht nach dem Zählen am Haken");
            zweiterLauf = repository.AnlegenAsync(zweiter, 1, Jetzt);
            await Task.Delay(300);
            Assert.That(zweiterLauf.IsCompleted, Is.False, "der zweite wartet auf die Sperre, statt zu überholen");
        }
        finally
        {
            fortsetzen.TrySetResult();
            await ersterLauf;
        }

        Assert.That(await ersterLauf, Is.EqualTo(Remoteausgang.Erfolg));
        Assert.That(await zweiterLauf, Is.EqualTo(erwartet), "weder 2627 noch eine Ausnahme");
        Assert.That(await repository.LiesAsync(), Has.Count.EqualTo(anzahl));
    }

    [Test]
    public async Task Wenn_die_Basis_geaendert_wird_dann_schreibt_SQL_genau_eine_Zeile_und_das_Kuerzel_behaelt_die_Id()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new GitRemoteRepository(verbindung);
        await repository.AnlegenAsync(Gitnas, 1, Jetzt);
        await repository.AnlegenAsync(Github, 1, Jetzt);
        const string stand = "SELECT STRING_AGG(CONCAT(Id, '|', Kuerzel, '|', Basis, '|', GeaendertAm), ';') WITHIN GROUP (ORDER BY Id) FROM dbo.GitRemote;";
        var zeitenVorher = (string)(await Datenbank.LiesWertAsync(verbindung, "SELECT STRING_AGG(CONCAT(Kuerzel, '|', GeaendertAm), ';') WITHIN GROUP (ORDER BY Id) FROM dbo.GitRemote;"))!;
        var idVorher = await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.GitRemote WHERE Kuerzel = 'gitnas';");
        var spaeter = Jetzt.AddHours(1);

        Assert.That(await repository.AendernAsync("gitnas", Gitnas with { Basis = "ssh://gitnas2/git/" }, 1, spaeter), Is.EqualTo(Remoteausgang.Erfolg));
        var geaendert = (string)(await Datenbank.LiesWertAsync(verbindung,
            "SELECT STRING_AGG(CONCAT(Kuerzel, '|', GeaendertAm), ';') WITHIN GROUP (ORDER BY Id) FROM dbo.GitRemote;"))!;
        var vorherZeilen = zeitenVorher.Split(';');
        var nachherZeilen = geaendert.Split(';');
        Assert.That(nachherZeilen.Zip(vorherZeilen).Count(paar => paar.First != paar.Second), Is.EqualTo(1), "genau eine Zeile hat sich geändert");
        Assert.That(nachherZeilen[1], Is.EqualTo(vorherZeilen[1]), "github unberührt");

        Assert.That(await repository.AendernAsync("gitnas", Gitnas with { Kuerzel = "nas", Basis = "ssh://gitnas2/git/" }, 1, spaeter), Is.EqualTo(Remoteausgang.Erfolg));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, "SELECT Id FROM dbo.GitRemote WHERE Kuerzel = 'nas';"), Is.EqualTo(idVorher), "die Id bleibt");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.GitRemote WHERE Kuerzel = 'gitnas';"), Is.Zero);
        Assert.That(await repository.AendernAsync("gitnas", Gitnas, 1, spaeter), Is.EqualTo(Remoteausgang.Unbekannt), "das alte Kürzel ist unbekannt");
        Assert.That(await repository.AendernAsync("nas", Gitnas with { Kuerzel = "github" }, 1, spaeter), Is.EqualTo(Remoteausgang.KuerzelVergeben), "W7");
        Assert.That(await repository.AendernAsync("nas", Gitnas with { Kuerzel = "nas", Name = "GITHUB" }, 1, spaeter), Is.EqualTo(Remoteausgang.NameVergeben));
        Assert.That((await repository.LiesAsync()).Select(remote => (remote.Kuerzel, remote.Name)), Is.EqualTo(new[] { ("github", "GitHub"), ("nas", "GitNAS") }));
        Assert.That(stand, Is.Not.Empty);
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_mit_Leerzeichen_oder_Grossbuchstaben_kommt_dann_trifft_es_nie_einen_anderen_Remote()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        await repository.AnlegenAsync(Gitnas, 1, Jetzt);

        foreach (var kuerzel in new[] { "gitnas ", "GITNAS", "gitnas  " })
        {
            Assert.That(await repository.AendernAsync(kuerzel, Github, 1, Jetzt), Is.EqualTo(Remoteausgang.Unbekannt), $"„{kuerzel}“");
            Assert.That((await repository.EntfernenAsync(kuerzel)).Ausgang, Is.EqualTo(Remoteausgang.Unbekannt), $"„{kuerzel}“");
        }

        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { new GitRemote("gitnas", "GitNAS", "ssh://gitnas/srv/git/") }));
    }

    [Test]
    public async Task Wenn_ein_Remote_entfernt_wird_dann_ist_er_weg_und_ein_unbekannter_ist_unbekannt()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new GitRemoteRepository(datenbank.Verbindungszeichenfolge);
        await repository.AnlegenAsync(Gitnas, 1, Jetzt);
        await repository.AnlegenAsync(Github, 1, Jetzt);

        Assert.That((await repository.EntfernenAsync("gitnas")).Ausgang, Is.EqualTo(Remoteausgang.Erfolg));
        Assert.That((await repository.EntfernenAsync("gitnas")).Ausgang, Is.EqualTo(Remoteausgang.Unbekannt));
        Assert.That((await repository.LiesAsync()).Select(remote => remote.Kuerzel), Is.EqualTo(new[] { "github" }));
    }

    private static async Task Lege19RemotesAnAsync(GitRemoteRepository repository)
    {
        for (var nummer = 0; nummer < 19; nummer++)
        {
            var remote = new GitRemoteeingabe($"r{nummer}", $"Remote {nummer}", $"ssh://host{nummer}/git/");
            Assert.That(await repository.AnlegenAsync(remote, 1, Jetzt), Is.EqualTo(Remoteausgang.Erfolg));
        }
    }
}

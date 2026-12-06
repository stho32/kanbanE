using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Anwendungsregister.Zuordnungswelt;
using static KanbanE.BL.IntegrationTests.Testhilfen.Abfragezaehler;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0660 (R00057 K1, K2; Angriffsmatrix I0202 P5, P6, L2): Anwendungen mit Klon-Adresse und Zuordnungen in einer Abfrage; die Adresse entsteht
// beim Lesen und folgt dem Remote ohne eine geschriebene Zeile.
[TestFixture]
public sealed class AnwendungsansichtTests
{
    [Test]
    public async Task K1_Wenn_kd_zwei_Zuordnungen_hat_dann_nennt_die_Ansicht_die_Klon_Adresse_und_die_Zuordnungen_nach_Remote_Kuerzel()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true), Eintrag("github", "kanbanD.git", false));
        var auskunft = new Anwendungsauskunft(welt.Anwendungen);

        var liste = await auskunft.LiesAnsichtenAsync();
        var kd = (await auskunft.LiesAnsichtAsync("kd")).Anwendung!;

        Assert.That(liste.Select(ansicht => ansicht.Kuerzel), Is.EqualTo(new[] { "gw", "kd", "kd2" }));
        var gw = liste.Single(ansicht => ansicht.Kuerzel == "gw");
        Assert.That((gw.KlonAdresse, gw.Remotes), Is.EqualTo(((string?)null, Array.Empty<Zuordnung>())), "ohne Zuordnung keine Adresse, keine Zuordnung");
        var ausDerListe = liste.Single(ansicht => ansicht.Kuerzel == "kd");
        Assert.That((ausDerListe.Name, ausDerListe.KlonAdresse), Is.EqualTo((kd.Name, kd.KlonAdresse)), "Liste und Einzelabruf lesen dasselbe");
        Assert.That(ausDerListe.Remotes, Is.EqualTo(kd.Remotes));
        Assert.That(kd.KlonAdresse, Is.EqualTo("ssh://gitnas/srv/git/kanbanD.git"));
        Assert.That(kd.Remotes, Is.EqualTo(new[]
        {
            new Zuordnung("github", "kanbanD.git", "git@github.com:organisation/kanbanD.git", false),
            new Zuordnung("gitnas", "kanbanD.git", "ssh://gitnas/srv/git/kanbanD.git", true)
        }));
        Assert.That((await auskunft.LiesAnsichtAsync("xx")).Fehlercode, Is.EqualTo("anwendung.unbekannt"));
        Assert.That((await auskunft.LiesAnsichtAsync("KD")).Fehlercode, Is.EqualTo("anwendung.kuerzel-ungueltig"));
        Assert.That((await auskunft.LiesAnsichtAsync("kd ")).Fehlercode, Is.EqualTo("anwendung.kuerzel-ungueltig"));
    }

    [Test]
    public async Task K2_Wenn_die_Basis_oder_das_Kuerzel_des_Remotes_geaendert_wird_dann_folgt_die_Adresse_ohne_geschriebene_Zuordnung()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true), Eintrag("github", "kanbanD.git", false));
        await welt.SetzeAsync("gw", Eintrag("gitnas", "gitreviewA.git", true));
        var auskunft = new Anwendungsauskunft(welt.Anwendungen);
        var zuordnungenVorher = await welt.GespeicherteAsync();

        await welt.Remotes.AendernAsync("gitnas", Gitnas with { Basis = "ssh://gitnas2/git/" }, 1, DateTimeOffset.UnixEpoch);

        Assert.That((await auskunft.LiesAnsichtAsync("kd")).Anwendung!.KlonAdresse, Is.EqualTo("ssh://gitnas2/git/kanbanD.git"));
        Assert.That((await auskunft.LiesAnsichtAsync("gw")).Anwendung!.KlonAdresse, Is.EqualTo("ssh://gitnas2/git/gitreviewA.git"), "jede zugeordnete Anwendung");
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(zuordnungenVorher), "P6: keine Zeile der Zuordnungen geschrieben");

        await welt.Remotes.AendernAsync("gitnas", Gitnas with { Kuerzel = "nas", Basis = "ssh://gitnas2/git/" }, 1, DateTimeOffset.UnixEpoch);
        var kd = (await auskunft.LiesAnsichtAsync("kd")).Anwendung!;
        Assert.That(kd.Remotes.Select(zuordnung => (zuordnung.Remote, zuordnung.Adresse)), Is.EqualTo(new[]
        {
            ("github", "git@github.com:organisation/kanbanD.git"), ("nas", "ssh://gitnas2/git/kanbanD.git")
        }), "das neue Kürzel, dieselbe Adresse");
        var remotes = await new Remoteauskunft(welt.Remotes).LiesAsync();
        Assert.That(remotes.Select(remote => (remote.Kuerzel, remote.Anwendungen)), Is.EqualTo(new[] { ("github", 1), ("nas", 2) }));
    }

    [Test]
    public async Task K2_Wenn_die_Liste_gelesen_wird_dann_ist_es_bei_1_10_und_50_Anwendungen_mit_je_zwei_Zuordnungen_genau_eine_Abfrage()
    {
        await using var welt = await AnlegenAsync();
        using var zaehler = new Abfragezaehler(welt.Verbindung);
        var auskunft = new Anwendungsauskunft(welt.Anwendungen);
        var angelegt = 3;

        foreach (var ziel in new[] { 3, 10, 50 })
        {
            for (; angelegt < ziel; angelegt++)
            {
                await welt.Anwendungen.AnlegenAsync(new Anwendung($"a{angelegt}", $"Anwendung {angelegt}", null), 1, DateTimeOffset.UnixEpoch);
            }

            var anwendungen = (await auskunft.LiesAnsichtenAsync()).Select(ansicht => ansicht.Kuerzel).ToArray();
            foreach (var kuerzel in anwendungen)
            {
                await welt.SetzeAsync(kuerzel, Eintrag("gitnas", $"{kuerzel}.git", true), Eintrag("github", $"{kuerzel}.git", false));
            }

            var vorher = zaehler.Messe();
            var ansichten = await auskunft.LiesAnsichtenAsync();
            var unterschied = Unterschied(vorher, zaehler.Messe());

            Assert.That(ansichten, Has.Count.EqualTo(ziel));
            Assert.That(ansichten.SelectMany(ansicht => ansicht.Remotes).ToArray(), Has.Length.EqualTo(2 * ansichten.Count), "alle Zuordnungen sind da");
            Assert.That(unterschied[Zuordnungslesen], Is.EqualTo(1), $"{ziel} Anwendungen: genau eine Abfrage, nie eine je Anwendung");
        }
    }

    [Test]
    public async Task P5_Wenn_Basis_und_Pfad_zusammengesetzt_werden_dann_ist_die_Adresse_ihre_byte_genaue_Verkettung()
    {
        await using var welt = await AnlegenAsync();
        await welt.Remotes.AnlegenAsync(new("port", "Mit Port", "ssh://git@gitnas:2222/srv/git/"), 1, DateTimeOffset.UnixEpoch);
        await welt.Remotes.AnlegenAsync(new("leer", "Ohne Pfad", "git@github.com:"), 1, DateTimeOffset.UnixEpoch);
        await welt.SetzeAsync("kd", Eintrag("port", "~stefan/repo.git", true), Eintrag("leer", "o/r.git", false));

        var kd = (await new Anwendungsauskunft(welt.Anwendungen).LiesAnsichtAsync("kd")).Anwendung!;

        Assert.That(kd.Remotes.Select(zuordnung => zuordnung.Adresse), Is.EqualTo(new[] { "git@github.com:o/r.git", "ssh://git@gitnas:2222/srv/git/~stefan/repo.git" }));
        Assert.That(kd.KlonAdresse, Is.EqualTo("ssh://git@gitnas:2222/srv/git/~stefan/repo.git"));
    }
}

using KanbanE.BL.Anwendungsregister.Remotes;
using static KanbanE.BL.IntegrationTests.Anwendungsregister.Zuordnungswelt;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0661 (R00057 K5; Angriffsmatrix I0202 W1): ein Remote mit Zuordnungen bleibt (409 mit Zahl), auch im Wettlauf mit einem Zuordnen.
[TestFixture]
public sealed class RemoteInGebrauchTests
{
    [Test]
    public async Task K5_Wenn_ein_Remote_zugeordnet_ist_dann_bleibt_er_mit_der_Zahl_und_ohne_Zuordnung_wird_er_entfernt()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true));
        await welt.SetzeAsync("gw", Eintrag("gitnas", "gitreviewA.git", true), Eintrag("github", "gitreviewA.git", false));

        var verwendet = await welt.Remotes.EntfernenAsync("gitnas");
        var zaehlung = await new Remoteauskunft(welt.Remotes).LiesAsync();

        Assert.That((verwendet.Ausgang, verwendet.Anwendungen), Is.EqualTo((Remoteausgang.Verwendet, 2)));
        Assert.That(zaehlung.Select(remote => (remote.Kuerzel, remote.Anwendungen)), Is.EqualTo(new[] { ("github", 1), ("gitnas", 2) }));
        Assert.That(await welt.GespeicherteAsync(), Has.Length.EqualTo(3), "nichts verloren");

        await welt.SetzeAsync("gw");
        await welt.SetzeAsync("kd");
        Assert.That((await welt.Remotes.EntfernenAsync("gitnas")).Ausgang, Is.EqualTo(Remoteausgang.Erfolg), "ohne Zuordnung");
    }

    [Test]
    public async Task W1_Wenn_zwischen_Zaehlen_und_Loeschen_zugeordnet_wird_dann_gewinnt_das_Entfernen_und_das_Zuordnen_findet_den_Remote_nicht_mehr()
    {
        await using var welt = await AnlegenAsync();
        for (var lauf = 0; lauf < 20; lauf++)
        {
            Task<Zuordnungsergebnis>? zuordnen = null;
            var repository = new GitRemoteRepository(welt.Verbindung, async _ =>
            {
                zuordnen = welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true));
                await Task.Delay(50);
            });

            var entfernt = await repository.EntfernenAsync("gitnas");
            var ergebnis = await zuordnen!;

            Assert.That(entfernt.Ausgang, Is.EqualTo(Remoteausgang.Erfolg), $"Lauf {lauf}: gezählt 0, gelöscht");
            Assert.That(ergebnis.Fehlercode, Is.EqualTo("anwendung.remote-unbekannt"), $"Lauf {lauf}: nie 500, nie eine Zuordnung ohne Remote");
            Assert.That(await welt.GespeicherteAsync(), Is.Empty, $"Lauf {lauf}");
            Assert.That(await welt.Remotes.AnlegenAsync(Gitnas, 1, DateTimeOffset.UnixEpoch), Is.EqualTo(Remoteausgang.Erfolg));
        }
    }

    [Test]
    public async Task W1_Wenn_das_Zuordnen_den_Remote_haelt_dann_wartet_das_Entfernen_und_meldet_ihn_als_verwendet()
    {
        await using var welt = await AnlegenAsync();
        for (var lauf = 0; lauf < 20; lauf++)
        {
            Task<Remoteentfernausgang>? entfernen = null;
            var repository = new ZuordnungRepository(welt.Verbindung, async _ =>
            {
                entfernen = welt.Remotes.EntfernenAsync("gitnas");
                await Task.Delay(50);
                Assert.That(entfernen.IsCompleted, Is.False, "das Entfernen wartet auf die Zeile des Remotes");
            }, null);

            var gesetzt = await repository.SetzeAsync("kd", [Eintrag("gitnas", "kanbanD.git", true)]);
            var entfernt = await entfernen!;

            Assert.That(gesetzt.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg), $"Lauf {lauf}");
            Assert.That((entfernt.Ausgang, entfernt.Anwendungen), Is.EqualTo((Remoteausgang.Verwendet, 1)), $"Lauf {lauf}: 409 statt Verwaisung oder 547");
            await welt.SetzeAsync("kd");
        }
    }

    [Test]
    public async Task Positivkontrolle_Ohne_Haken_laufen_Zuordnen_und_Entfernen_nacheinander_und_der_zweite_sieht_den_ersten()
    {
        await using var welt = await AnlegenAsync();

        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true));
        var entfernt = await welt.Remotes.EntfernenAsync("gitnas");

        Assert.That((entfernt.Ausgang, entfernt.Anwendungen), Is.EqualTo((Remoteausgang.Verwendet, 1)));
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>gitnas:kanbanD.git:1" }));
    }
}

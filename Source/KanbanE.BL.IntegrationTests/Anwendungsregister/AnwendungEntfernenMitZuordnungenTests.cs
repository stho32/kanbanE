using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog.Core;
using static KanbanE.BL.IntegrationTests.Anwendungsregister.Zuordnungswelt;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0663 (R00057 K6; Angriffsmatrix I0202 W5): eine Anwendung nimmt ihre Zuordnungen mit, die Remotes bleiben; eine Herkunft hält sie weiter fest.
[TestFixture]
public sealed class AnwendungEntfernenMitZuordnungenTests
{
    [Test]
    public async Task K6_Wenn_gw_ohne_Herkunft_entfernt_wird_dann_gehen_die_Zuordnungen_mit_und_die_Remotes_bleiben()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("gw", Eintrag("github", "gitreviewA.git", true));
        await welt.SetzeAsync("kd", Eintrag("github", "kanbanD.git", true));
        var pflege = new AnwendungsregisterPflegen(welt.Anwendungen, new GestellteUhr(DateTimeOffset.UnixEpoch), Logger.None);

        var entfernt = await pflege.EntfernenAsync(welt.Welt.Superadmin, "gw");

        Assert.That(entfernt.Fehlercode, Is.Null);
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>github:kanbanD.git:1" }));
        var remotes = await new Remoteauskunft(welt.Remotes).LiesAsync();
        Assert.That(remotes.Select(remote => (remote.Kuerzel, remote.Anwendungen)), Is.EqualTo(new[] { ("github", 1), ("gitnas", 0) }), "github zählt eine Anwendung weniger");
    }

    [Test]
    public async Task K6_Wenn_kd_Herkunft_einer_Aufgabe_ist_dann_bleibt_die_Anwendung_mit_ihren_Zuordnungen_bei_409()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true));
        Assert.That(await welt.Welt.SetztAsync(welt.Welt.Mi, welt.Welt.Rechnung, "kd:I0007"), Is.Not.Null);
        var pflege = new AnwendungsregisterPflegen(welt.Anwendungen, new GestellteUhr(DateTimeOffset.UnixEpoch), Logger.None);

        var abgewiesen = await pflege.EntfernenAsync(welt.Welt.Superadmin, "kd");

        Assert.That(abgewiesen, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.verwendet", 1)));
        Assert.That(await welt.GespeicherteAsync(), Is.EqualTo(new[] { "kd>gitnas:kanbanD.git:1" }), "die Zuordnungen bleiben");
    }

    [Test]
    public async Task W5_Wenn_zwischen_Zaehlen_und_Loeschen_eine_Liste_gesetzt_wird_dann_wartet_sie_und_findet_die_Anwendung_nicht_mehr()
    {
        await using var welt = await AnlegenAsync();
        await welt.SetzeAsync("kd", Eintrag("gitnas", "kanbanD.git", true));
        Task<Zuordnungsergebnis>? setzen = null;
        var repository = new AnwendungRepository(welt.Verbindung, async _ =>
        {
            setzen = welt.SetzeAsync("kd", Eintrag("github", "neu.git", true));
            await Task.Delay(300);
            Assert.That(setzen.IsCompleted, Is.False, "das Setzen wartet auf die Sperre der Anwendung");
        });
        var pflege = new AnwendungsregisterPflegen(repository, new GestellteUhr(DateTimeOffset.UnixEpoch), Logger.None);

        var entfernt = await pflege.EntfernenAsync(welt.Welt.Superadmin, "kd");
        var gesetzt = await setzen!;

        Assert.That(entfernt.Fehlercode, Is.Null);
        Assert.That(gesetzt.Fehlercode, Is.EqualTo("anwendung.unbekannt"), "404 statt 547 und 500");
        Assert.That(await welt.GespeicherteAsync(), Is.Empty);
    }

    [Test]
    public async Task W5_Wenn_das_Setzen_die_Anwendung_haelt_dann_wartet_das_Entfernen_und_nimmt_die_neue_Liste_mit()
    {
        await using var welt = await AnlegenAsync();
        Task<AnwendungspflegeErgebnis>? entfernen = null;
        var pflege = new AnwendungsregisterPflegen(welt.Anwendungen, new GestellteUhr(DateTimeOffset.UnixEpoch), Logger.None);
        var repository = new ZuordnungRepository(welt.Verbindung, async _ =>
        {
            entfernen = pflege.EntfernenAsync(welt.Welt.Superadmin, "kd");
            await Task.Delay(300);
            Assert.That(entfernen.IsCompleted, Is.False, "das Entfernen wartet auf das Setzen");
        }, null);

        var gesetzt = await repository.SetzeAsync("kd", [Eintrag("gitnas", "kanbanD.git", true)]);
        var entfernt = await entfernen!;

        Assert.That(gesetzt.Ausgang, Is.EqualTo(Zuordnungsausgang.Erfolg));
        Assert.That(entfernt.Fehlercode, Is.Null, "204 statt 547 und 500");
        Assert.That(await welt.GespeicherteAsync(), Is.Empty, "auch die eben gesetzte Liste ist mit der Anwendung weg");
    }
}

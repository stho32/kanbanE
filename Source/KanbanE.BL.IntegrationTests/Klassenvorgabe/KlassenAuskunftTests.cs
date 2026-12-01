using KanbanE.BL.Klassenvorgabe;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe;

[TestFixture]
public sealed class KlassenAuskunftTests
{
    [Test]
    public async Task Jedes_Board_liest_die_Vorgabe_neu_ohne_eingebaute_Klassen()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new KlassenRepository(datenbank.Verbindungszeichenfolge);
        var auskunft = new KlassenAuskunft(repository);
        Assert.That(await BoardklassenAsync(auskunft, 1), Is.Empty);
        Assert.That(await BoardklassenAsync(auskunft, 2), Is.Empty);

        Assert.That(await repository.AnlegenAsync(Bug, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(Feature, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        Klasse[] vorgabe = [.. await auskunft.LiesVorgabeAsync()];
        Assert.That(vorgabe, Is.EqualTo(new[] { Bug, Feature }));
        Assert.That(await BoardklassenAsync(auskunft, 1), Is.EqualTo(vorgabe));
        Assert.That(await BoardklassenAsync(auskunft, 2), Is.EqualTo(vorgabe));

        Assert.That(await repository.EntfernenAsync(Bug.Schluessel), Is.EqualTo(Klassenausgang.Erfolg));
        Assert.That(await BoardklassenAsync(auskunft, 1), Is.EqualTo(new[] { Feature }));
        Assert.That(await BoardklassenAsync(auskunft, 2), Is.EqualTo(new[] { Feature }));
    }

    private static async Task<Klasse[]> BoardklassenAsync(KlassenAuskunft auskunft, int boardId) =>
        [.. await auskunft.WirksamFuerBoardAsync(boardId)];
}

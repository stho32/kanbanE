using KanbanE.BL.Signale;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Signale;

[TestFixture]
public sealed class SignalAuskunftTests
{
    [Test]
    public async Task Die_Auskunft_haengt_Faellig_auch_ohne_eigene_Signale_und_nach_jeder_Pflege_zuletzt_an()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new SignalRepository(datenbank.Verbindungszeichenfolge);
        var auskunft = new SignalAuskunft(repository);
        var faellig = new Signal("due", "Fällig", "amber", Eingebaut: true);

        Assert.That(await LiesZeilenAsync(auskunft), Is.EqualTo(new[] { faellig }));
        Assert.That(await repository.AnlegenAsync(Fragen, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(Wartet, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await LiesZeilenAsync(auskunft), Is.EqualTo(new[] { Fragen, Wartet, faellig }));

        Assert.That(await repository.EntfernenAsync(Fragen.Schluessel), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await LiesZeilenAsync(auskunft), Is.EqualTo(new[] { Wartet, faellig }));
    }

    private static async Task<Signal[]> LiesZeilenAsync(SignalAuskunft auskunft) => [.. await auskunft.LiesAsync()];
}

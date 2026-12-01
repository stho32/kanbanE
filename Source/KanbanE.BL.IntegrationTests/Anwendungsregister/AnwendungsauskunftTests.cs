using KanbanE.BL.Anwendungsregister;
using static KanbanE.BL.IntegrationTests.Anwendungsregister.AnwendungRepositoryTests;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungsauskunftTests
{
    [Test]
    public async Task Wenn_das_Register_sich_aendert_dann_liefert_die_Auskunft_die_aktuelle_Liste_und_exakte_Kuerzel()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new AnwendungRepository(datenbank.Verbindungszeichenfolge);
        var auskunft = new Anwendungsauskunft(repository);
        Anwendung[] leer = [.. await auskunft.LiesAsync()];
        Assert.That(leer, Is.Empty);
        Assert.That(await auskunft.KenntAsync("kd"), Is.False);

        Assert.That(await repository.AnlegenAsync(KanbanD, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(Gitreview, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        Anwendung[] liste = [.. await auskunft.LiesAsync()];
        Assert.That(liste, Is.EqualTo(new[] { Gitreview, KanbanD }));
        Assert.That(await auskunft.KenntAsync("kd"), Is.True);
        Assert.That(await auskunft.KenntAsync("KD"), Is.False);
        Assert.That(await auskunft.KenntAsync("kd "), Is.False);
        Assert.That(await auskunft.KenntAsync("xx"), Is.False);
    }
}

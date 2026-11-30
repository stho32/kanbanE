namespace KanbanE.AcceptanceTests.Testumgebung;

[TestFixture]
[Category("Akzeptanz")]
public sealed class DatenbankkatalogTests
{
    [Test]
    public async Task Wenn_die_serveruhr_sieben_stunden_vorgeht_dann_verschwindet_nur_der_fremde_rest()
    {
        var fremderLauf = Guid.Parse("1a2b3c4d-0000-0000-0000-000000000000");
        await using var fremd = await Testdatenbank.AnlegenFuerLaufAsync(fremderLauf);
        await using var eigen = await Testdatenbank.AnlegenAsync();
        var (serverzeit, datenbanken) = await Datenbankkatalog.LesenAsync();
        var testdatenbanken = datenbanken.Where(eintrag => eintrag.Name == fremd.Name || eintrag.Name == eigen.Name)
            .ToArray();

        var fremderEintrag = testdatenbanken.Single(eintrag => eintrag.Name == fremd.Name);
        var alterInSekunden = (serverzeit - fremderEintrag.AngelegtAm).TotalSeconds;
        Assert.That(alterInSekunden, Is.InRange(0, 60));
        await Datenbankaufraeumer.AlteResteLoeschenAsync(serverzeit, testdatenbanken);
        Assert.That(await NamenDerTestdatenbankenAsync(fremd, eigen), Is.EquivalentTo(new[] { fremd.Name, eigen.Name }));

        await Datenbankaufraeumer.AlteResteLoeschenAsync(serverzeit.AddHours(7), testdatenbanken);
        Assert.That(await NamenDerTestdatenbankenAsync(fremd, eigen), Is.EqualTo(new[] { eigen.Name }));
        await Datenbankaufraeumer.AlteResteLoeschenAsync(serverzeit.AddHours(7), testdatenbanken);
        Assert.That(await NamenDerTestdatenbankenAsync(fremd, eigen), Is.EqualTo(new[] { eigen.Name }));
    }

    [Test]
    public async Task Wenn_der_katalog_gelesen_wird_dann_enthaelt_er_nur_testdatenbanken_mit_exaktem_praefix()
    {
        await using var eigen = await Testdatenbank.AnlegenAsync();

        var (_, datenbanken) = await Datenbankkatalog.LesenAsync();

        var namen = datenbanken.Select(eintrag => eintrag.Name).ToArray();
        Assert.That(namen, Does.Contain(eigen.Name));
        Assert.That(namen, Is.All.Matches<string>(name => name.StartsWith(Testdatenbank.Praefix, StringComparison.Ordinal)));
    }

    private static async Task<string[]> NamenDerTestdatenbankenAsync(Testdatenbank fremd, Testdatenbank eigen)
    {
        var (_, datenbanken) = await Datenbankkatalog.LesenAsync();
        var testdatenbanken = datenbanken.Where(eintrag => eintrag.Name == fremd.Name || eintrag.Name == eigen.Name);
        return testdatenbanken.Select(eintrag => eintrag.Name).ToArray();
    }
}

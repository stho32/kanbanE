using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.IntegrationTests.Personen;

// R00111 (F0063 B1107, F0065 B1120): Person und abgelöstes Kürzel zum Kopf X-KanbanE-Wer, binär und gleich lang.
[TestFixture]
public sealed class PersonenkuerzelRepositoryTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Test]
    public async Task Wenn_ein_Kuerzel_eine_Person_traegt_dann_liest_die_Frage_sie_mit_Art_und_Zustand()
    {
        await using var datenbank = await MitPersonenAsync();
        var repository = new PersonenkuerzelRepository(datenbank.Verbindungszeichenfolge);

        var agent = await repository.LiesPersonZuKuerzelAsync("entw", Ct);
        var stillgelegt = await repository.LiesPersonZuKuerzelAsync("alt", Ct);
        var mensch = await repository.LiesPersonZuKuerzelAsync("sa", Ct);

        Assert.That(agent, Is.Not.Null);
        Assert.That((agent!.Kuerzel, agent.Name, agent.Art, agent.StillgelegtAm), Is.EqualTo(("entw", "Entwickler", Personenart.Agent, (DateTimeOffset?)null)));
        Assert.That(stillgelegt?.StillgelegtAm, Is.Not.Null);
        Assert.That(mensch?.Art, Is.EqualTo(Personenart.Mensch));
    }

    // Binär und gleich lang: Großschreibung, Leerzeichen am Ende und ein Kürzel, das nur ein Präfix ist, treffen nie.
    [TestCase("ENTW")]
    [TestCase("Entw")]
    [TestCase("entw ")]
    [TestCase("ent")]
    [TestCase("entwx")]
    [TestCase("xyz")]
    public async Task Wenn_das_Kuerzel_nicht_genau_passt_dann_gibt_es_keine_Person(string kuerzel)
    {
        await using var datenbank = await MitPersonenAsync();
        var repository = new PersonenkuerzelRepository(datenbank.Verbindungszeichenfolge);

        var person = await repository.LiesPersonZuKuerzelAsync(kuerzel, Ct);

        Assert.That(person, Is.Null);
    }

    [Test]
    public async Task Wenn_ein_Agent_umbenannt_wurde_dann_ist_das_alte_Kuerzel_abgeloest_und_das_neue_eine_Person()
    {
        await using var datenbank = await MitPersonenAsync();
        var repository = new PersonenkuerzelRepository(datenbank.Verbindungszeichenfolge);
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            UPDATE dbo.Person
               SET Kuerzel = 'pko'
             WHERE Kuerzel = 'pk';

            UPDATE dbo.Kuerzelregister
               SET AbgeloestAm = SYSDATETIMEOFFSET()
             WHERE Kuerzel = 'pk';
            """);

        Assert.Multiple(async () =>
        {
            Assert.That(await repository.LiesPersonZuKuerzelAsync("pk", Ct), Is.Null);
            Assert.That(await repository.IstKuerzelAbgeloestAsync("pk", Ct), Is.True);
            Assert.That(await repository.LiesPersonZuKuerzelAsync("pko", Ct), Is.Not.Null);
            Assert.That(await repository.IstKuerzelAbgeloestAsync("pko", Ct), Is.False, "ein aktuelles Kürzel ist nicht abgelöst");
            Assert.That(await repository.IstKuerzelAbgeloestAsync("xyz", Ct), Is.False);
            Assert.That(await repository.IstKuerzelAbgeloestAsync("PK", Ct), Is.False, "binär: Großschreibung trifft nicht");
            Assert.That(await repository.IstKuerzelAbgeloestAsync("pk ", Ct), Is.False, "gleich lang: Leerzeichen am Ende trifft nicht");
        });
    }

    private static async Task<Testdatenbank> MitPersonenAsync()
    {
        var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        try
        {
            await new KanbanE.BL.Benutzer.BenutzerRepository(datenbank.Verbindungszeichenfolge).LegeSuperadminMitSitzungAnAsync(
                new KanbanE.BL.Benutzer.Passworthash("Test-Hash"), KanbanE.BL.Benutzer.Sitzungswert.StelleAus(new byte[32], DateTimeOffset.UtcNow), Ct);
            await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
                INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, StillgelegtAm)
                VALUES ('entw', 'Entwickler', 2, SYSDATETIMEOFFSET(), NULL),
                       ('alt', 'Alt', 2, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET()),
                       ('pk', 'Probe', 2, SYSDATETIMEOFFSET(), NULL);
                """);
            return datenbank;
        }
        catch
        {
            await datenbank.DisposeAsync();
            throw;
        }
    }
}

using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.IntegrationTests.Personen;

[TestFixture]
public class PersonenRepositoryTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_der_superadmin_jb_in_einer_transaktion_anlegt_dann_steht_die_person_mit_art_mensch_und_dem_handelnden_unter_der_gelieferten_id()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadminId = await LegeSuperadminAnAsync(datenbank);
        var vorher = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel = N'jb'");

        var id = await new SqlZugriff().MitVerbindungAsync(datenbank.Verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => new PersonenRepository().LegeAnAsync(transaktion, new NeuePerson("jb", "Jonas Bauer", Personenart.Mensch, Jetzt, superadminId), CancellationToken.None), CancellationToken.None));

        Assert.That(vorher, Is.EqualTo(0));
        var zeile = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            $"SELECT CONCAT(Kuerzel, '|', Name, '|', Art, '|', AngelegtVonBenutzerId, '|', FORMAT(AngelegtAm, 'yyyy-MM-ddTHH:mm:sszzz')) FROM dbo.Person WHERE Id = {id}");
        Assert.That(zeile, Is.EqualTo($"jb|Jonas Bauer|1|{superadminId}|2026-11-28T10:00:00+00:00"));
    }

    [Test]
    public async Task Wenn_die_transaktion_nach_dem_anlegen_scheitert_dann_bleibt_keine_person()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var angelegt = false;

        var ausnahme = Assert.ThrowsAsync<InvalidOperationException>(() => new SqlZugriff().MitVerbindungAsync(datenbank.Verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync<int>(async transaktion =>
            {
                await new PersonenRepository().LegeAnAsync(transaktion, new NeuePerson("jb", "Jonas Bauer", Personenart.Mensch, Jetzt, null), CancellationToken.None);
                angelegt = true;
                throw new InvalidOperationException("Haken nach dem Anlegen");
            }, CancellationToken.None)));

        Assert.That(ausnahme, Is.Not.Null);
        Assert.That(angelegt, Is.True, "Positivkontrolle: das Anlegen lief vor dem Haken");
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel = N'jb'"), Is.EqualTo(0));
    }

    private static async Task<int> LegeSuperadminAnAsync(Testdatenbank datenbank)
    {
        await new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), new GestellteUhr(Jetzt)).SuperadminFestlegenAsync("korrekt-pferd-42");
        return (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Benutzer WHERE IstSuperadmin = 1"))!;
    }
}

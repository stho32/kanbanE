using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Personen;

[TestFixture]
public class PersonenRepositoryTests
{
    private static readonly DateTimeOffset Jetzt = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    private const string ZaehlePersonen = "SELECT COUNT(*) FROM dbo.Person";

    [Test]
    public async Task Wenn_eine_Person_unter_der_Grenze_angelegt_wird_dann_hat_sie_eine_Id_ohne_Benutzer()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var superadminId = await LegeSuperadminAnAsync(datenbank);
        var vorher = await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, ZaehlePersonen);
        var agent = new NeuePerson("entw", "Entwickler", Personenart.Agent, Jetzt, superadminId);

        var angelegt = await UnterObergrenzeAsync(datenbank, agent);
        Assert.That(angelegt.Ausgang, Is.EqualTo(Personenspeicherung.Angelegt));
        Assert.That(angelegt.Id, Is.GreaterThan(0));
        var zeile = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, $"""
            SELECT CONCAT(p.Art, '|', p.AngelegtVonBenutzerId, '|', COUNT(b.Id))
              FROM dbo.Person p
              LEFT JOIN dbo.Benutzer b ON b.PersonId = p.Id
             WHERE p.Id = {angelegt.Id}
             GROUP BY p.Art, p.AngelegtVonBenutzerId
            """);
        Assert.That(zeile, Is.EqualTo($"2|{superadminId}|0"));
        Assert.That(vorher, Is.EqualTo(1));
        foreach (var kuerzel in new[] { "entw", "sa" })
        {
            var doppelt = await UnterObergrenzeAsync(datenbank, agent with { Kuerzel = kuerzel });
            Assert.That(doppelt.Ausgang, Is.EqualTo(Personenspeicherung.KuerzelVergeben));
        }

        var fremderFehler = Assert.ThrowsAsync<SqlException>(() =>
            UnterObergrenzeAsync(datenbank, agent with { Kuerzel = "neu", Art = (Personenart)3 }));
        Assert.That(fremderFehler?.Number, Is.EqualTo(547));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, ZaehlePersonen), Is.EqualTo(2));
    }

    [TestCase("Deutsch")]
    [TestCase("us_english")]
    public async Task Wenn_das_Kuerzel_vergeben_ist_dann_meldet_es_der_Server_in_jeder_Sprache_als_KuerzelVergeben(string sprache)
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        await LegeSuperadminAnAsync(datenbank);
        var verbindung = new SqlConnectionStringBuilder(datenbank.Verbindungszeichenfolge) { CurrentLanguage = sprache }.ConnectionString;
        var person = new NeuePerson("sa", "Doppelt", Personenart.Agent, Jetzt, null);

        var ausgang = await new SqlZugriff().MitVerbindungAsync(verbindung, offen =>
            offen.InTransaktionAsync(tx => new PersonenRepository().LegeUnterObergrenzeAnAsync(tx, person, CancellationToken.None), CancellationToken.None));

        Assert.That(ausgang.Ausgang, Is.EqualTo(Personenspeicherung.KuerzelVergeben));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, ZaehlePersonen), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_bei_999_Personen_zwischen_Zaehlen_und_Einfuegen_gehalten_wird_dann_kann_der_Zweite_nicht_zaehlen()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        await FuellbestandAsync(datenbank, 999);
        var repository = new PersonenRepository();
        var ct = CancellationToken.None;
        var zweitePerson = new NeuePerson("zweite", "Zweite Person", Personenart.Agent, Jetzt, null);
        var verbindungszeichenfolge = datenbank.Verbindungszeichenfolge;

        await new SqlZugriff().MitVerbindungAsync(verbindungszeichenfolge, erste => erste.InTransaktionAsync(async transaktion =>
        {
            var nochPlatz = await repository.HatPlatzUnterAnlagesperreAsync(transaktion, ct);
            Assert.That(nochPlatz, Is.True);

            var warGesperrt = Assert.ThrowsAsync<SqlException>(() =>
                new SqlZugriff().MitVerbindungAsync(verbindungszeichenfolge, async zweite =>
                {
                    await zweite.FuehreAusAsync("SET LOCK_TIMEOUT 0", [], ct);
                    return await zweite.InTransaktionAsync(zweiteTransaktion => repository.HatPlatzUnterAnlagesperreAsync(zweiteTransaktion, ct), ct);
                }));
            Assert.That(warGesperrt?.Number, Is.EqualTo(1222));

            var erstePerson = zweitePerson with { Kuerzel = "erste" };
            return await repository.LegeAnAsync(transaktion, erstePerson, ct);
        }, ct));

        var abgelehnt = await UnterObergrenzeAsync(datenbank, zweitePerson);
        Assert.That(abgelehnt.Ausgang, Is.EqualTo(Personenspeicherung.ZuViele));
        Assert.That(await Datenbank.ZaehleAsync(verbindungszeichenfolge, ZaehlePersonen), Is.EqualTo(1000));
        Assert.That(await Datenbank.ZaehleAsync(verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel = N'zweite'"), Is.Zero);
    }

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

    private static Task<(Personenspeicherung Ausgang, int? Id)> UnterObergrenzeAsync(Testdatenbank datenbank, NeuePerson person)
    {
        var ct = CancellationToken.None;
        return new SqlZugriff().MitVerbindungAsync(datenbank.Verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(tx => new PersonenRepository().LegeUnterObergrenzeAnAsync(tx, person, ct), ct));
    }

    internal static Task FuellbestandAsync(Testdatenbank datenbank, int anzahl) =>
        Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 SELECT CONCAT(N'fuell', value), N'Füllperson', 2, SYSDATETIMEOFFSET()
                   FROM GENERATE_SERIES(1, {anzahl});
            """);
}

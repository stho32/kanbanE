using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.IntegrationTests.Personen;

// B0411: minimale Stilllegung der Person (Spalte, Baustein, Filter der Suche); Zurückholen und Maske bleiben I0134.
[TestFixture]
public sealed class PersonStilllegenTests
{
    private static readonly DateTimeOffset Stilllegezeit = new(2026, 12, 2, 11, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_tk_stillgelegt_wird_dann_findet_die_Suche_nach_t_nur_tx_und_die_Liste_fuehrt_weiter_alle_fuenf()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var ids = await LegePersonenAnAsync(datenbank.Verbindungszeichenfolge);
        var verzeichnis = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);
        var vorher = await KuerzelDerSucheAsync(verzeichnis, "t");

        var stillgelegt = await InTransaktionAsync(datenbank.Verbindungszeichenfolge,
            tx => new PersonenRepository().StilllegenAsync(tx, ids["tk"], Stilllegezeit, default));

        Assert.That(vorher, Is.EqualTo(new[] { "tx", "tk" }), "Positivkontrolle: vor dem Stilllegen findet die Suche beide");
        Assert.That(stillgelegt, Is.True);
        Assert.That(await KuerzelDerSucheAsync(verzeichnis, "t"), Is.EqualTo(new[] { "tx" }));
        Assert.That(await KuerzelDerSucheAsync(verzeichnis, "Tom"), Is.Empty);
        var liste = await verzeichnis.LiesSeiteAsync(new Personenlistenform("", null, 1, 40), default);
        Assert.That(liste.Gesamt, Is.EqualTo(5));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            $"SELECT CONCAT(Kuerzel, '|', Art, '|', FORMAT(StillgelegtAm, 'O')) FROM dbo.Person WHERE Id = {ids["tk"]};"),
            Is.EqualTo($"tk|1|{Stilllegezeit:O}"), "Kürzel und Art bleiben");
    }

    [Test]
    public async Task Wenn_tk_ein_zweites_Mal_stillgelegt_wird_dann_meldet_es_schon_stillgelegt_und_die_erste_Zeit_bleibt()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var ids = await LegePersonenAnAsync(datenbank.Verbindungszeichenfolge);
        var personen = new PersonenRepository();
        await InTransaktionAsync(datenbank.Verbindungszeichenfolge, tx => personen.StilllegenAsync(tx, ids["tk"], Stilllegezeit, default));

        var zweites = await InTransaktionAsync(datenbank.Verbindungszeichenfolge,
            tx => personen.StilllegenAsync(tx, ids["tk"], Stilllegezeit.AddDays(1), default));

        Assert.That(zweites, Is.False);
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, $"SELECT StillgelegtAm FROM dbo.Person WHERE Id = {ids["tk"]};"),
            Is.EqualTo(Stilllegezeit));
    }

    [Test]
    public async Task Wenn_die_Transaktion_nach_dem_Stilllegen_scheitert_dann_findet_die_Suche_tk_wieder()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var ids = await LegePersonenAnAsync(datenbank.Verbindungszeichenfolge);
        var verzeichnis = new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        Assert.ThrowsAsync<InvalidOperationException>(() => InTransaktionAsync<bool>(datenbank.Verbindungszeichenfolge, async tx =>
        {
            await new PersonenRepository().StilllegenAsync(tx, ids["tk"], Stilllegezeit, default);
            throw new InvalidOperationException("Abbruch nach dem Stilllegen");
        }));

        Assert.That(await KuerzelDerSucheAsync(verzeichnis, "t"), Is.EqualTo(new[] { "tx", "tk" }));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Person WHERE StillgelegtAm IS NOT NULL;"),
            Is.EqualTo(0));
    }

    private static Task<T> InTransaktionAsync<T>(string verbindung, Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(aktion, default));

    private static async Task<List<string>> KuerzelDerSucheAsync(PersonenverzeichnisRepository verzeichnis, string suchtext)
    {
        var kuerzel = new List<string>();
        foreach (var treffer in await verzeichnis.SucheAsync(suchtext, 20, default))
        {
            kuerzel.Add(treffer.Kuerzel);
        }

        return kuerzel;
    }

    private static async Task<Dictionary<string, int>> LegePersonenAnAsync(string verbindung)
    {
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'sa', N'Superadmin', 1, SYSDATETIMEOFFSET()),
                        (N'jb', N'Jonas Bauer', 1, SYSDATETIMEOFFSET()),
                        (N'tk', N'Tom Klein', 1, SYSDATETIMEOFFSET()),
                        (N'tx', N'Texter', 2, SYSDATETIMEOFFSET()),
                        (N'ab', N'Anna Berg', 1, SYSDATETIMEOFFSET());
            """);
        var ids = new Dictionary<string, int>();
        foreach (var kuerzel in new[] { "sa", "jb", "tk", "tx", "ab" })
        {
            ids[kuerzel] = (int)(await Datenbank.LiesWertAsync(verbindung, $"SELECT Id FROM dbo.Person WHERE Kuerzel = N'{kuerzel}';"))!;
        }

        return ids;
    }
}

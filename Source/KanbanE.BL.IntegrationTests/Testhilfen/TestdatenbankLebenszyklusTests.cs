using System.Data;
using System.Diagnostics;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Testhilfen;

[TestFixture]
[NonParallelizable]
public sealed class TestdatenbankLebenszyklusTests
{
    [Test]
    public async Task Wenn_der_pool_benutzt_wurde_dann_bleibt_der_median_unter_einer_sekunde()
    {
        var loeschzeiten = new List<TimeSpan>();
        for (var durchgang = 0; durchgang < 10; durchgang++)
        {
            var datenbank = await Testdatenbank.AnlegenAsync();
            await using (datenbank)
            {
                await PoolBenutzenAsync(datenbank);
                Assert.That(await StehtImServerkatalogAsync(datenbank.Name), Is.True, datenbank.Name);
                loeschzeiten.Add(await LoeschenMessenAsync(datenbank));
                Assert.That(await StehtImServerkatalogAsync(datenbank.Name), Is.False, datenbank.Name);
            }
        }

        var medianInMillisekunden = MedianInMillisekunden(loeschzeiten);
        TestContext.Out.WriteLine($"Median Löschen: {medianInMillisekunden:F1} ms");
        Assert.That(medianInMillisekunden, Is.LessThanOrEqualTo(1000), "Median Löschen in ms");
    }

    [Test]
    public async Task Wenn_drei_gepoolte_datenbanken_gleichzeitig_geloescht_werden_dann_braucht_jede_hoechstens_eine_sekunde()
    {
        await using var erste = await Testdatenbank.AnlegenAsync();
        await using var zweite = await Testdatenbank.AnlegenAsync();
        await using var dritte = await Testdatenbank.AnlegenAsync();
        await PoolBenutzenAsync(erste);
        await PoolBenutzenAsync(zweite);
        await PoolBenutzenAsync(dritte);

        Testdatenbank[] datenbanken = [erste, zweite, dritte];
        await PruefeKatalogzustandAsync(datenbanken, erwartetVorhanden: true);
        var loeschzeiten = await Task.WhenAll(datenbanken.Select(LoeschenMessenAsync));
        await PruefeKatalogzustandAsync(datenbanken, erwartetVorhanden: false);

        var loeschzeitenInMillisekunden = loeschzeiten.Select(zeit => zeit.TotalMilliseconds).ToArray();
        TestContext.Out.WriteLine($"Löschen parallel in ms: {string.Join(", ", loeschzeitenInMillisekunden)}");
        Assert.That(loeschzeitenInMillisekunden, Is.All.LessThanOrEqualTo(1000));
    }

    [Test]
    public async Task Wenn_zwei_datenbanken_entstehen_dann_teilen_sie_nur_die_laufkennung()
    {
        await using var erste = await Testdatenbank.AnlegenAsync();
        await using var zweite = await Testdatenbank.AnlegenAsync();

        const string namensschema = @"\AkanbanE_Test_[0-9a-f]{8}_[0-9a-f]{32}\z";
        Assert.That(new[] { erste.Name, zweite.Name }, Is.All.Matches<string>(name =>
            System.Text.RegularExpressions.Regex.IsMatch(name, namensschema)));
        Assert.Multiple(() =>
        {
            Assert.That(erste.Name[..22], Is.EqualTo(zweite.Name[..22]));
            Assert.That(erste.Name[22..], Is.Not.EqualTo(zweite.Name[22..]));
        });
    }

    [Test]
    [Explicit("Messung der Vorlagenschwelle, kein Gate-Test.")]
    [Category("Messung")]
    public async Task Wenn_die_messung_ausdruecklich_startet_dann_meldet_sie_anlegen_migrationen_und_loeschen()
    {
        var anlegezeiten = new List<TimeSpan>();
        var migrationszeiten = new List<TimeSpan>();
        var anlegeUndMigrationszeiten = new List<TimeSpan>();
        var loeschzeiten = new List<TimeSpan>();
        for (var durchgang = 0; durchgang < 10; durchgang++)
        {
            var start = Stopwatch.GetTimestamp();
            await using var datenbank = await Testdatenbank.AnlegenAsync();
            var angelegt = Stopwatch.GetTimestamp();
            await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.UnixEpoch);
            anlegezeiten.Add(Stopwatch.GetElapsedTime(start, angelegt));
            migrationszeiten.Add(Stopwatch.GetElapsedTime(angelegt));
            anlegeUndMigrationszeiten.Add(Stopwatch.GetElapsedTime(start));
            Assert.That(await StehtImServerkatalogAsync(datenbank.Name), Is.True, datenbank.Name);
            loeschzeiten.Add(await LoeschenMessenAsync(datenbank));
            Assert.That(await StehtImServerkatalogAsync(datenbank.Name), Is.False, datenbank.Name);
        }

        TestContext.Out.WriteLine(
            $"Median (10, ms): Anlegen {MedianInMillisekunden(anlegezeiten):F1}; " +
            $"Migrationen {MedianInMillisekunden(migrationszeiten):F1}; " +
            $"Anlegen + Migrationen {MedianInMillisekunden(anlegeUndMigrationszeiten):F1}; " +
            $"Löschen {MedianInMillisekunden(loeschzeiten):F1}");
    }

    private static double MedianInMillisekunden(List<TimeSpan> zeiten)
    {
        zeiten.Sort();
        return ((zeiten[4] + zeiten[5]) / 2).TotalMilliseconds;
    }

    private static async Task PoolBenutzenAsync(Testdatenbank datenbank)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
    }

    private static async Task<TimeSpan> LoeschenMessenAsync(Testdatenbank datenbank)
    {
        var stoppuhr = Stopwatch.StartNew();
        await datenbank.LoeschenAsync();
        return stoppuhr.Elapsed;
    }

    private static async Task PruefeKatalogzustandAsync(Testdatenbank[] datenbanken, bool erwartetVorhanden)
    {
        foreach (var datenbank in datenbanken)
        {
            Assert.That(await StehtImServerkatalogAsync(datenbank.Name), Is.EqualTo(erwartetVorhanden), datenbank.Name);
        }
    }

    private static async Task<bool> StehtImServerkatalogAsync(string name)
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT name
              FROM sys.databases
             WHERE name = @name;
            """;
        befehl.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = name;
        return await befehl.ExecuteScalarAsync() is not null;
    }
}

using System.Data;
using System.Diagnostics;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

[TestFixture]
[Category("Akzeptanz")]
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

        loeschzeiten.Sort();
        var median = (loeschzeiten[4] + loeschzeiten[5]) / 2;
        TestContext.Out.WriteLine($"Median Löschen: {median.TotalMilliseconds:F1} ms");
        Assert.That(median.TotalMilliseconds, Is.LessThanOrEqualTo(1000), "Median Löschen in ms");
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

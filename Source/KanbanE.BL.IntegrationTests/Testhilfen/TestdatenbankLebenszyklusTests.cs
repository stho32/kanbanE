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
    public async Task Wenn_eine_gepoolte_datenbank_geloescht_wird_dann_ist_ihr_pool_vorher_leer_und_die_datenbank_danach_weg()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindungskennung = await PoolBenutzenAsync(datenbank);
        var wiederverwendeteKennung = await PoolBenutzenAsync(datenbank);
        Assert.That(wiederverwendeteKennung, Is.EqualTo(verbindungskennung), "Positivkontrolle: Der Pool liefert dieselbe Verbindung.");
        Guid? kennungVorDemLoeschen = null;

        await datenbank.LoeschenAsync(async () =>
        {
            Assert.That(await StehtImServerkatalogAsync(datenbank.Name), Is.True, datenbank.Name);
            kennungVorDemLoeschen = await PoolBenutzenAsync(datenbank, poolDanachLeeren: true);
        });

        Assert.That(kennungVorDemLoeschen, Is.Not.Null.And.Not.EqualTo(verbindungskennung),
            "Vor dem Löschen darf der Pool die alte Verbindung nicht mehr liefern.");
        Assert.That(await StehtImServerkatalogAsync(datenbank.Name), Is.False, datenbank.Name);
    }

    [Test]
    public async Task Wenn_drei_gepoolte_datenbanken_gleichzeitig_geloescht_werden_dann_sind_alle_aus_dem_katalog_entfernt()
    {
        await MitGepooltenDatenbankenAsync(3, datenbanken => Task.WhenAll(datenbanken.Select(d => d.LoeschenAsync())));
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

    [TestCase(1, 10)]
    [TestCase(3, 2)]
    [Explicit("K1-Leistungsmessung auf vergleichbarer Last, kein Gate-Test.")]
    [Category("Messung")]
    public async Task Wenn_gepoolte_datenbanken_geloescht_werden_dann_haelt_pool_leeren_das_k1_zeitlimit_ein(
        int loeschgrad, int anzahlPaare)
    {
        var mitPoolLeeren = new List<TimeSpan>();
        var ohnePoolLeeren = new List<TimeSpan>();
        for (var paar = 0; paar < anzahlPaare; paar++)
        {
            var mitPoolLeerenZuerst = paar % 2 == 0;
            if (mitPoolLeerenZuerst)
            {
                mitPoolLeeren.AddRange(await MesseLoeschgruppeAsync(loeschgrad, d => d.LoeschenAsync()));
                ohnePoolLeeren.AddRange(await MesseLoeschgruppeAsync(loeschgrad, d => d.LoeschenOhnePoolLeerenAsync()));
            }
            else
            {
                ohnePoolLeeren.AddRange(await MesseLoeschgruppeAsync(loeschgrad, d => d.LoeschenOhnePoolLeerenAsync()));
                mitPoolLeeren.AddRange(await MesseLoeschgruppeAsync(loeschgrad, d => d.LoeschenAsync()));
            }
        }

        var medianMitPoolLeeren = MedianInMillisekunden(mitPoolLeeren);
        var medianOhnePoolLeeren = MedianInMillisekunden(ohnePoolLeeren);
        var maximumMitPoolLeeren = mitPoolLeeren.Max().TotalMilliseconds;
        TestContext.Out.WriteLine($"K1 Grad {loeschgrad}, n={mitPoolLeeren.Count} je Arm (ms): " +
            $"Median mit/ohne ClearPool {medianMitPoolLeeren:F1}/{medianOhnePoolLeeren:F1}; " +
            $"Maximum mit ClearPool {maximumMitPoolLeeren:F1}.");

        const double k1GrenzeInMillisekunden = 1000;
        Assert.That(medianMitPoolLeeren, Is.LessThan(medianOhnePoolLeeren), "Gepaarter Vergleich der Mediane");
        var istParalleleLoeschung = loeschgrad > 1;
        if (istParalleleLoeschung)
        {
            Assert.That(maximumMitPoolLeeren, Is.LessThanOrEqualTo(k1GrenzeInMillisekunden), "K1: jede parallele Löschung");
        }
        else
        {
            Assert.That(medianMitPoolLeeren, Is.LessThanOrEqualTo(k1GrenzeInMillisekunden), "K1: Median der einzelnen Löschungen");
        }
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
            loeschzeiten.Add(await MesseLoeschzeitAsync(datenbank, d => d.LoeschenAsync()));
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
        var mitte = zeiten.Count / 2;
        return ((zeiten[mitte - 1] + zeiten[mitte]) / 2).TotalMilliseconds;
    }

    private static async Task<Guid> PoolBenutzenAsync(Testdatenbank datenbank, bool poolDanachLeeren = false)
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        var verbindungskennung = verbindung.ClientConnectionId;
        if (poolDanachLeeren)
        {
            SqlConnection.ClearPool(verbindung);
        }

        await verbindung.CloseAsync();
        Assert.That(verbindung.State, Is.EqualTo(ConnectionState.Closed));
        return verbindungskennung;
    }

    private static async Task<TimeSpan[]> MesseLoeschgruppeAsync(int anzahl, Func<Testdatenbank, Task> loeschen)
    {
        TimeSpan[] zeiten = [];
        await MitGepooltenDatenbankenAsync(anzahl, async datenbanken =>
        {
            var loeschungen = datenbanken.Select(d => MesseLoeschzeitAsync(d, loeschen));
            zeiten = await Task.WhenAll(loeschungen);
        });
        return zeiten;
    }

    private static async Task<TimeSpan> MesseLoeschzeitAsync(Testdatenbank datenbank, Func<Testdatenbank, Task> loeschen)
    {
        var start = Stopwatch.GetTimestamp();
        await loeschen(datenbank);
        return Stopwatch.GetElapsedTime(start);
    }

    private static async Task MitGepooltenDatenbankenAsync(int anzahl, Func<List<Testdatenbank>, Task> loeschen)
    {
        var datenbanken = new List<Testdatenbank>();
        try
        {
            for (var i = 0; i < anzahl; i++)
            {
                var datenbank = await Testdatenbank.AnlegenAsync();
                datenbanken.Add(datenbank);
                await PoolBenutzenAsync(datenbank);
            }

            await PruefeKatalogzustandAsync(datenbanken, erwartetVorhanden: true);
            await loeschen(datenbanken);
            await PruefeKatalogzustandAsync(datenbanken, erwartetVorhanden: false);
        }
        finally
        {
            await Task.WhenAll(datenbanken.Select(d => d.DisposeAsync().AsTask()));
        }
    }

    private static async Task PruefeKatalogzustandAsync(List<Testdatenbank> datenbanken, bool erwartetVorhanden)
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

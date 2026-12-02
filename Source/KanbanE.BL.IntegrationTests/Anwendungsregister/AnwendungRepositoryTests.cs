using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungRepositoryTests
{
    internal static readonly Anwendung KanbanD = new("kd", "kanbanD", "ssh://host/kanbanD");
    internal static readonly Anwendung Gitreview = new("gw", "gitreviewA", null);

    [Test]
    public async Task Wenn_Migrationen_eingespielt_sind_dann_gibt_es_eine_leere_Anwendungstabelle()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var vorhanden = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT OBJECT_ID(N'dbo.Anwendung', N'U');");
        Assert.That(vorhanden, Is.Not.Null.And.Not.EqualTo(DBNull.Value));
    }

    [Test]
    public async Task Wenn_Anwendungen_gepflegt_werden_dann_liest_SQL_die_Werte_verlustfrei_in_Kuerzelreihenfolge()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new AnwendungRepository(datenbank.Verbindungszeichenfolge);
        Assert.That(await repository.LiesAsync(), Is.Empty);
        var kd = KanbanD with { Repository = string.Concat(Enumerable.Repeat("😀", 500)) };
        var gw = Gitreview with { Name = new string('a', 59) + "😀" };
        Assert.That(await repository.AnlegenAsync(kd, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(gw, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { gw, kd }));

        var geaendert = kd with { Repository = null, Name = "kanbanD Server" };
        Assert.That(await repository.AendernAsync(geaendert, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { gw, geaendert }));
        Assert.That((await repository.EntfernenAsync(kd.Kuerzel)).Ausgang, Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That((await repository.EntfernenAsync(kd.Kuerzel)).Ausgang, Is.EqualTo(Anwendungsausgang.Unbekannt));
        Assert.That(await repository.AendernAsync(geaendert, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Unbekannt));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { gw }));
    }

    [Test]
    public async Task Wenn_Name_oder_Kuerzel_vergeben_sind_dann_bleiben_die_bestehenden_Anwendungen_unveraendert()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new AnwendungRepository(datenbank.Verbindungszeichenfolge);
        Assert.That(await repository.AnlegenAsync(KanbanD, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(KanbanD, 1, Jetzt), Is.EqualTo(Anwendungsausgang.KuerzelVergeben));
        var kollidiert = Gitreview with { Name = "KANBAND" };
        Assert.That(await repository.AnlegenAsync(kollidiert, 1, Jetzt), Is.EqualTo(Anwendungsausgang.NameVergeben));
        Assert.That(await repository.AnlegenAsync(Gitreview, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(await repository.AendernAsync(kollidiert, 1, Jetzt), Is.EqualTo(Anwendungsausgang.NameVergeben));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Gitreview, KanbanD }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_Zaehlen_und_Einfuegen_ueberlappen_dann_haelt_SQL_die_Sperre_und_weist_den_zweiten_ab(bool bei49)
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new AnwendungRepository(verbindung);
        var zweiteAnwendung = KanbanD with { Name = "Anderer Name" };
        var ausgang = Anwendungsausgang.KuerzelVergeben;
        var anzahl = 1;
        if (bei49)
        {
            await Lege49AnwendungenAnAsync(repository);
            zweiteAnwendung = Gitreview;
            ausgang = Anwendungsausgang.ZuViele;
            anzahl = 50;
        }

        var gezaehlt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var fortsetzen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pausiert = new AnwendungRepository(verbindung, ct =>
        {
            gezaehlt.SetResult();
            return fortsetzen.Task.WaitAsync(ct);
        });
        var erster = pausiert.AnlegenAsync(KanbanD, 1, Jetzt);
        Task<Anwendungsausgang> zweiter;
        try
        {
            var naechster = await Task.WhenAny(erster, gezaehlt.Task).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(naechster, Is.SameAs(gezaehlt.Task), "Transaktion steht nach dem Zählen am Haken.");
            await PruefeSperreAsync(verbindung);
            zweiter = repository.AnlegenAsync(zweiteAnwendung, 1, Jetzt);
        }
        finally
        {
            fortsetzen.TrySetResult();
            await erster;
        }

        Assert.That(await erster, Is.EqualTo(Anwendungsausgang.Erfolg));
        Assert.That(await zweiter, Is.EqualTo(ausgang));
        Assert.That(await repository.LiesAsync(), Has.Count.EqualTo(anzahl));
    }

    private static async Task Lege49AnwendungenAnAsync(AnwendungRepository repository)
    {
        for (var nummer = 0; nummer < 49; nummer++)
        {
            var anwendung = new Anwendung($"app{nummer}", $"Anwendung {nummer}", null);
            Assert.That(await repository.AnlegenAsync(anwendung, 1, Jetzt), Is.EqualTo(Anwendungsausgang.Erfolg));
        }
    }

    private static async Task PruefeSperreAsync(string verbindung)
    {
        await using var probe = new SqlConnection(verbindung);
        await probe.OpenAsync();
        await using var befehl = probe.CreateCommand();
        befehl.CommandText = """
            SET LOCK_TIMEOUT 0;
            SELECT COUNT(*)
              FROM dbo.Anwendung WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Anwendung));
            """;
        var fehler = Assert.ThrowsAsync<SqlException>(async () => { await befehl.ExecuteScalarAsync(); });
        Assert.That(fehler?.Number, Is.EqualTo(1222));
    }
}

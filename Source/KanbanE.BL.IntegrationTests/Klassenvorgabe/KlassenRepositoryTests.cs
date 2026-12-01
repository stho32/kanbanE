using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Signale.SignalRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe;

[TestFixture]
public sealed class KlassenRepositoryTests
{
    internal static readonly Klasse Bug = new("bug", "Fehler", "red");
    internal static readonly Klasse Feature = new("feature", "Funktion", "#b04a8c");

    [Test]
    public async Task Migration_startet_leer_und_Pflege_erhaelt_Anlegereihenfolge()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var vorhanden = await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            "SELECT OBJECT_ID(N'dbo.Klassenvorgabe', N'U');");
        Assert.That(vorhanden, Is.Not.Null.And.Not.EqualTo(DBNull.Value));
        var repository = new KlassenRepository(datenbank.Verbindungszeichenfolge);
        Assert.That(await repository.LiesAsync(), Is.Empty);

        Assert.That(await repository.AnlegenAsync(Feature, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(Bug, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        var geaendert = Feature with { Bezeichnung = "Funktion neu" };
        Assert.That(await repository.AendernAsync(geaendert, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { geaendert, Bug }));
        Assert.That(await repository.EntfernenAsync(Feature.Schluessel), Is.EqualTo(Klassenausgang.Erfolg));
        Assert.That(await repository.EntfernenAsync(Feature.Schluessel), Is.EqualTo(Klassenausgang.Unbekannt));
        Assert.That(await repository.AendernAsync(geaendert, 1, Jetzt), Is.EqualTo(Klassenausgang.Unbekannt));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Bug }));
    }

    [Test]
    public async Task Bezeichnung_ist_ohne_Gross_Klein_eindeutig_auch_beim_Aendern()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new KlassenRepository(datenbank.Verbindungszeichenfolge);
        Assert.That(await repository.AnlegenAsync(Bug, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));

        Assert.That(await repository.AnlegenAsync(Feature with { Bezeichnung = "fehler" }, 1, Jetzt),
            Is.EqualTo(Klassenausgang.BezeichnungVergeben));
        Assert.That(await repository.AnlegenAsync(Feature, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
        Assert.That(await repository.AendernAsync(Feature with { Bezeichnung = "FEHLER" }, 1, Jetzt),
            Is.EqualTo(Klassenausgang.BezeichnungVergeben));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Bug, Feature }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Zwischen_Zaehlen_und_Einfuegen_haelt_die_Sperre_und_verhindert_doppelte_oder_51_Klassen(bool anDerObergrenze)
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new KlassenRepository(verbindung);
        var zweiteKlasse = Bug with { Bezeichnung = "Anderer Fehler" };
        var erwartet = Klassenausgang.SchluesselVergeben;
        var anzahl = 1;
        if (anDerObergrenze)
        {
            await Lege49KlassenAnAsync(repository);
            zweiteKlasse = Feature;
            erwartet = Klassenausgang.ZuViele;
            anzahl = 50;
        }

        var halt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gezaehlt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var langsam = new KlassenRepository(verbindung, _ =>
        {
            gezaehlt.SetResult();
            return halt.Task;
        });
        var erster = langsam.AnlegenAsync(Bug, 1, Jetzt);
        Task<Klassenausgang> zweiter;
        try
        {
            var naechster = await Task.WhenAny(erster, gezaehlt.Task).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(naechster, Is.SameAs(gezaehlt.Task), "Transaktion steht nach dem Zählen am Haken.");
            await PruefeSperreAsync(verbindung);
            zweiter = repository.AnlegenAsync(zweiteKlasse, 1, Jetzt);
        }
        finally
        {
            halt.TrySetResult();
            await erster;
        }

        Assert.That(await erster, Is.EqualTo(Klassenausgang.Erfolg));
        Assert.That(await zweiter, Is.EqualTo(erwartet));
        Assert.That(await repository.LiesAsync(), Has.Count.EqualTo(anzahl));
    }

    private static async Task Lege49KlassenAnAsync(KlassenRepository repository)
    {
        for (var nummer = 0; nummer < 49; nummer++)
        {
            var klasse = new Klasse($"klasse{nummer}", $"Klasse {nummer}", "amber");
            Assert.That(await repository.AnlegenAsync(klasse, 1, Jetzt), Is.EqualTo(Klassenausgang.Erfolg));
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
              FROM dbo.Klassenvorgabe WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Klassenvorgabe));
            """;
        var fehler = Assert.ThrowsAsync<SqlException>(async () => { await befehl.ExecuteScalarAsync(); });
        Assert.That(fehler?.Number, Is.EqualTo(1222));
    }
}

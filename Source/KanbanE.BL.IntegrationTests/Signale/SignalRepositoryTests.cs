using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Signale;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Signale;

[TestFixture]
public sealed class SignalRepositoryTests
{
    internal static readonly DateTimeOffset Jetzt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    internal static readonly Signal Fragen = new("fragen", "Ich habe Fragen", "violet");
    internal static readonly Signal Wartet = new("wartet", "Wartet", "grey");

    [Test]
    public async Task Einspielen_legt_die_Tabelle_an_und_Pflege_erhaelt_die_Anlegereihenfolge()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var vorhanden = await Datenbank.LiesWertAsync(verbindung, "SELECT OBJECT_ID(N'dbo.Signal', N'U');");
        Assert.That(vorhanden, Is.Not.Null.And.Not.EqualTo(DBNull.Value));
        var repository = new SignalRepository(verbindung);
        Assert.That(await repository.LiesAsync(), Is.Empty);

        Assert.That(await repository.AnlegenAsync(Wartet, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(Fragen, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        var geaendert = Wartet with { Bezeichnung = "Noch nicht", Farbe = "orange" };
        Assert.That(await repository.AendernAsync(geaendert, 1, Jetzt.AddMinutes(1)), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { geaendert, Fragen }));
        Assert.That(await repository.EntfernenAsync(Wartet.Schluessel), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await repository.EntfernenAsync(Wartet.Schluessel), Is.EqualTo(SignalAusgang.Unbekannt));
        Assert.That(await repository.AendernAsync(geaendert, 1, Jetzt), Is.EqualTo(SignalAusgang.Unbekannt));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Fragen }));
    }

    [Test]
    public async Task Datenbank_unterscheidet_Schluesselkonflikt_und_BezeichnungsohneGrossKlein()
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new SignalRepository(datenbank.Verbindungszeichenfolge);
        Assert.That(await repository.AnlegenAsync(Fragen, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await repository.AnlegenAsync(Fragen with { Bezeichnung = "Andere Bezeichnung" }, 1, Jetzt),
            Is.EqualTo(SignalAusgang.SchluesselVergeben));
        Assert.That(await repository.AnlegenAsync(Wartet with { Bezeichnung = "ich habe fragen" }, 1, Jetzt),
            Is.EqualTo(SignalAusgang.BezeichnungVergeben));
        Assert.That(await repository.AnlegenAsync(Wartet, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await repository.AendernAsync(Wartet with { Bezeichnung = "ICH HABE FRAGEN" }, 1, Jetzt),
            Is.EqualTo(SignalAusgang.BezeichnungVergeben));
        Assert.That(await repository.AendernAsync(Wartet with { Bezeichnung = "FÄLLIG" }, 1, Jetzt),
            Is.EqualTo(SignalAusgang.BezeichnungVergeben));
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Fragen, Wartet }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Zwischen_Zaehlen_und_Einfuegen_haelt_die_Sperre_den_zweiten_Schreiber_auf(bool anDerObergrenze)
    {
        await using var datenbank = await EingerichteteDatenbankAsync();
        var repository = new SignalRepository(datenbank.Verbindungszeichenfolge);
        var zweitesSignal = Fragen;
        var erwarteterAusgang = SignalAusgang.SchluesselVergeben;
        var erwarteteAnzahl = 1;
        if (anDerObergrenze)
        {
            await Lege49SignaleAnAsync(repository);
            zweitesSignal = Wartet;
            erwarteterAusgang = SignalAusgang.ZuViele;
            erwarteteAnzahl = 50;
        }

        var halt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var hakenErreicht = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var langsamer = new SignalRepository(datenbank.Verbindungszeichenfolge, _ =>
        {
            hakenErreicht.SetResult();
            return halt.Task;
        });
        var erster = langsamer.AnlegenAsync(Fragen, 1, Jetzt);
        Task<SignalAusgang> zweiter;
        try
        {
            var naechster = await Task.WhenAny(erster, hakenErreicht.Task).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.That(naechster, Is.SameAs(hakenErreicht.Task), "Transaktion steht nach dem Zählen am Haken.");
            await PruefeSperreAsync(datenbank.Verbindungszeichenfolge);
            zweiter = repository.AnlegenAsync(zweitesSignal, 1, Jetzt);
        }
        finally
        {
            halt.TrySetResult();
            await erster;
        }

        Assert.That(await erster, Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await zweiter, Is.EqualTo(erwarteterAusgang));
        Assert.That(await repository.LiesAsync(), Has.Count.EqualTo(erwarteteAnzahl));
    }

    private static async Task Lege49SignaleAnAsync(SignalRepository repository)
    {
        for (var nummer = 0; nummer < 49; nummer++)
        {
            var signal = new Signal($"signal{nummer}", $"Signal {nummer}", "amber");
            Assert.That(await repository.AnlegenAsync(signal, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        }
    }

    internal static async Task PruefeSperreAsync(string verbindung)
    {
        await using var probe = new SqlConnection(verbindung);
        await probe.OpenAsync();
        await using var command = probe.CreateCommand();
        command.CommandText = """
            SET LOCK_TIMEOUT 0;
            SELECT COUNT(*)
              FROM dbo.Signaleinrichtung WITH (UPDLOCK, HOLDLOCK, INDEX(PK_Signaleinrichtung));
            """;
        var fehler = Assert.ThrowsAsync<SqlException>(async () => { await command.ExecuteScalarAsync(); });
        Assert.That(fehler?.Number, Is.EqualTo(1222));
    }

    internal static async Task<Testdatenbank> EingerichteteDatenbankAsync()
    {
        var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        try
        {
            var einrichtung = new Einrichtung(new BenutzerRepository(datenbank.Verbindungszeichenfolge), new Zufall(), TimeProvider.System);
            var ergebnis = await einrichtung.SuperadminFestlegenAsync("superadmin-test-passwort");
            Assert.That(ergebnis.Ausgang, Is.EqualTo(Einrichtungsausgang.Festgelegt));
            return datenbank;
        }
        catch
        {
            await datenbank.DisposeAsync();
            throw;
        }
    }
}

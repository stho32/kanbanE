using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Signale;

namespace KanbanE.BL.IntegrationTests.Signale;

// B0583 (R00050 K3, PO #110; Angriffsmatrix I0110 M3, M5, M6, M7): die Pflege schreibt die Einrichtung, die Identität bleibt.
[TestFixture]
public sealed class SignalIdentitaetPflegeTests
{
    private static readonly DateTimeOffset Jetzt = SignalRepositoryTests.Jetzt;
    private static readonly Signal Fragen = SignalRepositoryTests.Fragen;
    private static readonly Signal Wartet = SignalRepositoryTests.Wartet;

    [Test]
    public async Task M3_Wenn_ein_Signal_entfernt_und_neu_angelegt_wird_dann_bleibt_seine_Identitaet_und_es_steht_am_Ende()
    {
        await using var datenbank = await SignalRepositoryTests.EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new SignalRepository(verbindung);
        await repository.AnlegenAsync(Fragen, 1, Jetzt);
        await repository.AnlegenAsync(Wartet, 1, Jetzt);
        var idVorher = await IdAsync(verbindung, "fragen");

        Assert.That(await repository.EntfernenAsync("fragen"), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await IdAsync(verbindung, "fragen"), Is.EqualTo(idVorher), "Entfernen löscht nur die Einrichtung");
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signaleinrichtung;"), Is.EqualTo(1));
        Assert.That(await repository.AnlegenAsync(new Signal("neu", "Neu", "teal"), 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await IdAsync(verbindung, "neu"), Is.Not.EqualTo(idVorher), "ein anderer Schlüssel bekommt nie die Identität eines entfernten");
        var wieder = new Signal("fragen", "Fragen offen", "blue");
        Assert.That(await repository.AnlegenAsync(wieder, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));

        Assert.That(await IdAsync(verbindung, "fragen"), Is.EqualTo(idVorher), "Wiederanlegen nimmt dieselbe Identität");
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Wartet, new Signal("neu", "Neu", "teal"), wieder }));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signal;"), Is.EqualTo(3));
    }

    [Test]
    public async Task M5_Wenn_ein_entferntes_Signal_geaendert_werden_soll_dann_ist_es_unbekannt_und_keine_Einrichtung_entsteht()
    {
        await using var datenbank = await SignalRepositoryTests.EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new SignalRepository(verbindung);
        await repository.AnlegenAsync(Fragen, 1, Jetzt);
        await repository.EntfernenAsync("fragen");

        var ausgang = await repository.AendernAsync(Fragen with { Bezeichnung = "X", Farbe = "red" }, 1, Jetzt);

        Assert.That(ausgang, Is.EqualTo(SignalAusgang.Unbekannt));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signaleinrichtung;"), Is.Zero);
        Assert.That(await repository.EntfernenAsync("fragen"), Is.EqualTo(SignalAusgang.Unbekannt), "zweites Entfernen findet keine Einrichtung");
    }

    [Test]
    public async Task M6_Wenn_viele_Signale_angelegt_und_entfernt_wurden_dann_zaehlt_die_Obergrenze_nur_die_Einrichtungen()
    {
        await using var datenbank = await SignalRepositoryTests.EingerichteteDatenbankAsync();
        var repository = new SignalRepository(datenbank.Verbindungszeichenfolge);
        for (var nummer = 0; nummer < 60; nummer++)
        {
            var signal = new Signal($"weg{nummer}", $"Weg {nummer}", "amber");
            Assert.That(await repository.AnlegenAsync(signal, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
            Assert.That(await repository.EntfernenAsync(signal.Schluessel), Is.EqualTo(SignalAusgang.Erfolg));
        }

        for (var nummer = 0; nummer < 49; nummer++)
        {
            Assert.That(await repository.AnlegenAsync(new Signal($"da{nummer}", $"Da {nummer}", "amber"), 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg));
        }

        Assert.That(await repository.AnlegenAsync(Fragen, 1, Jetzt), Is.EqualTo(SignalAusgang.Erfolg), "das 50.");
        Assert.That(await repository.AnlegenAsync(Wartet, 1, Jetzt), Is.EqualTo(SignalAusgang.ZuViele), "das 51.");
        Assert.That(await repository.AnlegenAsync(new Signal("weg1", "Weg wieder", "red"), 1, Jetzt), Is.EqualTo(SignalAusgang.ZuViele),
            "auch ein früher entferntes zählt erst mit seiner Einrichtung");
    }

    [Test]
    public async Task M7_Wenn_zwei_ein_entferntes_Signal_gleichzeitig_neu_anlegen_dann_gelingt_eines_und_das_andere_ist_vergeben()
    {
        await using var datenbank = await SignalRepositoryTests.EingerichteteDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var repository = new SignalRepository(verbindung);
        await repository.AnlegenAsync(Fragen, 1, Jetzt);
        await repository.EntfernenAsync("fragen");
        var halt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var hakenErreicht = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var langsamer = new SignalRepository(verbindung, _ =>
        {
            hakenErreicht.SetResult();
            return halt.Task;
        });

        var erster = langsamer.AnlegenAsync(Fragen, 1, Jetzt);
        Task<SignalAusgang> zweiter;
        try
        {
            await Task.WhenAny(erster, hakenErreicht.Task).WaitAsync(TimeSpan.FromSeconds(10));
            await SignalRepositoryTests.PruefeSperreAsync(verbindung);
            zweiter = repository.AnlegenAsync(Fragen with { Bezeichnung = "Andere" }, 1, Jetzt);
        }
        finally
        {
            halt.TrySetResult();
            await erster;
        }

        Assert.That(await erster, Is.EqualTo(SignalAusgang.Erfolg));
        Assert.That(await zweiter, Is.EqualTo(SignalAusgang.SchluesselVergeben));
        Assert.That(await Datenbank.ZaehleAsync(verbindung, "SELECT COUNT(*) FROM dbo.Signal;"), Is.EqualTo(1), "nie zwei Identitäten");
        Assert.That(await repository.LiesAsync(), Is.EqualTo(new[] { Fragen }));
    }

    private static async Task<object?> IdAsync(string verbindung, string schluessel) =>
        await Datenbank.LiesWertAsync(verbindung, $"SELECT Id FROM dbo.Signal WHERE Schluessel = '{schluessel}';");
}

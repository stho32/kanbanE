using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Tests.Ereignisse;

[TestFixture]
public sealed class EreignisverteilerTests
{
    private static readonly DateTimeOffset Zeit = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_ein_Ereignis_gemeldet_wird_dann_erreicht_es_nur_die_Abos_dieses_Boards()
    {
        var verteiler = new Ereignisverteiler();
        using var eins = verteiler.Abonniere(1);
        using var zwei = verteiler.Abonniere(2);

        await verteiler.MeldenAsync(Ereignis(10, 1));

        Assert.That(eins.Meldungen.TryRead(out var gelesen), Is.True);
        Assert.That(gelesen?.Nr, Is.EqualTo(10));
        Assert.That(zwei.Meldungen.TryRead(out _), Is.False);
    }

    [Test]
    public async Task Wenn_zwei_Abos_desselben_Boards_offen_sind_dann_erhalten_beide_das_Ereignis()
    {
        var verteiler = new Ereignisverteiler();
        using var erstes = verteiler.Abonniere(1);
        using var zweites = verteiler.Abonniere(1);

        await verteiler.MeldenAsync(Ereignis(10, 1));

        Assert.That(erstes.Meldungen.TryRead(out _), Is.True);
        Assert.That(zweites.Meldungen.TryRead(out _), Is.True);
    }

    [Test]
    public async Task Wenn_ein_Abo_nicht_liest_dann_wird_es_beim_Ueberlauf_geschlossen_und_die_anderen_bleiben()
    {
        var verteiler = new Ereignisverteiler();
        using var traege = verteiler.Abonniere(1);
        using var flink = verteiler.Abonniere(1);

        for (var nummer = 1; nummer <= 32; nummer++)
        {
            await verteiler.MeldenAsync(Ereignis(nummer, 1));
            Assert.That(flink.Meldungen.TryRead(out _), Is.True);
        }

        Assert.That(traege.IstUebergelaufen.IsCancellationRequested, Is.False, "32 Meldungen passen noch in den Kanal");
        await verteiler.MeldenAsync(Ereignis(33, 1));

        Assert.That(traege.IstUebergelaufen.IsCancellationRequested, Is.True);
        Assert.That(flink.IstUebergelaufen.IsCancellationRequested, Is.False);
        Assert.That(flink.Meldungen.TryRead(out var gelesen), Is.True);
        Assert.That(gelesen?.Nr, Is.EqualTo(33));
        await verteiler.MeldenAsync(Ereignis(34, 1));
        Assert.That(flink.Meldungen.TryRead(out _), Is.True, "das lesende Abo bekommt weiter Meldungen");
    }

    [Test]
    public async Task Wenn_ein_Abo_entsorgt_wird_dann_endet_sein_Kanal_und_es_erhaelt_nichts_mehr()
    {
        var verteiler = new Ereignisverteiler();
        var abo = verteiler.Abonniere(1);
        abo.Dispose();

        await verteiler.MeldenAsync(Ereignis(10, 1));

        Assert.That(abo.Meldungen.Completion.IsCompleted, Is.True);
        Assert.That(abo.Meldungen.TryRead(out _), Is.False);
    }

    [Test]
    public async Task Wenn_ein_Ueberlauf_das_Abo_entfernt_hat_dann_bleibt_das_Entsorgen_folgenlos()
    {
        var verteiler = new Ereignisverteiler();
        var abo = verteiler.Abonniere(1);
        for (var nummer = 1; nummer <= 33; nummer++)
        {
            await verteiler.MeldenAsync(Ereignis(nummer, 1));
        }

        Assert.That(abo.IstUebergelaufen.IsCancellationRequested, Is.True);
        Assert.DoesNotThrow(abo.Dispose);
        await verteiler.MeldenAsync(Ereignis(34, 1));
    }

    private static GeschriebenesEreignis Ereignis(long nr, int boardId) => new(nr, boardId, "info.geaendert", Zeit);
}

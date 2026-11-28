
namespace KanbanE.BL.Tests.Benutzer.Pruefplatz;

[TestFixture]
public class PruefplatzTests
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Zehn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [TestCase(8, 4)]
    [TestCase(3, 1)]
    [TestCase(1, 1)]
    [TestCase(2, 1)]
    [TestCase(64, 32)]
    public void Wenn_der_rechner_so_viele_kerne_hat_dann_gibt_es_die_haelfte_aber_mindestens_einen_platz(int kerne, int erwartet)
    {
        Assert.That(BL.Benutzer.Pruefplatz.Pruefplatz.AnzahlPlaetze(kerne), Is.EqualTo(erwartet));
    }

    [Test]
    public async Task Wenn_beide_plaetze_belegt_sind_dann_wartet_der_dritte_eine_sekunde_und_erhaelt_dann_keinen()
    {
        var uhr = new GestellteUhr(Zehn);
        var pruefplatz = new BL.Benutzer.Pruefplatz.Pruefplatz(4, uhr);
        using var erster = await pruefplatz.BelegeAsync(CancellationToken.None).WaitAsync(Frist);
        using var zweiter = await pruefplatz.BelegeAsync(CancellationToken.None).WaitAsync(Frist);

        var dritter = pruefplatz.BelegeAsync(CancellationToken.None);
        var vorDerFrist = uhr.AnzahlOffenerZeitgeber;
        uhr.Jetzt = Zehn.AddSeconds(0.9);
        var nachNeunZehntel = uhr.AnzahlOffenerZeitgeber;
        uhr.Jetzt = Zehn.AddSeconds(1);

        Assert.That(erster, Is.Not.Null);
        Assert.That(zweiter, Is.Not.Null);
        Assert.That(vorDerFrist, Is.EqualTo(1), "der dritte wartet mit einer laufenden Belegfrist");
        Assert.That(nachNeunZehntel, Is.EqualTo(1), "nach 0,9 s läuft die Belegfrist noch");
        Assert.That(await dritter.WaitAsync(Frist), Is.Null);
        Assert.That(uhr.AnzahlOffenerZeitgeber, Is.EqualTo(0), "der Zeitgeber der Belegfrist ist aufgeräumt");
    }

    [Test]
    public async Task Wenn_ein_platz_frei_wird_dann_kommt_der_wartende_sofort_durch_und_der_abgelaufene_blockiert_nichts()
    {
        var uhr = new GestellteUhr(Zehn);
        var pruefplatz = new BL.Benutzer.Pruefplatz.Pruefplatz(2, uhr);
        var erster = await pruefplatz.BelegeAsync(CancellationToken.None).WaitAsync(Frist);
        var abgelaufen = pruefplatz.BelegeAsync(CancellationToken.None);
        uhr.Jetzt = Zehn.AddSeconds(1);
        Assert.That(await abgelaufen.WaitAsync(Frist), Is.Null);

        var wartender = pruefplatz.BelegeAsync(CancellationToken.None);
        erster!.Dispose();

        using var platz = await wartender.WaitAsync(Frist);
        Assert.That(platz, Is.Not.Null);
        Assert.That(uhr.AnzahlOffenerZeitgeber, Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_ein_platz_zweimal_freigegeben_wird_dann_entsteht_kein_zusaetzlicher_platz()
    {
        var uhr = new GestellteUhr(Zehn);
        var pruefplatz = new BL.Benutzer.Pruefplatz.Pruefplatz(2, uhr);
        var erster = await pruefplatz.BelegeAsync(CancellationToken.None).WaitAsync(Frist);
        erster!.Dispose();
        erster.Dispose();

        using var neuerErster = await pruefplatz.BelegeAsync(CancellationToken.None).WaitAsync(Frist);
        var zweiter = pruefplatz.BelegeAsync(CancellationToken.None);
        uhr.Jetzt = Zehn.AddSeconds(1);

        Assert.That(neuerErster, Is.Not.Null);
        Assert.That(await zweiter.WaitAsync(Frist), Is.Null);
    }

    [Test]
    public async Task Wenn_der_aufrufer_abbricht_dann_wirft_das_belegen_und_gibt_keinen_platz_ab()
    {
        var uhr = new GestellteUhr(Zehn);
        var pruefplatz = new BL.Benutzer.Pruefplatz.Pruefplatz(2, uhr);
        using var erster = await pruefplatz.BelegeAsync(CancellationToken.None).WaitAsync(Frist);
        using var abbruch = new CancellationTokenSource();
        var wartender = pruefplatz.BelegeAsync(abbruch.Token);

        await abbruch.CancelAsync();

        Assert.That(async () => await wartender.WaitAsync(Frist), Throws.InstanceOf<OperationCanceledException>());
        erster!.Dispose();
        using var wieder = await pruefplatz.BelegeAsync(CancellationToken.None).WaitAsync(Frist);
        Assert.That(wieder, Is.Not.Null);
    }
}

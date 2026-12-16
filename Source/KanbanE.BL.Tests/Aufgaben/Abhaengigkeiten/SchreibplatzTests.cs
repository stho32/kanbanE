using KanbanE.BL.Aufgaben.Abhaengigkeiten;
using KanbanE.BL.Tests.Benutzer;

namespace KanbanE.BL.Tests.Aufgaben.Abhaengigkeiten;

// B1803 (R00166 K11, Angriffsmatrix I0109 W16, W17): der Schreibplatz ohne Datenbank, mit gestellter Uhr.
[TestFixture]
public sealed class SchreibplatzTests
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Zehn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_vier_Schreiber_kommen_und_die_Grenze_zwei_ist_dann_haelt_einer_zwei_warten_und_einer_wird_abgewiesen()
    {
        var uhr = new GestellteUhr(Zehn);
        var platz = new Schreibplatz(uhr, hoechsteWartende: 2);
        using var halter = await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist);
        var zweiter = platz.BetretenAsync(CancellationToken.None);
        var dritter = platz.BetretenAsync(CancellationToken.None);

        var vierter = await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist);

        Assert.That(halter, Is.Not.Null);
        Assert.That(zweiter.IsCompleted, Is.False, "der zweite wartet");
        Assert.That(dritter.IsCompleted, Is.False, "der dritte wartet");
        Assert.That(vierter, Is.Null, "der vierte findet die Warteschlange voll und wird sofort abgewiesen");
        Assert.That(uhr.AnzahlOffenerZeitgeber, Is.EqualTo(2), "zwei Wartende, zwei laufende Fristen");
    }

    [Test]
    public async Task Wenn_der_Halter_frei_gibt_dann_kommt_der_naechste_Wartende_durch_und_die_Warteschlange_ist_wieder_frei()
    {
        var platz = new Schreibplatz(new GestellteUhr(Zehn), hoechsteWartende: 1);
        var halter = await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist);
        var wartender = platz.BetretenAsync(CancellationToken.None);
        Assert.That(await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist), Is.Null, "Positivkontrolle: die Warteschlange war voll");

        halter!.Dispose();
        using var zweiter = await wartender.WaitAsync(Frist);
        var neuerWartender = platz.BetretenAsync(CancellationToken.None);

        Assert.That(zweiter, Is.Not.Null);
        Assert.That(neuerWartender.IsCompleted, Is.False, "der Zähler der Wartenden ist wieder auf null: der neue wartet, statt abgewiesen zu werden");
        zweiter!.Dispose();
        using var dritter = await neuerWartender.WaitAsync(Frist);
        Assert.That(dritter, Is.Not.Null);
    }

    [Test]
    public async Task Wenn_die_Wartefrist_fuenf_Sekunden_ablaeuft_dann_wird_der_Wartende_abgewiesen_und_der_Platz_bleibt_beim_Halter()
    {
        var uhr = new GestellteUhr(Zehn);
        var platz = new Schreibplatz(uhr);
        using var halter = await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist);
        var wartender = platz.BetretenAsync(CancellationToken.None);

        uhr.Jetzt = Zehn.AddSeconds(4.9);
        Assert.That(wartender.IsCompleted, Is.False, "nach 4,9 s wartet er noch");
        uhr.Jetzt = Zehn.AddSeconds(5);

        Assert.That(await wartender.WaitAsync(Frist), Is.Null);
        Assert.That(uhr.AnzahlOffenerZeitgeber, Is.Zero, "die Frist ist aufgeräumt");
    }

    [Test]
    public async Task Wenn_ein_Wartender_abbricht_dann_wird_der_Abbruch_weitergegeben_und_kein_Platz_geht_verloren()
    {
        var platz = new Schreibplatz(new GestellteUhr(Zehn));
        var halter = await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist);
        using var abbruch = new CancellationTokenSource();
        var wartender = platz.BetretenAsync(abbruch.Token);

        await abbruch.CancelAsync();

        Assert.ThrowsAsync<OperationCanceledException>(async () => await wartender.WaitAsync(Frist));
        halter!.Dispose();
        using var naechster = await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist);
        Assert.That(naechster, Is.Not.Null);
    }

    [Test]
    public async Task Wenn_ein_Platz_zweimal_freigegeben_wird_dann_zaehlt_es_einmal()
    {
        var platz = new Schreibplatz(new GestellteUhr(Zehn));
        var halter = await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist);
        halter!.Dispose();
        halter.Dispose();

        using var erster = await platz.BetretenAsync(CancellationToken.None).WaitAsync(Frist);
        var zweiter = platz.BetretenAsync(CancellationToken.None);

        Assert.That(erster, Is.Not.Null);
        Assert.That(zweiter.IsCompleted, Is.False, "es gibt nur einen Platz");
    }

    [Test]
    public void Die_Standardgrenze_ist_32_Wartende_ohne_den_Halter()
    {
        Assert.That(Schreibplatz.HoechsteWartende, Is.EqualTo(32));
        Assert.That(Schreibplatz.Standardfrist, Is.EqualTo(TimeSpan.FromSeconds(5)));
    }
}

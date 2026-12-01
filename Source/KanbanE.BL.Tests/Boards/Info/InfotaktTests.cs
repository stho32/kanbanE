using KanbanE.BL.Boards.Info;

namespace KanbanE.BL.Tests.Boards.Info;

[TestFixture]
public sealed class InfotaktTests
{
    [Test]
    public void Wenn_weniger_als_eine_Sekunde_vergangen_ist_dann_wird_der_Takt_abgewiesen()
    {
        var uhr = new Millisekundenuhr();
        var takt = new Infotakt(uhr);

        Assert.That(takt.Reserviere(1), Is.True);
        uhr.Vorruecken(999);
        Assert.That(takt.Reserviere(1), Is.False);
    }

    [Test]
    public void Wenn_genau_eine_Sekunde_seit_der_letzten_Reservierung_vergangen_ist_dann_wird_wieder_reserviert()
    {
        var uhr = new Millisekundenuhr();
        var takt = new Infotakt(uhr);

        Assert.That(takt.Reserviere(1), Is.True);
        uhr.Vorruecken(1000);
        Assert.That(takt.Reserviere(1), Is.True);
    }

    [Test]
    public void Wenn_eine_Reservierung_abgewiesen_wird_dann_beginnt_die_Sekunde_nicht_neu()
    {
        var uhr = new Millisekundenuhr();
        var takt = new Infotakt(uhr);

        Assert.That(takt.Reserviere(1), Is.True);
        uhr.Vorruecken(600);
        Assert.That(takt.Reserviere(1), Is.False);
        uhr.Vorruecken(400);
        Assert.That(takt.Reserviere(1), Is.True);
    }

    [Test]
    public void Wenn_ein_anderes_Board_reserviert_dann_laeuft_sein_Takt_unabhaengig()
    {
        var uhr = new Millisekundenuhr();
        var takt = new Infotakt(uhr);

        Assert.That(takt.Reserviere(1), Is.True);
        uhr.Vorruecken(10);
        Assert.That(takt.Reserviere(2), Is.True);
        Assert.That(takt.Reserviere(1), Is.False);
        Assert.That(takt.Reserviere(2), Is.False);
    }

    private sealed class Millisekundenuhr : TimeProvider
    {
        private long _millisekunden;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => _millisekunden;
        public void Vorruecken(long millisekunden) => _millisekunden += millisekunden;
    }
}

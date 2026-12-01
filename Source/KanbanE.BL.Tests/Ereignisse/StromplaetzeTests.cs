using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Tests.Ereignisse;

[TestFixture]
public sealed class StromplaetzeTests
{
    [Test]
    public void Wenn_ein_Benutzer_zehn_Plaetze_belegt_dann_wird_der_elfte_abgewiesen_und_meldet_die_Belegung()
    {
        var plaetze = new Stromplaetze();

        for (var nummer = 1; nummer <= 10; nummer++)
        {
            Assert.That(plaetze.Belege(7, out var offen), Is.True, "Platz " + nummer);
            Assert.That(offen, Is.EqualTo(nummer));
        }

        Assert.That(plaetze.Belege(7, out var belegt), Is.False);
        Assert.That(belegt, Is.EqualTo(10));
    }

    [Test]
    public void Wenn_ein_Platz_frei_wird_dann_kann_er_wieder_belegt_werden()
    {
        var plaetze = new Stromplaetze();
        for (var nummer = 1; nummer <= 10; nummer++)
        {
            plaetze.Belege(7, out _);
        }

        plaetze.Gib(7);

        Assert.That(plaetze.Belege(7, out var offen), Is.True);
        Assert.That(offen, Is.EqualTo(10));
        Assert.That(plaetze.Belege(7, out _), Is.False);
    }

    [Test]
    public void Wenn_ein_anderer_Benutzer_belegt_dann_zaehlt_er_getrennt()
    {
        var plaetze = new Stromplaetze();
        for (var nummer = 1; nummer <= 10; nummer++)
        {
            plaetze.Belege(7, out _);
        }

        Assert.That(plaetze.Belege(8, out var offen), Is.True);
        Assert.That(offen, Is.EqualTo(1));
    }

    [Test]
    public void Wenn_der_letzte_Platz_frei_wird_dann_beginnt_die_Zaehlung_wieder_bei_eins()
    {
        var plaetze = new Stromplaetze();
        plaetze.Belege(7, out _);
        plaetze.Gib(7);

        Assert.That(plaetze.Belege(7, out var offen), Is.True);
        Assert.That(offen, Is.EqualTo(1));
    }
}

using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

[TestFixture]
public class SitzungswertTests
{
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public void Wenn_mit_gestelltem_zufall_und_uhr_ausgestellt_wird_dann_ergeben_sich_wert_idhash_und_beide_enden()
    {
        var zufall = GestellterZufall.Aufsteigend(100, 32);

        var sitzung = Sitzungswert.StelleAus(zufall, Beginn);

        Assert.That(sitzung.Wert, Is.EqualTo("ZGVmZ2hpamtsbW5vcHFyc3R1dnd4eXp7fH1-f4CBgoM"));
        Assert.That(sitzung.Wert, Has.Length.EqualTo(43));
        Assert.That(sitzung.IdHash, Is.EqualTo("45827150f595bab19278b82d22eba203d126486c59732655abb65ea67d209ee6"));
        Assert.That(sitzung.Beginn, Is.EqualTo(Beginn));
        Assert.That(sitzung.Leerlaufende, Is.EqualTo(new DateTimeOffset(2026, 11, 28, 22, 0, 0, TimeSpan.Zero)));
        Assert.That(sitzung.Ablauf, Is.EqualTo(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero)));
    }

    [Test]
    public void Wenn_der_idhash_aus_dem_cookiewert_gebildet_wird_dann_gleicht_er_dem_der_ausstellung()
    {
        var sitzung = Sitzungswert.StelleAus(GestellterZufall.Aufsteigend(7, 32), Beginn);

        var idHash = Sitzungswert.IdHashVon(sitzung.Wert);

        Assert.That(idHash, Is.EqualTo(sitzung.IdHash));
        Assert.That(idHash, Does.Match("^[0-9a-f]{64}$"));
    }

    [Test]
    public void Wenn_der_zufall_nicht_32_byte_lang_ist_dann_wird_nicht_ausgestellt()
    {
        Assert.Throws<ArgumentException>(() => Sitzungswert.StelleAus(GestellterZufall.Aufsteigend(0, 16), Beginn));
    }
}

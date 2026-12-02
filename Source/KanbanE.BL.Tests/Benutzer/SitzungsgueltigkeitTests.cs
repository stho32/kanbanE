using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

[TestFixture]
public class SitzungsgueltigkeitTests
{
    private static readonly DateTimeOffset Beginn = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    [TestCase(0, true)]
    [TestCase(11 * 60 + 59, true)]
    [TestCase(12 * 60, false)]
    [TestCase(13 * 60, false)]
    public void Wenn_seit_dem_letzten_sehen_minuten_vergangen_sind_dann_gilt_die_sitzung_nur_unter_12_stunden(int minutenSeitZuletztGesehen, bool erwartet)
    {
        var sitzung = new GespeicherteSitzung(1, "superadmin", "sa", true, Beginn, Beginn.AddDays(7), false);

        var istGueltig = Sitzungsgueltigkeit.IstGueltig(sitzung, Beginn.AddMinutes(minutenSeitZuletztGesehen));

        Assert.That(istGueltig, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_die_sitzung_immer_wieder_gesehen_wird_dann_endet_sie_trotzdem_nach_7_tagen()
    {
        var ablauf = Beginn.AddDays(7);
        var kurzVorAblauf = new GespeicherteSitzung(1, "superadmin", "sa", true, ablauf.AddMinutes(-10), ablauf, false);
        var nachAblauf = new GespeicherteSitzung(1, "superadmin", "sa", true, ablauf.AddMinutes(-1), ablauf, false);

        Assert.That(Sitzungsgueltigkeit.IstGueltig(kurzVorAblauf, ablauf.AddMinutes(-1)), Is.True);
        Assert.That(Sitzungsgueltigkeit.IstGueltig(nachAblauf, ablauf), Is.False);
    }

    [TestCase(4, false)]
    [TestCase(5, true)]
    [TestCase(30, true)]
    public void Wenn_minuten_seit_dem_letzten_vermerk_vergangen_sind_dann_wird_erst_ab_5_minuten_neu_vermerkt(int minuten, bool erwartet)
    {
        var sitzung = new GespeicherteSitzung(1, "superadmin", "sa", true, Beginn, Beginn.AddDays(7), false);

        var mussVermerken = Sitzungsgueltigkeit.IstZuletztGesehenZuVermerken(sitzung, Beginn.AddMinutes(minuten));

        Assert.That(mussVermerken, Is.EqualTo(erwartet));
    }
}

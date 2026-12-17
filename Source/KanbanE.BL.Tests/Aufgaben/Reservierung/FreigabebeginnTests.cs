using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Reservierung;

namespace KanbanE.BL.Tests.Aufgaben.Reservierung;

// R00165 B1772, Angriffsmatrix I0074 D5 (Muss: ungültig wird nie wie fehlend gelesen), D8 (Muss: auch 6 Nachkommastellen), E2, E7, M9, M13, M14.
[TestFixture]
public sealed class FreigabebeginnTests
{
    private static readonly DateTimeOffset Acht = new(2026, 12, 15, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public void Wenn_der_Parameter_fehlt_dann_gibt_es_keinen_Vergleich()
    {
        Assert.That(Freigabebeginn.Lies(new Abfragewert(null, false)), Is.TypeOf<Beginnlesung.KeinBeginn>());
    }

    [TestCase("2026-12-15T08:00:00Z", 0)]
    [TestCase("2026-12-15T08:00:00+00:00", 0)]
    [TestCase("2026-12-15T08:00:00.5Z", 5_000_000)]
    [TestCase("2026-12-15T08:00:00.5+00:00", 5_000_000)]
    [TestCase("2026-12-15T08:00:00.714622+00:00", 7_146_220)]
    [TestCase("2026-12-15T08:00:00.1234567Z", 1_234_567)]
    [TestCase("2026-12-15T08:00:00.1234567+00:00", 1_234_567)]
    [TestCase("2026-12-15T10:00:00+02:00", 0)]
    [TestCase("2026-12-15T02:30:00-05:30", 0)]
    public void Wenn_die_Form_gueltig_ist_dann_ist_es_derselbe_Zeitpunkt_gleich_wie_er_geschrieben_ist(string text, long ticksNachDerSekunde)
    {
        var lesung = Freigabebeginn.Lies(new Abfragewert(text, false));

        Assert.That(lesung, Is.TypeOf<Beginnlesung.Gueltig>());
        Assert.That(((Beginnlesung.Gueltig)lesung).Beginn.UtcTicks, Is.EqualTo(Acht.UtcTicks + ticksNachDerSekunde));
    }

    [TestCase("0001-01-01T00:00:00Z")]
    [TestCase("9999-12-31T23:59:59.9999999Z")]
    public void Wenn_der_Zeitpunkt_am_Rand_des_Wertebereichs_liegt_dann_ist_er_gueltig_und_wirft_nie(string text)
    {
        Assert.That(Freigabebeginn.Lies(new Abfragewert(text, false)), Is.TypeOf<Beginnlesung.Gueltig>());
    }

    [TestCase("")]
    [TestCase("gestern")]
    [TestCase("kaputt")]
    [TestCase("2026-12-15")]
    [TestCase("2026")]
    [TestCase("2026-12-15T08:00:00")]
    [TestCase("2026-12-15T08:00:00.52324551Z")]
    [TestCase("2026-12-15T08:00:00.Z")]
    [TestCase("2026-12-15T08:00:00z")]
    [TestCase("2026-12-15 08:00:00Z")]
    [TestCase(" 2026-12-15T08:00:00Z")]
    [TestCase("2026-12-15T08:00:00Z ")]
    [TestCase("2026-12-15T08:00:00Z\0")]
    [TestCase("2026-12-15T08:00:00\0Z")]
    [TestCase("2026-12-15T08:00:00,5Z")]
    [TestCase("2026-12-15T08:00:00+0000")]
    [TestCase("2026-12-15T08:00:00+00")]
    [TestCase("2026-12-15T08:00:00-00:00")]
    [TestCase("2026-12-15T08:00:00+14:01")]
    [TestCase("0001-01-01T00:00:00+14:00")]
    [TestCase("2026-12-15T24:00:00Z")]
    [TestCase("2026-12-15T23:59:60Z")]
    [TestCase("15.12.2026 08:00:00 +00:00")]
    [TestCase("12/15/2026 08:00:00 +00:00")]
    [TestCase("Dec 15 2026 08:00:00 +00:00")]
    [TestCase("٢٠٢٦-١٢-١٥T٠٨:٠٠:٠٠Z")]
    [TestCase("2026-12-15T08:00:00Z,2026-12-15T08:00:01Z")]
    [TestCase("2026-12-15T08:00:00Z;2026-12-15T08:00:01Z")]
    [TestCase("2026-12-15T08:00:00 00:00")]
    public void Wenn_die_Form_nicht_streng_stimmt_dann_ist_sie_ungueltig_und_wird_nie_wie_fehlend_gelesen(string text)
    {
        Assert.That(Freigabebeginn.Lies(new Abfragewert(text, false)), Is.TypeOf<Beginnlesung.Ungueltig>());
    }

    [Test]
    public void Wenn_der_Wert_5000_Zeichen_hat_oder_mehrfach_kommt_dann_ist_er_ungueltig()
    {
        Assert.That(Freigabebeginn.Lies(new Abfragewert(new string('9', 5000), false)), Is.TypeOf<Beginnlesung.Ungueltig>());
        Assert.That(Freigabebeginn.Lies(new Abfragewert(null, true)), Is.TypeOf<Beginnlesung.Ungueltig>());
    }

    [Test]
    public void Wenn_der_Server_einen_Beginn_schreibt_dann_laeuft_er_durch_die_Form_rund_fuer_0_bis_7_Nachkommastellen()
    {
        foreach (var ticks in new long[] { 0, 1, 10, 5_000_000, 5_232_450, 5_232_455, 9_999_999 })
        {
            var beginn = new DateTimeOffset(Acht.UtcTicks + ticks, TimeSpan.Zero);
            var geschrieben = beginn.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz", System.Globalization.CultureInfo.InvariantCulture);

            var lesung = Freigabebeginn.Lies(new Abfragewert(geschrieben, false));

            Assert.That(lesung, Is.EqualTo(new Beginnlesung.Gueltig(beginn)), geschrieben);
        }
    }
}

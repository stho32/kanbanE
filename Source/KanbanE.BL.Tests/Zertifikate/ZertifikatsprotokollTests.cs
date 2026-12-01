using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.Tests.Zertifikate;

[TestFixture]
public class ZertifikatsprotokollTests
{
    [Test]
    public void Wenn_das_Blatt_29_Tage_vor_Ablauf_erneuert_wird_dann_nennt_das_Protokoll_beide_Ablaufdaten_und_366_Tage_Rest()
    {
        var jetzt = new DateTimeOffset(2027, 10, 30, 12, 0, 0, TimeSpan.Zero);
        var bestand = new SichergestellteZertifikate(new Serverzertifikat("Zertifikat", "PRIVATE KEY"), Ausstellart.NurServer,
            "Serverzertifikat läuft in 29 Tagen ab", jetzt.AddDays(29), jetzt.AddYears(1),
            new DateTimeOffset(2036, 11, 28, 12, 0, 0, TimeSpan.Zero), 4);

        var protokoll = Zertifikatsprotokoll.Aus(bestand, jetzt);

        Assert.That(protokoll.ServerAblauf, Is.EqualTo("2028-10-30T12:00:00Z"));
        Assert.That(protokoll.RestlaufzeitTage, Is.EqualTo(366));
        Assert.That(protokoll.CaAblauf, Is.EqualTo("2036-11-28T12:00:00Z"));
        Assert.That(protokoll.Erneuerung, Is.EqualTo(new Zertifikatsprotokoll.Erneuerungsmeldung(
            "Serverzertifikat läuft in 29 Tagen ab", "2027-11-28T12:00:00Z", "2028-10-30T12:00:00Z", 4)));
        Assert.That(protokoll.ToString(), Does.Not.Contain("PRIVATE KEY"));
        Assert.That(protokoll.CaRestlaufzeitWarnung, Is.Null);
    }

    [TestCase(89, Ausstellart.Keine, 89)]
    [TestCase(90, Ausstellart.ZertifizierungsstelleUndServer, null)]
    public void Wenn_die_CA_bald_ablaeuft_dann_warnt_das_Protokoll_strikt_unter_90_Tagen_ohne_Erneuerungszeile(
        int resttage, Ausstellart art, int? warnwert)
    {
        var caAblauf = new DateTimeOffset(2027, 1, 27, 12, 0, 0, TimeSpan.Zero);
        var jetzt = caAblauf.AddDays(-resttage);
        var bestand = new SichergestellteZertifikate(new Serverzertifikat("Zertifikat", "Schlüssel"), art,
            "keine Erneuerung", null, jetzt.AddDays(35), caAblauf, 4);

        var protokoll = Zertifikatsprotokoll.Aus(bestand, jetzt);

        Assert.That(protokoll.CaAblauf, Is.EqualTo("2027-01-27T12:00:00Z"));
        Assert.That(protokoll.CaRestlaufzeitWarnung, Is.EqualTo(warnwert));
        Assert.That(protokoll.Erneuerung, Is.Null);
    }
}

using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.Tests.Zertifikate;

[TestFixture]
public class ZertifikatsfristenTests
{
    private static readonly DateTimeOffset Ausstellzeit = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Serverablauf = new(2027, 11, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CaAblauf = new(2036, 11, 28, 12, 0, 0, TimeSpan.Zero);

    [TestCase(29, Ausstellart.NurServer, "läuft in 29 Tagen ab")]
    [TestCase(30, Ausstellart.Keine, "passen zum Rechner")]
    [TestCase(31, Ausstellart.Keine, "passen zum Rechner")]
    [TestCase(0, Ausstellart.NurServer, "abgelaufen")]
    [TestCase(-7, Ausstellart.NurServer, "abgelaufen")]
    public void Wenn_die_Restfrist_berechnet_wird_dann_zaehlt_die_strikte_Grenze(int resttage, Ausstellart art, string grund)
    {
        var sanListe = new SanListe(["nuc5"], []);
        var bestand = Bestand(sanListe, Ausstellzeit);

        var bedarf = Ausstellbedarf.Bestimme(bestand, sanListe, Serverablauf.AddDays(-resttage));

        Assert.That(bedarf.Art, Is.EqualTo(art));
        Assert.That(bedarf.Grund, Does.Contain(grund));
    }

    [Test]
    public void Wenn_die_Uhr_vor_dem_Beginn_des_Blattes_liegt_dann_wird_nur_der_Server_erneuert()
    {
        var sanListe = new SanListe(["nuc5"], []);
        var bestand = Bestand(sanListe, Ausstellzeit.AddMonths(6));

        var bedarf = Ausstellbedarf.Bestimme(bestand, sanListe, Ausstellzeit);

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.NurServer));
        Assert.That(bedarf.Grund, Does.Contain("noch nicht gültig"));
    }

    [TestCase(-3654, "noch nicht gültig")]
    [TestCase(3, "abgelaufen")]
    public void Wenn_die_CA_nicht_gueltig_ist_dann_wird_mit_Ablaufdatum_abgelehnt(int tageNachCaAblauf, string grund)
    {
        var sanListe = new SanListe(["nuc5"], []);
        var bestand = Bestand(sanListe, Ausstellzeit);

        var bedarf = Ausstellbedarf.Bestimme(bestand, sanListe, CaAblauf.AddDays(tageNachCaAblauf));

        Assert.That(bedarf.Art, Is.EqualTo(Ausstellart.Unmoeglich));
        Assert.That(bedarf.Grund, Does.Contain(grund).And.Contain("2036-11-28"));
    }

    private static Zertifikatsbestand Bestand(SanListe sanListe, DateTimeOffset serverAusstellzeit)
    {
        var aussteller = new Zertifikatsaussteller();
        var ca = aussteller.StelleZertifizierungsstelleAus("nuc5", Ausstellzeit);
        var server = aussteller.StelleServerzertifikatAus(ca, sanListe, serverAusstellzeit);
        return new Zertifikatsbestand(ca.ZertifikatPem, ca.SchluesselPem, server.ZertifikatPem, server.SchluesselPem);
    }
}

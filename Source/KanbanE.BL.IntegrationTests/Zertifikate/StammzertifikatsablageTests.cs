using KanbanE.BL.Start;
using KanbanE.BL.Zertifikate;

namespace KanbanE.BL.IntegrationTests.Zertifikate;

[TestFixture]
public sealed class StammzertifikatsablageTests
{
    [Test]
    [Platform(Include = "Linux")]
    public void Wenn_nur_ca_pem_lesbar_ist_dann_liefert_die_Ablage_das_Stammzertifikat()
    {
        using var bestand = new StammzertifikatTestbestand();
        var ca = bestand.StelleCaAus(2026, mitAngehaengtemSchluessel: true);
        File.SetUnixFileMode(bestand.CaSchluessel, UnixFileMode.None);
        Assert.Throws<UnauthorizedAccessException>(() => File.ReadAllText(bestand.CaSchluessel));
        var vorher = bestand.DateienImZertifikatsordner();

        var pem = bestand.Ablage.LiesStammzertifikat();

        Assert.That(pem.Equals(File.ReadAllText(bestand.CaPem), StringComparison.Ordinal), Is.True);
        Assert.That(Stammzertifikat.Bilde(pem).Pem.Equals(ca.ZertifikatPem, StringComparison.Ordinal), Is.True);
        Assert.That(bestand.DateienImZertifikatsordner(), Is.EqualTo(vorher));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Wenn_ca_pem_fehlt_dann_benennt_die_Ablage_Ordner_und_Handgriff(bool ordnerBesteht)
    {
        using var bestand = new StammzertifikatTestbestand();
        if (ordnerBesteht)
        {
            Directory.CreateDirectory(bestand.Ablage.Ordner);
        }

        var fehler = Assert.Throws<ZertifikateNichtVerfuegbarException>(() => bestand.Ablage.LiesStammzertifikat());

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain(bestand.Ablage.Ordner).And.Contain("Instanz zuerst einmal starten"));
        Assert.That(Directory.Exists(bestand.Ablage.Ordner), Is.EqualTo(ordnerBesteht));
        Assert.That(bestand.DateienImZertifikatsordner(), Is.Empty);
    }

    [Test]
    [Platform(Include = "Linux")]
    public void Wenn_ca_pem_nicht_lesbar_ist_dann_wird_nur_der_Grund_gemeldet()
    {
        using var bestand = new StammzertifikatTestbestand();
        bestand.StelleCaAus(2026);
        File.SetUnixFileMode(bestand.CaPem, UnixFileMode.None);
        Assert.Throws<UnauthorizedAccessException>(() => File.ReadAllText(bestand.CaPem));

        var fehler = Assert.Throws<ZertifikateNichtVerfuegbarException>(() => bestand.Ablage.LiesStammzertifikat());

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain(bestand.Ablage.Ordner).And.Contain("nicht lesbar").And.Not.Contain("BEGIN"));
    }

    [Test]
    [Platform(Include = "Linux")]
    public void Wenn_ca_pem_auf_ca_key_verweist_dann_wird_der_Verweis_nicht_geoeffnet()
    {
        using var bestand = new StammzertifikatTestbestand();
        var ca = bestand.StelleCaAus(2026);
        File.Delete(bestand.CaPem);
        File.CreateSymbolicLink(bestand.CaPem, bestand.CaSchluessel);
        Assert.That(File.ReadAllText(bestand.CaPem).Equals(ca.SchluesselPem, StringComparison.Ordinal), Is.True);

        var fehler = Assert.Throws<ZertifikateNichtVerfuegbarException>(() => bestand.Ablage.LiesStammzertifikat());

        Assert.That(fehler?.Code, Is.EqualTo(Startcode.Konfiguration));
        Assert.That(fehler?.Message, Does.Contain(bestand.Ablage.Ordner).And.Contain("Verweis").And.Not.Contain("BEGIN"));
    }
}

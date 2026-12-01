using KanbanE.BL.Instanz;

namespace KanbanE.BL.Tests.Instanz;

[TestFixture]
public class InstanzInteractorTests
{
    [Test]
    public void Wenn_adresse_port_und_version_bekannt_sind_dann_nennt_die_auskunft_beide()
    {
        var interactor = new InstanzInteractor("127.0.0.1", 51234, "0.1.0");

        var auskunft = interactor.Auskunft(Einrichtungsschritt.Offen);

        Assert.That(auskunft.Adresse, Is.EqualTo("https://127.0.0.1:51234"));
        Assert.That(auskunft.Version, Is.EqualTo("0.1.0"));
    }

    [Test]
    public void Wenn_eine_andere_adresse_und_ein_anderer_port_gelten_dann_nennt_die_auskunft_diese()
    {
        var interactor = new InstanzInteractor("10.0.0.7", 8080, "0.2.1");

        var auskunft = interactor.Auskunft(Einrichtungsschritt.Offen);

        Assert.That(auskunft.Adresse, Is.EqualTo("https://10.0.0.7:8080"));
        Assert.That(auskunft.Version, Is.EqualTo("0.2.1"));
    }

    [TestCase("::", "https://[::]:51234")]
    [TestCase("fd00::7", "https://[fd00::7]:51234")]
    [TestCase("nuc5", "https://nuc5:51234")]
    public void Wenn_die_adresse_ipv6_oder_ein_name_ist_dann_nennt_die_auskunft_eine_gueltige_https_adresse(string adresse, string erwartet)
    {
        var interactor = new InstanzInteractor(adresse, 51234, "0.1.0");

        var auskunft = interactor.Auskunft(Einrichtungsschritt.Offen);

        Assert.That(auskunft.Adresse, Is.EqualTo(erwartet));
    }

    [TestCase(Einrichtungsschritt.Offen, "offen")]
    [TestCase(Einrichtungsschritt.Ablage, "ablage")]
    [TestCase(Einrichtungsschritt.Abgeschlossen, "abgeschlossen")]
    public void Wenn_der_einrichtungszustand_bekannt_ist_dann_nennt_die_auskunft_ihn_neben_adresse_und_version(Einrichtungsschritt zustand, string erwartet)
    {
        var interactor = new InstanzInteractor("127.0.0.1", 51234, "0.1.0");

        var auskunft = interactor.Auskunft(zustand);

        Assert.That(auskunft.Einrichtung, Is.EqualTo(erwartet));
        Assert.That(auskunft.Adresse, Is.EqualTo("https://127.0.0.1:51234"));
        Assert.That(auskunft.Version, Is.EqualTo("0.1.0"));
    }
}

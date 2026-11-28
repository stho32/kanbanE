using KanbanE.Kern.Instanz;

namespace KanbanE.Einheitstests.Instanz;

[TestFixture]
public class InstanzInteractorTests
{
    [Test]
    public void Wenn_adresse_port_und_version_bekannt_sind_dann_nennt_die_auskunft_beide()
    {
        var interactor = new InstanzInteractor("127.0.0.1", 51234, "0.1.0");

        var auskunft = interactor.Auskunft();

        Assert.That(auskunft.Adresse, Is.EqualTo("http://127.0.0.1:51234"));
        Assert.That(auskunft.Version, Is.EqualTo("0.1.0"));
    }

    [Test]
    public void Wenn_eine_andere_adresse_und_ein_anderer_port_gelten_dann_nennt_die_auskunft_diese()
    {
        var interactor = new InstanzInteractor("10.0.0.7", 8080, "0.2.1");

        var auskunft = interactor.Auskunft();

        Assert.That(auskunft.Adresse, Is.EqualTo("http://10.0.0.7:8080"));
        Assert.That(auskunft.Version, Is.EqualTo("0.2.1"));
    }
}

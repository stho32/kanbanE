using KanbanE.BL.Konfiguration;

namespace KanbanE.BL.Tests.Konfiguration;

[TestFixture]
public class KonfigurationsdateiTests
{
    [Test]
    public void Wenn_ein_argument_konfiguration_gesetzt_ist_dann_gilt_sein_vollstaendiger_pfad()
    {
        var pfad = new Konfigurationsdatei().Ermittle(["--konfiguration", "unterordner/test.json"]);

        Assert.That(pfad, Is.EqualTo(Path.GetFullPath("unterordner/test.json")));
    }

    [Test]
    public void Wenn_kein_argument_gesetzt_ist_dann_liegt_die_datei_neben_dem_programm()
    {
        var pfad = new Konfigurationsdatei().Ermittle([]);

        Assert.That(pfad, Is.EqualTo(Path.Combine(AppContext.BaseDirectory, "kanbanE.json")));
    }
}

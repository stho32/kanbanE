using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

[TestFixture]
public class InstanzrechtTests
{
    [Test]
    public void Wenn_der_superadmin_fragt_dann_darf_er_benutzer_verwalten()
    {
        Assert.That(Instanzrecht.DarfBenutzerVerwalten(new AngemeldeterBenutzer(1, "superadmin", "sa", true, Sitzungswert.IdHashVon("sitzung"), false, null, Zugangsart.Sitzung)), Is.True);
    }

    [TestCase("mi")]
    [TestCase("jb")]
    public void Wenn_ein_anderer_benutzer_fragt_dann_darf_er_keine_benutzer_verwalten(string anmeldename)
    {
        Assert.That(Instanzrecht.DarfBenutzerVerwalten(new AngemeldeterBenutzer(2, anmeldename, anmeldename, false, Sitzungswert.IdHashVon("sitzung"), false, null, Zugangsart.Sitzung)), Is.False);
    }
}

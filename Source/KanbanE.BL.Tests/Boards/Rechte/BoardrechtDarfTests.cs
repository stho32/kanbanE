using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Tests.Boards.Rechte;

// I0093 B1394: die Regel „Superadmin darf alles am Board“ steht zusätzlich zur wirksamen Stufe, die das Lesen dem Superadmin schon als Administrator gibt
// (RechteRepository.LiesBoard); ohne diesen Test wäre sie eine überlebende Mutante der Abtastung, weil kein Weg sie allein trägt.
[TestFixture]
public sealed class BoardrechtDarfTests
{
    private static AngemeldeterBenutzer Benutzer(bool superadmin) => new(1, "x", "x", superadmin, "hash", false, 10, Zugangsart.Sitzung);

    private static SichtbaresBoard Board(Boardstufe recht) => new(1, "personal", "Personal", recht, new Nummernkreissicht(Nummernkreisart.Eigen, "PERS", 1));

    [TestCase(Boardstufe.Eingeladen)]
    [TestCase(Boardstufe.Bearbeiten)]
    [TestCase(Boardstufe.Administrator)]
    public void Wenn_der_Superadmin_fragt_dann_darf_er_jede_Stufe_auch_wenn_die_Sicht_des_Boards_ihm_weniger_gibt(Boardstufe gefragt)
    {
        Assert.That(RechteRepository.Darf(Benutzer(superadmin: true), Board(Boardstufe.Eingeladen), gefragt), Is.True);
    }

    [Test]
    public void Wenn_ein_anderer_Benutzer_fragt_dann_entscheidet_nur_die_Stufe_des_Boards()
    {
        var benutzer = Benutzer(superadmin: false);

        Assert.That(RechteRepository.Darf(benutzer, Board(Boardstufe.Eingeladen), Boardstufe.Bearbeiten), Is.False);
        Assert.That(RechteRepository.Darf(benutzer, Board(Boardstufe.Bearbeiten), Boardstufe.Bearbeiten), Is.True);
        Assert.That(RechteRepository.Darf(benutzer, Board(Boardstufe.Administrator), Boardstufe.Eingeladen), Is.True);
    }
}

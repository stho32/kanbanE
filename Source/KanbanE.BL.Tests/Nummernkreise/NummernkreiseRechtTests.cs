using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Nummernkreise;

// B0978 (R00100 K3; Angriffsmatrix I0025 R13): Nummernkreise pflegt nur der Superadmin mit Sitzung, nie ein Key, auch nicht der des Superadmins. Der Benutzer wird mit
// ausdrücklichem Zugang gebaut: ein Aufrufer, der den Zugang vergisst, baut keinen Sitzungsbenutzer.
public sealed class NummernkreiseRechtTests
{
    [TestCase(true, Zugangsart.Sitzung, true)]
    [TestCase(true, Zugangsart.Key, false)]
    [TestCase(false, Zugangsart.Sitzung, false)]
    [TestCase(false, Zugangsart.Key, false)]
    public void Pflegen_darf_nur_der_Superadmin_mit_Sitzung(bool istSuperadmin, Zugangsart zugang, bool erwartet)
    {
        var benutzer = new AngemeldeterBenutzer(1, "sa", "sa", istSuperadmin, "", false, null, zugang);

        var darfPflegen = Instanzrecht.DarfNummernkreisePflegen(benutzer);

        Assert.That(darfPflegen, Is.EqualTo(erwartet));
    }
}

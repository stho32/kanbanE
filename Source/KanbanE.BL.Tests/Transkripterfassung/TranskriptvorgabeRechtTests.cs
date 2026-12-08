using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Transkripterfassung;

// B0959 (R00098 K5): die Vorgabe setzt nur der Superadmin mit Sitzung, nie ein Key, auch nicht der des Superadmins.
public sealed class TranskriptvorgabeRechtTests
{
    [TestCase(true, Zugangsart.Sitzung, true)]
    [TestCase(true, Zugangsart.Key, false)]
    [TestCase(false, Zugangsart.Sitzung, false)]
    [TestCase(false, Zugangsart.Key, false)]
    public void Setzen_darf_nur_der_Superadmin_mit_Sitzung(bool istSuperadmin, Zugangsart zugang, bool erwartet)
    {
        var benutzer = new AngemeldeterBenutzer(1, "sa", "sa", istSuperadmin, "", false, null, zugang);

        Assert.That(Instanzrecht.DarfTranskriptvorgabeSetzen(benutzer), Is.EqualTo(erwartet));
    }
}

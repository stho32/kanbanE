using KanbanE.BL.Benutzerverwaltung;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

[TestFixture]
public sealed class BenutzerzustandTests
{
    [TestCase(false, "aktiv")]
    [TestCase(true, "muss-passwort-aendern")]
    public void Wenn_das_kennzeichen_muss_passwort_aendern_gelesen_wird_dann_ist_der_zustand_sein_name(bool mussPasswortAendern, string zustand)
    {
        Assert.That(Benutzerzustand.Aus(mussPasswortAendern), Is.EqualTo(zustand));
    }
}

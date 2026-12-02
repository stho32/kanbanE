using KanbanE.BL.Benutzerverwaltung;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

[TestFixture]
public sealed class BenutzerzustandTests
{
    [TestCase(false, "aktiv")]
    [TestCase(true, "muss-passwort-aendern")]
    public void Wenn_das_kennzeichen_muss_passwort_aendern_gelesen_wird_dann_ist_der_zustand_sein_name(bool mussPasswortAendern, string zustand)
    {
        Assert.That(Benutzerzustand.Aus(mussPasswortAendern, istGeloescht: false), Is.EqualTo(zustand));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Wenn_der_benutzer_geloescht_ist_dann_ist_der_zustand_geloescht_gleich_welche_pflicht(bool mussPasswortAendern)
    {
        Assert.That(Benutzerzustand.Aus(mussPasswortAendern, istGeloescht: true), Is.EqualTo("geloescht"));
    }
}

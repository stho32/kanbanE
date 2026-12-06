using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

// Angriffsmatrix I0233 R1 und R2: die Anmeldungen sieht nur der Superadmin mit Sitzung; jeder andere und jeder unbekannte Zugang bekommt Nein.
[TestFixture]
public class InstanzrechtAnmeldungenTests
{
    private const Zugangsart UnbekannteVierteArt = (Zugangsart)99;

    [TestCase(true, Zugangsart.Sitzung, true)]
    [TestCase(true, Zugangsart.Key, false)]
    [TestCase(false, Zugangsart.Sitzung, false)]
    [TestCase(false, Zugangsart.Key, false)]
    [TestCase(true, UnbekannteVierteArt, false)]
    [TestCase(false, UnbekannteVierteArt, false)]
    public void Wenn_rolle_und_zugang_gefragt_werden_dann_sieht_nur_der_superadmin_mit_sitzung_die_anmeldungen(bool istSuperadmin, Zugangsart zugang, bool erwartet)
    {
        var benutzer = new AngemeldeterBenutzer(1, "probe", "pr", istSuperadmin, "idhash", false, null, zugang);

        Assert.That(Instanzrecht.DarfAnmeldungenSehen(benutzer), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_der_zugang_beim_aufbau_fehlt_dann_gibt_es_den_aufbau_nicht()
    {
        var konstruktor = typeof(AngemeldeterBenutzer).GetConstructors().Single(info => info.GetParameters().Length > 1);

        var parameter = konstruktor.GetParameters().Single(eintrag => eintrag.ParameterType == typeof(Zugangsart));
        Assert.That(parameter.HasDefaultValue, Is.False, "ein Vorgabewert Sitzung öffnete jedem Aufrufer, der den Zugang vergisst, die Rechte der Sitzung (E6)");
    }
}

using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

// Angriffsmatrix I0206 A1, A3, A8, O8: die Anmeldung für einen abgebildeten Menschen richtet nur der Superadmin mit Sitzung ein; jeder andere und jeder
// unbekannte Zugang bekommt Nein. GET /api/wer nennt dasselbe Prädikat, damit die Oberfläche nichts anbietet, was der Weg mit 403 abweist.
[TestFixture]
public class InstanzrechtAnmeldungEinrichtenTests
{
    private const Zugangsart UnbekannteVierteArt = (Zugangsart)99;

    [TestCase(true, Zugangsart.Sitzung, true)]
    [TestCase(true, Zugangsart.Key, false)]
    [TestCase(false, Zugangsart.Sitzung, false)]
    [TestCase(false, Zugangsart.Key, false)]
    [TestCase(true, UnbekannteVierteArt, false)]
    [TestCase(false, UnbekannteVierteArt, false)]
    public void Wenn_rolle_und_zugang_gefragt_werden_dann_richtet_nur_der_superadmin_mit_sitzung_eine_anmeldung_ein(bool istSuperadmin, Zugangsart zugang, bool erwartet)
    {
        var benutzer = new AngemeldeterBenutzer(1, "probe", "pr", istSuperadmin, "idhash", false, null, zugang);

        Assert.That(Instanzrecht.DarfAnmeldungEinrichten(benutzer), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_das_kuerzel_sa_heisst_aber_kein_superadmin_ist_dann_gilt_das_recht_nicht()
    {
        var benutzer = new AngemeldeterBenutzer(2, "sa-name", "sa", false, "idhash", false, null, Zugangsart.Sitzung);

        Assert.That(Instanzrecht.DarfAnmeldungEinrichten(benutzer), Is.False, "Superadmin ist ein Recht der Benutzerzeile, nie das Kürzel sa");
    }
}

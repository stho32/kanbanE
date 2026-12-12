using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00119 / I0245: der Routentest zum Wächter der Pfadwertregeln (A00130).
[TestFixture]
[Category("Akzeptanz")]
[Category("I0245")]
public class PfadwertregelnRoutentestTests
{
    [Test]
    public async Task Wenn_die_wege_der_instanz_gelesen_werden_dann_hat_jeder_pfadparameter_eine_zeile_in_der_tabelle_der_pfadwertregeln()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeJederPfadparameterHatEineRegelAsync();
    }
}

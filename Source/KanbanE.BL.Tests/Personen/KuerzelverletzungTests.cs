using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Personen;

[TestFixture]
public sealed class KuerzelverletzungTests
{
    [TestCase(2627, "UNIQUE KEY constraint 'UQ_Person_Kuerzel' in 'dbo.Person'. Value is (entw).", true)]
    [TestCase(2601, "Eindeutiger Index \"UQ_Person_Kuerzel\". Doppelter Wert (entw).", true)]
    [TestCase(2627, "UNIQUE KEY constraint 'UQ_Andere'. Value is ('UQ_Person_Kuerzel').", false)]
    [TestCase(2601, "Index 'UQ_Person_Kuerzel_Andere'. Value is (entw).", false)]
    [TestCase(547, "CHECK 'UQ_Person_Kuerzel'.", false)]
    [TestCase(2627, "Violation of UNIQUE KEY constraint 'UQ_Kuerzelregister_Kuerzel'. The duplicate key value is (pk).", true)]
    [TestCase(2627, "Verletzung der UNIQUE KEY-Einschränkung \"UQ_Kuerzelregister_Kuerzel\". Doppelter Schlüsselwert (pk).", true)]
    [TestCase(547, "CHECK 'UQ_Kuerzelregister_Kuerzel'.", false)]
    public void Wenn_SQL_einen_Schluessel_meldet_dann_zaehlt_nur_die_echte_Kuerzelverletzung(
        int nummer, string meldung, bool erwartet)
    {
        Assert.That(Kuerzelverletzung.LiegtVor(nummer, meldung), Is.EqualTo(erwartet));
    }
}

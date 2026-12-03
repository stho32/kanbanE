namespace KanbanE.BL.Tests.Architektur;

// Hält den Zähler der Komponentenfälle (R00074 P6) selbst ehrlich: er muss feste [TestCase] und [TestCaseSource] gleich lesen.
[TestFixture]
public sealed class TestfaelleTests
{
    [Test]
    public void Wenn_feste_TestCase_Attribute_stehen_dann_zaehlt_jedes_als_ein_Fall()
    {
        var faelle = Testfaelle.ErsteArgumente(typeof(Beispiele).GetMethod(nameof(Beispiele.Fest))!);

        Assert.That(faelle, Is.EqualTo(new[] { "Boards", "Aufgaben" }));
    }

    [Test]
    public void Wenn_eine_TestCaseSource_steht_dann_zaehlt_jedes_gelieferte_Element()
    {
        var faelle = Testfaelle.ErsteArgumente(typeof(Beispiele).GetMethod(nameof(Beispiele.AusQuelle))!);

        Assert.That(faelle, Is.EqualTo(new[] { "A", "B", "C" }));
    }

    private sealed class Beispiele
    {
        [TestCase("Boards")]
        [TestCase("Aufgaben")]
        public void Fest(string topic)
        {
        }

        [TestCaseSource(nameof(Drei))]
        public void AusQuelle(string topic)
        {
        }

        private static IEnumerable<string> Drei() => ["A", "B", "C"];
    }
}

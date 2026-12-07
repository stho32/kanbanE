using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzerverwaltung.Verlauf;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

[TestFixture]
public class VerlaufsgrenzeTests
{
    [TestCase("1", 1)]
    [TestCase("20", 20)]
    [TestCase("100", 100)]
    public void Wenn_limit_zwischen_1_und_100_liegt_dann_gilt_es(string text, int erwartet)
    {
        Assert.That(Verlaufsgrenze.Pruefe(new Abfragewert(text, false)), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_limit_fehlt_dann_gilt_die_vorgabe_20()
    {
        Assert.That(Verlaufsgrenze.Pruefe(new Abfragewert(null, false)), Is.EqualTo(20));
    }

    [TestCase("0")]
    [TestCase("01")]
    [TestCase("101")]
    [TestCase("-1")]
    [TestCase("+5")]
    [TestCase(" 5")]
    [TestCase("5 ")]
    [TestCase("abc")]
    [TestCase("")]
    [TestCase("2147483648")]
    [TestCase("٥")]
    public void Wenn_limit_keine_zahl_von_1_bis_100_ist_dann_ist_es_ungueltig(string text)
    {
        Assert.That(Verlaufsgrenze.Pruefe(new Abfragewert(text, false)), Is.Null);
    }

    [Test]
    public void Wenn_limit_mehrfach_kommt_dann_ist_es_ungueltig()
    {
        Assert.That(Verlaufsgrenze.Pruefe(new Abfragewert(null, true)), Is.Null);
    }
}

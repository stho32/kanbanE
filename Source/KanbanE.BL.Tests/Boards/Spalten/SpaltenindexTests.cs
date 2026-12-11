using KanbanE.BL.Boards.Spalten;

namespace KanbanE.BL.Tests.Boards.Spalten;

[TestFixture]
public sealed class SpaltenindexTests
{
    [TestCase("0", 0)]
    [TestCase("3", 3)]
    [TestCase("2147483647", int.MaxValue)]
    public void Wenn_die_Zahl_ganz_und_im_Bereich_liegt_dann_wird_sie_gelesen(string roh, int erwartet)
    {
        Assert.That(Spaltenindex.Lies(roh), Is.EqualTo(erwartet));
    }

    [TestCase("-1")]
    [TestCase("1.5")]
    [TestCase("1.0")]
    [TestCase("1e2")]
    [TestCase("1E2")]
    [TestCase("9e999")]
    [TestCase("2147483648")]
    [TestCase("99999999999")]
    [TestCase("01")]
    [TestCase("+1")]
    [TestCase("")]
    [TestCase("\uff11")]
    [TestCase("1 ")]
    public void Wenn_die_Zahl_keine_ganze_Zahl_im_Bereich_ist_dann_wird_sie_nicht_gelesen(string roh)
    {
        Assert.That(Spaltenindex.Lies(roh), Is.Null);
    }
}

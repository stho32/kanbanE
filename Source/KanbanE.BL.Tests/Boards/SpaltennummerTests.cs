using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Tests.Boards;

[TestFixture]
public sealed class SpaltennummerTests
{
    [TestCase("1", 1)]
    [TestCase("42", 42)]
    [TestCase("2147483647", int.MaxValue)]
    public void Wenn_der_Pfadwert_eine_reine_ASCII_Ziffernfolge_in_der_Spanne_ist_dann_gilt_die_Zahl(string text, int erwartet)
    {
        var nummer = Spaltennummer.Lies(text);

        Assert.That(nummer, Is.EqualTo(erwartet));
    }

    [TestCase("abc")]
    [TestCase("a1")]
    [TestCase("1a")]
    [TestCase("1.0")]
    [TestCase("1,0")]
    [TestCase("1e0")]
    [TestCase("0x1")]
    [TestCase("")]
    [TestCase("0")]
    [TestCase("01")]
    [TestCase("007")]
    [TestCase("-1")]
    [TestCase("+1")]
    [TestCase(" 1")]
    [TestCase("1 ")]
    [TestCase("\t1")]
    [TestCase("１")]
    [TestCase("١")]
    [TestCase("1́")]
    [TestCase("1\0")]
    [TestCase("2147483648")]
    [TestCase("4294967296")]
    [TestCase("99999999999999999999")]
    public void Wenn_der_Pfadwert_keine_kanonische_Ziffernfolge_in_der_Spanne_ist_dann_gibt_es_keine_Spaltennummer(string text)
    {
        var nummer = Spaltennummer.Lies(text);

        Assert.That(nummer, Is.Null);
    }

    [Test]
    public void Wenn_der_Pfadwert_dreihundert_Ziffern_hat_dann_gibt_es_keine_Spaltennummer()
    {
        var nummer = Spaltennummer.Lies(new string('7', 300));

        Assert.That(nummer, Is.Null);
    }
}

using KanbanE.BL.Boards.Termine;

namespace KanbanE.BL.Tests.Boards.Termine;

// B1307 (Angriffsmatrix I0079 B3, B4, E4): die Id aus der Adresse hat genau eine Schreibweise — ASCII-Ziffern, 1–9 Stellen, ohne führende Null.
[TestFixture]
public sealed class TerminnummerTests
{
    [TestCase("1", 1)]
    [TestCase("12", 12)]
    [TestCase("999999999", 999999999)]
    [TestCase("100000000", 100000000)]
    public void Wenn_die_Id_kanonisch_ist_dann_wird_sie_gelesen(string text, int erwartet)
    {
        Assert.That(Terminnummer.Lies(text), Is.EqualTo(erwartet));
    }

    [TestCase("abc")]
    [TestCase("-1")]
    [TestCase("+1")]
    [TestCase("0")]
    [TestCase("00000001")]
    [TestCase("012")]
    [TestCase("1.0")]
    [TestCase("1e3")]
    [TestCase("0x1")]
    [TestCase("1,2")]
    [TestCase("1;2")]
    [TestCase(" 1")]
    [TestCase("1 ")]
    [TestCase("1\n")]
    [TestCase("1\0")]
    [TestCase("\uff11\uff12")]
    [TestCase("\u0663")]
    [TestCase("\u00b2")]
    [TestCase("1000000000")]
    [TestCase("2147483648")]
    [TestCase("")]
    [TestCase("..")]
    [TestCase(".")]
    [TestCase("1/2")]
    public void Wenn_die_Id_nicht_kanonisch_ist_dann_wird_sie_nicht_gelesen(string text)
    {
        Assert.That(Terminnummer.Lies(text), Is.Null);
    }

    [Test]
    public void Wenn_die_Id_tausend_Ziffern_hat_dann_wird_sie_ohne_Ausnahme_abgewiesen()
    {
        Assert.That(Terminnummer.Lies(new string('9', 1000)), Is.Null);
    }
}

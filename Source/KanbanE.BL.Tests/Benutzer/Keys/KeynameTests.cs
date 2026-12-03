using KanbanE.BL.Benutzer.Keys;

namespace KanbanE.BL.Tests.Benutzer.Keys;

[TestFixture]
public sealed class KeynameTests
{
    [TestCase(" factory ", "factory")]
    [TestCase("a", "a")]
    [TestCase("<b>Text</b>", "<b>Text</b>")]
    public void Wenn_der_Name_gueltig_ist_dann_bleibt_er_nach_Trimmen_Text(string eingabe, string erwartet)
    {
        Assert.That(Keyname.GueltigerWert(eingabe), Is.EqualTo(erwartet));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\tname")]
    [TestCase("name\n")]
    [TestCase("a\rb")]
    [TestCase("a\0b")]
    [TestCase("\u001b")]
    [TestCase("\u007f")]
    [TestCase("\u0085")]
    [TestCase("Alpha\u200B")]
    [TestCase("\u202Eabc")]
    [TestCase("Alpha\u2028")]
    public void Wenn_der_Name_leer_ist_oder_Steuerzeichen_hat_dann_ist_er_ungueltig(string eingabe)
    {
        Assert.That(Keyname.GueltigerWert(eingabe), Is.Null);
    }

    [Test]
    public void Wenn_der_Name_mehr_als_64_Utf16_Einheiten_hat_dann_ist_er_ungueltig()
    {
        var geradeNoch = new string('a', 62) + "𝄞";
        Assert.That(Keyname.GueltigerWert(geradeNoch), Is.EqualTo(geradeNoch));
        Assert.That(Keyname.GueltigerWert(geradeNoch + "a"), Is.Null);
    }
}

using System.Security.Cryptography;
using System.Text;
using KanbanE.BL.Benutzer.Keys;

namespace KanbanE.BL.Tests.Benutzer.Keys;

[TestFixture]
public sealed class SchluesselwertTests
{
    [Test]
    public void Wenn_Zufall_ausgestellt_wird_dann_hat_der_Key_Praefix_Form_und_Hash()
    {
        var zufall = Enumerable.Range(0, 32).Select(nummer => (byte)nummer).ToArray();

        var wert = Schluesselwert.StelleAus(zufall);

        Assert.That(wert, Is.EqualTo("kbe_AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8"));
        Assert.That(Schluesselwert.HatGueltigeForm(wert), Is.True);
        var erwartet = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(wert)));
        Assert.That(Schluesselwert.HashVon(wert), Is.EqualTo(erwartet));
        Assert.That(Schluesselwert.HashVon(Schluesselwert.StelleAus(zufall)), Is.EqualTo(erwartet));
        zufall[0] = 128;
        Assert.That(Schluesselwert.HashVon(Schluesselwert.StelleAus(zufall)), Is.Not.EqualTo(erwartet));
    }

    [TestCase(31)]
    [TestCase(33)]
    public void Wenn_die_Zufallsmenge_nicht_stimmt_dann_wird_nichts_ausgestellt(int anzahl)
    {
        Assert.That(() => Schluesselwert.StelleAus(new byte[anzahl]), Throws.ArgumentException);
    }

    [TestCase("+")]
    [TestCase("/")]
    [TestCase("=")]
    [TestCase(".")]
    [TestCase("'")]
    [TestCase(" ")]
    [TestCase("%41")]
    [TestCase("\u00a0")]
    [TestCase("\uff4b")]
    [TestCase("\0")]
    public void Wenn_der_Key_fremde_Zeichen_enthaelt_dann_ist_seine_Form_ungueltig(string zeichen)
    {
        Assert.That(Schluesselwert.HatGueltigeForm($"kbe_{new string('A', 42)}{zeichen}"), Is.False);
    }

    [TestCase("kbe_", 42)]
    [TestCase("kbe_", 44)]
    [TestCase("KBE_", 43)]
    [TestCase("kbe-", 43)]
    [TestCase("", 43)]
    [TestCase("kbe_", 8000)]
    public void Wenn_die_Laenge_oder_das_Praefix_nicht_stimmt_dann_ist_seine_Form_ungueltig(string praefix, int laenge)
    {
        Assert.That(Schluesselwert.HatGueltigeForm(praefix + new string('A', laenge)), Is.False);
    }
}

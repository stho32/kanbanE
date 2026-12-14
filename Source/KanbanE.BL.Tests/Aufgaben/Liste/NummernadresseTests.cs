using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Tests.Aufgaben.Liste;

// B1466 (R00143, ADR-0097 Entscheidung 4; Angriffsmatrix I0035 C2, C3): die Form von Kreis und Nummer, bevor irgendetwas nachgeschlagen wird.
[TestFixture]
public sealed class NummernadresseTests
{
    [TestCase("entwicklung", "12", Nummernkreisart.Eigen, "entwicklung", 12L)]
    [TestCase("a", "1", Nummernkreisart.Eigen, "a", 1L)]
    [TestCase("a-b-1", "9223372036854775807", Nummernkreisart.Eigen, "a-b-1", long.MaxValue)]
    [TestCase("NUM", "7", Nummernkreisart.Global, "NUM", 7L)]
    [TestCase("AB", "100", Nummernkreisart.Global, "AB", 100L)]
    [TestCase("ABCDEFG1", "5", Nummernkreisart.Global, "ABCDEFG1", 5L)]
    public void Wenn_Kreis_und_Nummer_die_Form_haben_dann_ist_die_Adresse_gelesen(string kreis, string nummer, Nummernkreisart art, string erwarteterKreis, long erwarteteNummer)
    {
        Assert.That(Nummernadresse.Aus(kreis, nummer), Is.EqualTo(new Nummernadresse(art, erwarteterKreis, erwarteteNummer)));
    }

    [TestCase("0")]
    [TestCase("012")]
    [TestCase("007")]
    [TestCase("+1")]
    [TestCase("-1")]
    [TestCase(" 1")]
    [TestCase("1 ")]
    [TestCase("1.0")]
    [TestCase("1e3")]
    [TestCase("0x1")]
    [TestCase("１")]
    [TestCase("١")]
    [TestCase("1\0")]
    [TestCase("")]
    [TestCase("9223372036854775808")]
    [TestCase("99999999999999999999")]
    [TestCase("abc")]
    [TestCase("commits")]
    public void Wenn_die_Nummer_nicht_aus_ASCII_Ziffern_ohne_fuehrende_Null_im_Bereich_besteht_dann_ist_die_Adresse_falsch(string nummer)
    {
        Assert.That(Nummernadresse.Aus("entwicklung", nummer), Is.Null, nummer);
        Assert.That(Nummernadresse.Aus("NUM", nummer), Is.Null, nummer);
    }

    [Test]
    public void Wenn_die_Nummer_300_oder_5000_Ziffern_hat_dann_ist_die_Adresse_falsch()
    {
        Assert.That(Nummernadresse.Aus("entwicklung", new string('7', 300)), Is.Null);
        Assert.That(Nummernadresse.Aus("entwicklung", new string('7', 5000)), Is.Null);
    }

    [TestCase("Entwicklung")]
    [TestCase("ENTWICKLUNG")]
    [TestCase("entwicklung ")]
    [TestCase(" entwicklung")]
    [TestCase("")]
    [TestCase("a_b")]
    [TestCase("a.b")]
    [TestCase("a/b")]
    [TestCase("ä")]
    [TestCase("a\0")]
    [TestCase("ｅntwicklung")]
    [TestCase("N")]
    [TestCase("NUMMERNKREIS")]
    [TestCase("1NUM")]
    [TestCase("Num")]
    [TestCase("nUM")]
    [TestCase("N-M")]
    [TestCase("%00")]
    [TestCase("..")]
    public void Wenn_der_Kreis_in_keinem_der_beiden_Alphabete_liegt_dann_ist_die_Adresse_falsch(string kreis)
    {
        Assert.That(Nummernadresse.Aus(kreis, "1"), Is.Null, kreis);
    }

    [Test]
    public void Wenn_der_Slug_41_Zeichen_hat_dann_ist_die_Adresse_falsch_und_bei_40_gelesen()
    {
        Assert.That(Nummernadresse.Aus(new string('a', 40), "1"), Is.Not.Null);
        Assert.That(Nummernadresse.Aus(new string('a', 41), "1"), Is.Null);
    }

    [Test]
    public void Wenn_Kreis_oder_Nummer_fehlen_dann_ist_die_Adresse_falsch()
    {
        Assert.That(Nummernadresse.Aus(null, "1"), Is.Null);
        Assert.That(Nummernadresse.Aus("entwicklung", null), Is.Null);
    }
}

using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Personen;

[TestFixture]
public class KuerzelregelTests
{
    [TestCase("jb")]
    [TestCase("a")]
    [TestCase("abcdefgh")]
    [TestCase("jb2")]
    [TestCase("12345678")]
    public void Wenn_das_kuerzel_aus_1_bis_8_kleinbuchstaben_oder_ziffern_besteht_dann_ist_es_gueltig(string kuerzel)
    {
        Assert.That(Kuerzelregel.IstGueltig(kuerzel), Is.True);
    }

    [TestCase("")]
    [TestCase("abcdefghi")]
    [TestCase("JB")]
    [TestCase("jB")]
    [TestCase("j b")]
    [TestCase("ä1")]
    [TestCase("jb\n")]
    [TestCase("jb-")]
    [TestCase("ｊｂ")]
    [TestCase("١٢")]
    public void Wenn_das_kuerzel_leer_zu_lang_oder_ausserhalb_von_a_bis_z_und_0_bis_9_ist_dann_ist_es_ungueltig(string kuerzel)
    {
        Assert.That(Kuerzelregel.IstGueltig(kuerzel), Is.False);
    }
}

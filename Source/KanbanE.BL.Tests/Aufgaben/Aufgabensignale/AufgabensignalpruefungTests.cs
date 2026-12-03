using KanbanE.BL.Aufgaben.Aufgabensignale;

namespace KanbanE.BL.Tests.Aufgaben.Aufgabensignale;

// B0584 (R00050 K2; Angriffsmatrix I0110 P3–P6, E1, E2): die Form des Elements entscheidet vor der Datenbank — SQL Server vergleicht
// 'fragen ' und 'fragen' als gleich, auch unter BIN2. Nie getrimmt, nie gefaltet, nie ein zweites Mal dekodiert.
[TestFixture]
public sealed class AufgabensignalpruefungTests
{
    [TestCase("fragen")]
    [TestCase("wartet")]
    [TestCase("xyz")]
    [TestCase("any")]
    [TestCase("a")]
    [TestCase("a1")]
    [TestCase("s23456789012345678901234")]
    [TestCase("fragen-x")]
    public void Wenn_das_Element_die_Form_eines_Schluessels_hat_dann_wird_es_nachgeschlagen(string element)
    {
        Assert.That(Aufgabensignalpruefung.Pruefe(element), Is.EqualTo(Signalelementform.Schluessel));
    }

    [Test]
    public void Wenn_das_Element_due_ist_dann_ist_es_eingebaut()
    {
        Assert.That(Aufgabensignalpruefung.Pruefe("due"), Is.EqualTo(Signalelementform.Eingebaut));
    }

    [TestCase("Fragen")]
    [TestCase("FRAGEN")]
    [TestCase("fRAGEN")]
    [TestCase("DUE")]
    [TestCase("Due")]
    [TestCase("a-")]
    [TestCase("-a")]
    [TestCase("1a")]
    [TestCase("fragen-")]
    [TestCase("s234567890123456789012345")]
    [TestCase("")]
    [TestCase("fragen ")]
    [TestCase(" fragen")]
    [TestCase("fragen+")]
    [TestCase("fragen\t")]
    [TestCase("fragen\n")]
    [TestCase("fragen\r\n")]
    [TestCase("fragen ")]
    [TestCase("fragen​")]
    [TestCase("fragen\0")]
    [TestCase("ｆragen")]
    [TestCase("frаgen")]
    [TestCase("wartet́")]
    [TestCase("fr%61gen")]
    [TestCase("fr%2561gen")]
    [TestCase("d%75e")]
    [TestCase("fragen%2F")]
    [TestCase("%2Ffragen")]
    [TestCase("%ED%A0%BD")]
    [TestCase("%FF")]
    [TestCase("%")]
    [TestCase("%u0066ragen")]
    [TestCase("fragen%3F")]
    [TestCase("fragen%23")]
    [TestCase("..")]
    [TestCase(".")]
    [TestCase("fragen/x")]
    public void Wenn_das_Element_die_Form_verletzt_dann_ist_es_ungueltig_auch_wenn_es_due_aehnelt(string element)
    {
        Assert.That(Aufgabensignalpruefung.Pruefe(element), Is.EqualTo(Signalelementform.Ungueltig));
    }

    [Test]
    public void Wenn_das_Element_1000_Zeichen_hat_dann_ist_es_ungueltig()
    {
        Assert.That(Aufgabensignalpruefung.Pruefe(new string('a', 1000)), Is.EqualTo(Signalelementform.Ungueltig));
    }
}

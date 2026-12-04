using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.BL.Tests.Aufgaben.Teilaufgaben;

// Angriffsmatrix I0104 P1, I5, E5: nur ASCII-Hex 8-4-4-4-12; Guid.TryParse nähme Klammern und 32 Ziffern ohne Bindestriche.
[TestFixture]
public sealed class TeilaufgabenkennungTests
{
    private const string Gueltig = "0f8fad5b-d9cb-469f-a165-70867728950e";

    [TestCase(Gueltig)]
    [TestCase("0F8FAD5B-D9CB-469F-A165-70867728950E")]
    public void Wenn_die_Form_stimmt_dann_ist_es_eine_Kennung_und_der_Text_ist_klein(string roh)
    {
        Assert.That(Teilaufgabenkennung.Aus(roh)!.Text, Is.EqualTo(Gueltig));
    }

    [TestCase("abc")]
    [TestCase("{0f8fad5b-d9cb-469f-a165-70867728950e}")]
    [TestCase("(0f8fad5b-d9cb-469f-a165-70867728950e)")]
    [TestCase("0f8fad5bd9cb469fa16570867728950e")]
    [TestCase("0f8fad5b-d9cb-469f-a165-70867728950ex")]
    [TestCase("0f8fad5b-d9cb-469f-a165-70867728950e ")]
    [TestCase(" 0f8fad5b-d9cb-469f-a165-70867728950e")]
    [TestCase("0f8fad5b-d9cb-469f-a165-70867728950e\n")]
    [TestCase("０f8fad5b-d9cb-469f-a165-70867728950e")]
    [TestCase("00000000-0000-0000-0000-000000000000")]
    [TestCase("")]
    [TestCase(null)]
    public void Wenn_die_Form_nicht_stimmt_oder_die_Nil_Kennung_kommt_dann_ist_es_keine_Kennung(string? roh)
    {
        Assert.That(Teilaufgabenkennung.Aus(roh), Is.Null);
    }
}

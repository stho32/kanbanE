using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Tests.Aufgaben.Lesen;

[TestFixture]
public sealed class AufgabenkennungTests
{
    private const string Kennung = "3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10";

    [TestCase(Kennung)]
    [TestCase("3F2A9C1E-0B4D-4E6A-9D1F-5A7C2B8E4F10")]
    [TestCase("3f2A9c1E-0b4D-4e6A-9d1F-5a7C2b8E4f10")]
    public void Wenn_die_Kennung_8_4_4_4_12_Hexziffern_hat_dann_gilt_sie_in_jeder_Schreibweise_und_ist_klein(string roh)
    {
        var kennung = Aufgabenkennung.Aus(roh);

        Assert.That(kennung, Is.Not.Null);
        Assert.That(kennung!.Wert, Is.EqualTo(Guid.Parse(Kennung)));
        Assert.That(kennung.Text, Is.EqualTo(Kennung));
    }

    [TestCase("00000000-0000-0000-0000-000000000000")]
    [TestCase("ffffffff-ffff-ffff-ffff-ffffffffffff")]
    [TestCase("FFFFFFFF-FFFF-FFFF-FFFF-FFFFFFFFFFFF")]
    public void Wenn_die_Kennung_aus_der_kleinsten_oder_groessten_Ziffer_besteht_dann_gilt_sie(string roh)
    {
        Assert.That(Aufgabenkennung.Aus(roh), Is.Not.Null);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("abc")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f1")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f100")]
    [TestCase("3f2a9c1e0b4d4e6a9d1f5a7c2b8e4f10")]
    [TestCase("{3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10}")]
    [TestCase("(3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10)")]
    [TestCase("{0x3f2a9c1e,0x0b4d,0x4e6a,{0x9d,0x1f,0x5a,0x7c,0x2b,0x8e,0x4f,0x10}}")]
    [TestCase(" 3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10 ")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10\t")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10\n")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10\r\n")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10+")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10,3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f10")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f1g")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f1０")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f-5a7c2b8e4f1٠")]
    [TestCase("3f2a9c1e‐0b4d-4e6a-9d1f-5a7c2b8e4f10")]
    [TestCase("3f2a9c1e−0b4d-4e6a-9d1f-5a7c2b8e4f10")]
    [TestCase("3f2a9c1e-0b4d-4e6a-9d1f5-a7c2b8e4f10")]
    public void Wenn_die_Kennung_eine_andere_Form_hat_dann_gilt_sie_nicht(string? roh)
    {
        Assert.That(Aufgabenkennung.Aus(roh), Is.Null);
    }

    [Test]
    public void Wenn_die_Kennung_10000_Zeichen_hat_dann_gilt_sie_nicht()
    {
        var lang = Kennung + new string('a', 10_000 - Kennung.Length);

        Assert.That(Aufgabenkennung.Aus(lang), Is.Null);
    }
}

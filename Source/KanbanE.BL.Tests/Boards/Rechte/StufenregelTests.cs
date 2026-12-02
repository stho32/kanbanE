using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.Tests.Boards.Rechte;

[TestFixture]
public sealed class StufenregelTests
{
    [TestCase(Boardstufe.Eingeladen, "eingeladen")]
    [TestCase(Boardstufe.Bearbeiten, "bearbeiten")]
    [TestCase(Boardstufe.Administrator, "administrator")]
    public void Wenn_eine_Stufe_genannt_wird_dann_hat_sie_genau_ihr_Wort_und_zurueck(Boardstufe stufe, string wort)
    {
        Assert.That(Stufenregel.Wort(stufe), Is.EqualTo(wort));
        Assert.That(Stufenregel.Lies(wort), Is.EqualTo(stufe));
    }

    [TestCase("Eingeladen")]
    [TestCase("3")]
    [TestCase("")]
    [TestCase("administrator ")]
    public void Wenn_ein_anderes_Wort_kommt_dann_ist_es_keine_Stufe(string wort)
    {
        Assert.That(Stufenregel.Lies(wort), Is.Null);
    }

    [Test]
    public void Wenn_eine_unbekannte_Stufe_genannt_werden_soll_dann_scheitert_es_sichtbar()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Stufenregel.Wort((Boardstufe)0));
    }
}

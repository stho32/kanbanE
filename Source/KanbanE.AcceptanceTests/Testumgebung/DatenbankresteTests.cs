namespace KanbanE.AcceptanceTests.Testumgebung;

[TestFixture]
[Category("Akzeptanz")]
public sealed class DatenbankresteTests
{
    private static readonly DateTime Serverzeit = new(2026, 11, 30, 14, 0, 0);

    [TestCase("kanbanE_Test_1a2b3c4d_alt", -25200, true, false)]
    [TestCase("kanbanE_Test_1a2b3c4d_knapp", -21601, true, false)]
    [TestCase("kanbanE_Test_1a2b3c4d_grenze", -21600, false, false)]
    [TestCase("kanbanE_Test_1a2b3c4d_frisch", -3600, false, false)]
    [TestCase("kanbanE_Test_aaaaaaaa_eigen", -60, false, true)]
    [TestCase("kanbanE_Demo", -30000000, false, false)]
    [TestCase("kanbanE_Testlauf", -30000000, false, false)]
    [TestCase("kanbanEXTest_alt", -30000000, false, false)]
    [TestCase("master", -30000000, false, false)]
    public void Wenn_der_lauf_reste_auswaehlt_dann_zaehlen_exaktes_praefix_alter_und_lauf(
        string name, int alterInSekunden, bool istAlt, bool istEigen)
    {
        var eintrag = new TestdatenbankEintrag(name, Serverzeit.AddSeconds(alterInSekunden));

        Assert.Multiple(() =>
        {
            Assert.That(Datenbankreste.IstAlt(eintrag, Serverzeit), Is.EqualTo(istAlt));
            Assert.That(Datenbankreste.IstVomLauf(eintrag, "aaaaaaaa"), Is.EqualTo(istEigen));
        });
    }
}

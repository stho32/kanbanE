using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Tests.Nummernkreise;

// B0976 (R00100 K2, Angriffsmatrix P1–P5): die Form ist ASCII und ordinal, nichts wird umgedeutet, gekürzt oder normalisiert.
public sealed class NummernkreispraefixTests
{
    [TestCase("NUM")]
    [TestCase("A1")]
    [TestCase("AB12CD34")]
    [TestCase("EIGEN")]
    [TestCase("Z9")]
    public void Wenn_das_Praefix_die_Form_hat_dann_ist_es_gueltig(string roh)
    {
        var istGueltig = Nummernkreispraefix.IstGueltig(roh);

        Assert.That(istGueltig, Is.True);
    }

    [TestCase("")]
    [TestCase("A")]
    [TestCase("1")]
    [TestCase("AB12CD345")]
    [TestCase("num")]
    [TestCase("Num")]
    [TestCase("nUM")]
    [TestCase("eigen")]
    [TestCase("1AB")]
    [TestCase("9ZZ")]
    [TestCase("NUM-1")]
    [TestCase("NUM_1")]
    [TestCase("NU M")]
    [TestCase("N#M")]
    [TestCase("A.B")]
    [TestCase("A%")]
    [TestCase("A_")]
    [TestCase("A[B]")]
    [TestCase("A\\B")]
    [TestCase("A/B")]
    [TestCase("A?B")]
    [TestCase("A;B")]
    [TestCase("'; DROP TABLE dbo.Nummernkreis;--")]
    [TestCase("AB\"CD")]
    [TestCase("NUM ")]
    [TestCase(" NUM")]
    [TestCase("NUM\n")]
    [TestCase("NUM\r\n")]
    [TestCase("NUM\t")]
    [TestCase("NUM\u0000")]
    [TestCase("N\u0000UM")]
    [TestCase("NUM ")]
    [TestCase("NUM​")]
    [TestCase("NUM‮")]
    [TestCase("ＮＵＭ")]
    [TestCase("NUМ")]
    [TestCase("ΝUM")]
    [TestCase("KB1")]
    [TestCase("ǈAB")]
    [TestCase("NÚM")]
    [TestCase("AB１２")]
    [TestCase("AB٣٤")]
    [TestCase("NUß")]
    [TestCase("ıNUM")]
    public void Wenn_das_Praefix_die_Form_verletzt_dann_ist_es_ungueltig(string roh)
    {
        var istGueltig = Nummernkreispraefix.IstGueltig(roh);

        Assert.That(istGueltig, Is.False);
    }

    [Test]
    public void Wenn_das_Praefix_null_ist_dann_ist_es_ungueltig()
    {
        var istGueltig = Nummernkreispraefix.IstGueltig(null);

        Assert.That(istGueltig, Is.False);
    }
}

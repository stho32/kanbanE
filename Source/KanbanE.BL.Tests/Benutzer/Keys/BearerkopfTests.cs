using KanbanE.BL.Benutzer.Keys;

namespace KanbanE.BL.Tests.Benutzer.Keys;

[TestFixture]
public sealed class BearerkopfTests
{
    [Test]
    public void Wenn_genau_ein_Bearerwert_kommt_dann_ist_der_Schluessel_der_Rest()
    {
        Assert.That(Bearerkopf.SchluesselAus(["Bearer kbe_abc"]), Is.EqualTo("kbe_abc"));
        Assert.That(Bearerkopf.SchluesselAus(["bearer kbe_abc"]), Is.EqualTo("kbe_abc"));
    }

    [TestCase("Bearer kbe_a", "Bearer kbe_b")]
    [TestCase("Bearer kbe_a", "Bearer kbe_a")]
    [TestCase("Bearer kbe_a", "erfunden")]
    [TestCase("erfunden", "Bearer kbe_a")]
    public void Wenn_zwei_Authorization_Werte_kommen_dann_gilt_keiner_von_beiden(string erster, string zweiter)
    {
        Assert.That(Bearerkopf.SchluesselAus([erster, zweiter]), Is.Null);
    }

    [TestCase("Basic kbe_a")]
    [TestCase("Bearer")]
    [TestCase("")]
    public void Wenn_der_einzelne_Wert_kein_Bearerwert_ist_dann_gibt_es_keinen_Schluessel(string wert)
    {
        Assert.That(Bearerkopf.SchluesselAus([wert]), Is.Null);
    }

    [Test]
    public void Wenn_kein_Wert_oder_ein_leerer_Wert_kommt_dann_gibt_es_keinen_Schluessel()
    {
        Assert.That(Bearerkopf.SchluesselAus([]), Is.Null);
        Assert.That(Bearerkopf.SchluesselAus([null]), Is.Null);
    }
}

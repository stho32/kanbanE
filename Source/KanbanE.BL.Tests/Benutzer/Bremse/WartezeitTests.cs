using KanbanE.BL.Benutzer.Bremse;

namespace KanbanE.BL.Tests.Benutzer.Bremse;

[TestFixture]
public class WartezeitTests
{
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(4)]
    public void Wenn_weniger_als_fuenf_fehlversuche_dann_keine_wartezeit(int fehlversuche)
    {
        Assert.That(Wartezeit.Nach(fehlversuche), Is.Null);
    }

    [TestCase(5, 30)]
    [TestCase(6, 60)]
    [TestCase(7, 120)]
    [TestCase(8, 240)]
    [TestCase(9, 480)]
    [TestCase(10, 900)]
    [TestCase(11, 900)]
    [TestCase(64, 900)]
    [TestCase(int.MaxValue, 900)]
    public void Wenn_fuenf_oder_mehr_fehlversuche_dann_dreissig_sekunden_verdoppelt_bis_hoechstens_neunhundert(int fehlversuche, int erwarteteSekunden)
    {
        Assert.That(Wartezeit.Nach(fehlversuche), Is.EqualTo(TimeSpan.FromSeconds(erwarteteSekunden)));
    }

    [TestCase(18.0, 18)]
    [TestCase(0.6, 1)]
    [TestCase(0.0, 1)]
    [TestCase(29.4, 30)]
    [TestCase(30.0, 30)]
    public void Wenn_der_rest_der_wartezeit_genannt_wird_dann_aufgerundet_auf_ganze_sekunden_mindestens_eine(double restInSekunden, int erwartet)
    {
        Assert.That(Wartezeit.GanzeSekunden(TimeSpan.FromSeconds(restInSekunden)), Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_vergessen_wird_dann_nach_der_wartezeit_plus_fuenfzehn_minuten_und_ohne_wartezeit_nach_fuenfzehn_minuten()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Wartezeit.Vergessensfrist(5), Is.EqualTo(TimeSpan.FromSeconds(30) + TimeSpan.FromMinutes(15)));
            Assert.That(Wartezeit.Vergessensfrist(11), Is.EqualTo(TimeSpan.FromMinutes(30)));
            Assert.That(Wartezeit.Vergessensfrist(4), Is.EqualTo(TimeSpan.FromMinutes(15)));
            Assert.That(Wartezeit.Vergessensfrist(1), Is.EqualTo(TimeSpan.FromMinutes(15)));
        });
    }
}

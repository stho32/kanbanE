using KanbanE.BL.Boards.Spalten;

namespace KanbanE.BL.Tests.Boards.Spalten;

[TestFixture]
public sealed class SpaltenfolgeTests
{
    private static Spaltenfolge Folge(params int[] ids) => new(ids);

    // Ids: 1 Zu erledigen, 2 Review, 3 Erledigt, 4 Blockiert (Beispiel aus R00117 US-2).
    [Test]
    public void Wenn_Blockiert_an_Stelle_0_und_Zu_erledigen_an_Stelle_9_geordnet_wird_dann_ist_die_Folge_wie_im_Beispiel()
    {
        var erste = Folge(1, 2, 3, 4).Setze(4, 0);
        Assert.That(erste.Ids, Is.EqualTo(new[] { 4, 1, 2, 3 }));

        var zweite = erste.Setze(1, 9);
        Assert.That(zweite.Ids, Is.EqualTo(new[] { 4, 2, 3, 1 }));
        Assert.That(zweite.Index(1), Is.EqualTo(3));
    }

    [TestCase(0, new[] { 9, 1, 2, 3 })]
    [TestCase(2, new[] { 1, 2, 9, 3 })]
    [TestCase(3, new[] { 1, 2, 3, 9 })]
    [TestCase(int.MaxValue, new[] { 1, 2, 3, 9 })]
    public void Wenn_eine_neue_Spalte_an_einer_Stelle_eingefuegt_wird_dann_zaehlt_die_Stelle_die_uebrigen(int index, int[] erwartet)
    {
        Assert.That(Folge(1, 2, 3).Setze(9, index).Ids, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_die_Spalte_schon_an_ihrer_Stelle_steht_dann_bleibt_die_Folge_gleich()
    {
        var folge = Folge(1, 2, 3, 4);

        Assert.That(folge.Setze(4, 3).IstGleich(folge), Is.True);
        Assert.That(folge.Setze(4, int.MaxValue).IstGleich(folge), Is.True);
        Assert.That(folge.Setze(1, 0).IstGleich(folge), Is.True);
        Assert.That(folge.Setze(1, 1).IstGleich(folge), Is.False);
    }

    [Test]
    public void Wenn_eine_Spalte_fehlt_dann_ruecken_die_uebrigen_nach()
    {
        Assert.That(Folge(1, 2, 3).Ohne(2).Ids, Is.EqualTo(new[] { 1, 3 }));
        Assert.That(Folge(1, 2, 3).Index(3), Is.EqualTo(2));
    }
}

using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Tests.Boards;

[TestFixture]
public sealed class PlatzvergabeTests
{
    [TestCase(1, 100L, 200L, 500L, 150L)]
    [TestCase(1, 100L, 102L, 500L, 101L)]
    [TestCase(1, -2048L, -1024L, -1024L, -1536L)]
    [TestCase(1, long.MinValue, long.MaxValue, long.MaxValue, -1L)]
    [TestCase(1, long.MaxValue - 2, long.MaxValue, long.MaxValue, long.MaxValue - 1)]
    [TestCase(3, 100L, null, 300L, 1048876L)]
    [TestCase(3, long.MaxValue - (1L << 20), null, long.MaxValue - (1L << 20), long.MaxValue)]
    public void Wenn_eine_Position_frei_ist_dann_wird_sie_ohne_Neuordnung_vergeben(int index, long? links, long? rechts,
        long? hoechste, long erwartet)
    {
        Assert.That(Platzvergabe.Bestimme(index, links, rechts, hoechste), Is.EqualTo(new Platzentscheidung.Zahl(erwartet)));
    }

    [TestCase(100L, 100L, 100L)]
    [TestCase(100L, 101L, 101L)]
    [TestCase(long.MaxValue, null, long.MaxValue)]
    [TestCase(long.MaxValue - (1L << 20) + 1, null, long.MaxValue - (1L << 20) + 1)]
    public void Wenn_keine_Position_frei_ist_dann_wird_neu_geordnet(long links, long? rechts, long hoechste)
    {
        Assert.That(Platzvergabe.Bestimme(1, links, rechts, hoechste), Is.TypeOf<Platzentscheidung.Neuordnen>());
    }

    [TestCase(0, 200L)]
    [TestCase(8, null)]
    public void Wenn_die_Karte_an_die_Spitze_kommt_dann_entscheidet_die_Folge(int index, long? hoechste)
    {
        Assert.That(Platzvergabe.Bestimme(index, null, null, hoechste), Is.TypeOf<Platzentscheidung.Oben>());
    }
}

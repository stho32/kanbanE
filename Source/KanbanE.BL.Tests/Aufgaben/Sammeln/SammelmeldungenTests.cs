using KanbanE.BL.Aufgaben.Sammeln;

namespace KanbanE.BL.Tests.Aufgaben.Sammeln;

// B1475 (Angriffsmatrix I0036 I1, I5, M14): eine Zahl je Board, nur die eigenen Aufgaben, keine Meldung je Aufgabe.
[TestFixture]
public sealed class SammelmeldungenTests
{
    [Test]
    public void I1_Wenn_Aufgaben_auf_verschiedenen_Boards_liegen_dann_zaehlt_jedes_Board_nur_seine_eigenen()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid(), c = Guid.NewGuid();
        var boards = new Dictionary<Guid, List<int>> { [a] = [1], [b] = [1], [c] = [1, 2] };

        var meldungen = Sammelmeldungen.JeBoard([a, b, c], boards);

        Assert.That(meldungen, Is.EqualTo(new[] { (1, 3), (2, 1) }));
    }

    [Test]
    public void I5_Wenn_5000_Aufgaben_auf_einem_Board_liegen_dann_ist_es_eine_Meldung_mit_Zahl_5000()
    {
        var aufgaben = Enumerable.Range(0, 5000).Select(_ => Guid.NewGuid()).ToArray();
        var boards = aufgaben.ToDictionary(aufgabe => aufgabe, _ => new List<int> { 7 });

        var meldungen = Sammelmeldungen.JeBoard(aufgaben, boards);

        Assert.That(meldungen, Is.EqualTo(new[] { (7, 5000) }));
    }

    [Test]
    public void I3_Wenn_eine_Aufgabe_kein_aktives_Board_hat_dann_gibt_es_keine_Meldung()
    {
        var meldungen = Sammelmeldungen.JeBoard([Guid.NewGuid()], new Dictionary<Guid, List<int>>());

        Assert.That(meldungen, Is.Empty);
    }
}

using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Tests.Aufgaben.Lesen;

[TestFixture]
public sealed class AnsichtenlisteTests
{
    [Test]
    public void Wenn_die_Ansichten_einer_Aufgabe_gerechnet_werden_dann_sind_es_Inhalt_Zeiten_Details_und_Verlauf_zuletzt()
    {
        var ansichten = Ansichtenliste.Rechne();

        var namen = new List<string>();
        foreach (var name in ansichten)
        {
            namen.Add(name);
        }

        Assert.That(namen, Is.EqualTo(new[] { "inhalt", "zeiten", "details", "verlauf" }));
        Assert.That(ansichten.Ansichtenanzahl, Is.EqualTo(4));
        Assert.That(ansichten[ansichten.Ansichtenanzahl - 1], Is.EqualTo("verlauf"));
    }
}

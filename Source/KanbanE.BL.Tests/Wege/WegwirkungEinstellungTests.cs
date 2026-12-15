using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Wege;

namespace KanbanE.BL.Tests.Wege;

// B1504 (I0046, ADR-0101 Festlegung 2): eine Einstellung ist ein Schreibweg der Art Board mit der Mindeststufe administrator — eine Definition an der Wirkung.
[TestFixture]
public class WegwirkungEinstellungTests
{
    [Test]
    public void Wenn_der_Weg_Board_mit_administrator_schreibt_dann_ist_er_eine_Einstellung()
    {
        Assert.That(Wegwirkung.Board(Boardstufe.Administrator).IstEinstellung, Is.True);
    }

    [Test]
    public void Wenn_der_Weg_Board_mit_administrator_nur_liest_dann_ist_er_keine_Einstellung()
    {
        Assert.That(Wegwirkung.BoardLesend(Boardstufe.Administrator).IstEinstellung, Is.False, "Rechte lesen und Löschfolgen");
        Assert.That(Wegwirkung.BoardLesend(Boardstufe.Eingeladen).IstEinstellung, Is.False);
    }

    [Test]
    public void Wenn_der_Weg_Board_mit_bearbeiten_schreibt_dann_ist_er_keine_Einstellung_auch_nicht_mit_Nachtrag_administrator()
    {
        Assert.That(Wegwirkung.Board(Boardstufe.Bearbeiten).IstEinstellung, Is.False);
        Assert.That(Wegwirkung.Board(Boardstufe.Bearbeiten, Boardstufe.Administrator).IstEinstellung, Is.False);
    }

    [Test]
    public void Wenn_die_Wirkung_nicht_Board_ist_dann_ist_sie_nie_eine_Einstellung()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Wegwirkung.Aufgabe(Boardstufe.Administrator).IstEinstellung, Is.False);
            Assert.That(Wegwirkung.AufgabeLesend(Boardstufe.Administrator).IstEinstellung, Is.False);
            Assert.That(Wegwirkung.Instanz.IstEinstellung, Is.False);
            Assert.That(Wegwirkung.Eigen.IstEinstellung, Is.False);
            Assert.That(Wegwirkung.Offen.IstEinstellung, Is.False);
            Assert.That(Wegwirkung.Anonym.IstEinstellung, Is.False);
            Assert.That(Wegwirkung.Sichtbare.IstEinstellung, Is.False);
        });
    }
}

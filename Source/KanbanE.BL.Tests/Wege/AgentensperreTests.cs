using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Personen;
using KanbanE.BL.Wege;

namespace KanbanE.BL.Tests.Wege;

// B1505 (I0046, ADR-0101 Festlegung 3 und 4): die Sperre ist eine reine Entscheidung aus Benutzer und Wirkung des Wegs; der Code nennt nie Board, Weg oder Kopfwert.
[TestFixture]
public class AgentensperreTests
{
    private static readonly Wegwirkung Einstellung = Wegwirkung.Board(Boardstufe.Administrator);

    private static AngemeldeterBenutzer Benutzer(Zugangsart zugang, bool alsAgent) =>
        new(1, "mira", "mi", false, "hash", false, 11, zugang, zugang == Zugangsart.Key ? Guid.NewGuid() : null,
            alsAgent ? new Handelnder(7, "entw", "Entwickler-Agent", Personenart.Agent) : null);

    [Test]
    public void Wenn_ein_Agent_einen_Einstellungsweg_ruft_dann_lautet_die_Abweisung_agent_einstellung_gesperrt()
    {
        Assert.That(Agentensperre.Pruefe(Benutzer(Zugangsart.Key, true), Einstellung), Is.EqualTo("agent.einstellung-gesperrt"));
        Assert.That(Agentensperre.Fehlercode, Is.EqualTo("agent.einstellung-gesperrt"));
    }

    [Test]
    public void Wenn_der_Key_als_eigene_Person_handelt_dann_gibt_es_keine_Abweisung()
    {
        Assert.That(Agentensperre.Pruefe(Benutzer(Zugangsart.Key, false), Einstellung), Is.Null);
    }

    [Test]
    public void Wenn_eine_Sitzung_den_Weg_ruft_dann_gibt_es_keine_Abweisung()
    {
        Assert.That(Agentensperre.Pruefe(Benutzer(Zugangsart.Sitzung, false), Einstellung), Is.Null);
        Assert.That(Agentensperre.Pruefe(Benutzer(Zugangsart.Sitzung, true), Einstellung), Is.Null, "ein Handelnder an einer Sitzung ist kein Agent");
    }

    [Test]
    public void Wenn_der_Weg_keine_Einstellung_ist_oder_keine_Wirkung_hat_dann_gibt_es_keine_Abweisung_fuer_den_Agenten()
    {
        var agent = Benutzer(Zugangsart.Key, true);
        Assert.Multiple(() =>
        {
            Assert.That(Agentensperre.Pruefe(agent, Wegwirkung.Board(Boardstufe.Bearbeiten)), Is.Null);
            Assert.That(Agentensperre.Pruefe(agent, Wegwirkung.Board(Boardstufe.Bearbeiten, Boardstufe.Administrator)), Is.Null);
            Assert.That(Agentensperre.Pruefe(agent, Wegwirkung.BoardLesend(Boardstufe.Administrator)), Is.Null);
            Assert.That(Agentensperre.Pruefe(agent, Wegwirkung.Aufgabe(Boardstufe.Bearbeiten)), Is.Null);
            Assert.That(Agentensperre.Pruefe(agent, Wegwirkung.Instanz), Is.Null);
            Assert.That(Agentensperre.Pruefe(agent, null), Is.Null, "ein Fangweg ohne Wirkung schreibt nie");
        });
    }

    [Test]
    public void Wenn_der_Fehlercode_gelesen_wird_dann_gehoert_er_nicht_zu_den_Kopffehlern()
    {
        Assert.That(Wercodes.Alle, Does.Not.Contain(Agentensperre.Fehlercode));
    }
}

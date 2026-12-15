using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Boards.Rechte;

// B1508 (I0046, ADR-0101 Festlegung 6, Angriffsmatrix I0046 Z3, Z4): RechtSetzen und RechtEntziehen nehmen an, der Handelnde sei der Benutzer selbst (EigenePersonId). Ein Agent wird
// schon im Host abgewiesen; fiele der Host aus, wirft der Wächter vor jeder Abfrage (Programmierfehler, kein Benutzerpfad). Die Verbindung zeigt auf einen Port, an dem nichts
// lauscht: eine Abfrage wäre eine SqlException, kein InvalidOperationException — der Wurf kommt also nachweislich davor.
[TestFixture]
public class RechteWaechterTests
{
    private const string Unerreichbar = "Server=127.0.0.1,1;Database=kanbanE_Test_ohne;User Id=nie;Password=nie;Connect Timeout=1;TrustServerCertificate=true";

    private static readonly Handelnder Entw = new(7, "entw", "Entwickler-Agent", Personenart.Agent);

    private static AngemeldeterBenutzer Agent() =>
        new(1, "mira", "mi", false, "hash", false, 11, Zugangsart.Key, Guid.NewGuid(), Entw);

    [Test]
    public void Wenn_RechtSetzen_mit_einem_Agenten_gerufen_wird_dann_wirft_es_vor_jeder_Abfrage_und_liest_keinen_Koerper()
    {
        var setzen = new RechtSetzen(Unerreichbar, TimeProvider.System, new LeererEreignisverteiler());
        var koerperGelesen = 0;

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() => setzen.AusfuehrenAsync(Agent(), "entwicklung", "jb",
            _ => { koerperGelesen++; return Task.FromResult<Rohkoerper>(new Rohkoerper.KoerperGelesen("""{"stufe":"bearbeiten"}"""u8.ToArray())); }, default));

        Assert.That(fehler!.Message, Does.Contain("Agent"));
        Assert.That(koerperGelesen, Is.Zero);
    }

    [Test]
    public void Wenn_RechtEntziehen_mit_einem_Agenten_gerufen_wird_dann_wirft_es_vor_jeder_Abfrage()
    {
        var entziehen = new RechtEntziehen(Unerreichbar, TimeProvider.System, new LeererEreignisverteiler());

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(() => entziehen.AusfuehrenAsync(Agent(), "entwicklung", "jb", default));

        Assert.That(fehler!.Message, Does.Contain("Agent"));
    }
}

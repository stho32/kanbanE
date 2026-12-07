using KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Tests.Benutzerverwaltung.Anmeldungseinrichten;

// B0675 (R00059, ADR-0051 Zustandstabelle, Angriffsmatrix I0206 Z1–Z5): eine Abtastung über alle Merkmalssätze; die Erwartung je Zelle
// steht hier als Tabelle, nicht als Ableitung aus der Regel.
[TestFixture]
public sealed class AnmeldungseinrichtungsregelTests
{
    private static readonly Dictionary<(Personenart, Benutzerstand, Personenzustand), Anmeldungseinrichtungsentscheid> Erwartung = new()
    {
        [(Personenart.Mensch, Benutzerstand.Keiner, Personenzustand.Aktiv)] = Anmeldungseinrichtungsentscheid.Einrichten,
        [(Personenart.Mensch, Benutzerstand.Keiner, Personenzustand.Stillgelegt)] = Anmeldungseinrichtungsentscheid.PersonStillgelegt,
        [(Personenart.Mensch, Benutzerstand.Aktiv, Personenzustand.Aktiv)] = Anmeldungseinrichtungsentscheid.HatBenutzer,
        [(Personenart.Mensch, Benutzerstand.Aktiv, Personenzustand.Stillgelegt)] = Anmeldungseinrichtungsentscheid.HatBenutzer,
        [(Personenart.Mensch, Benutzerstand.Geloescht, Personenzustand.Aktiv)] = Anmeldungseinrichtungsentscheid.BenutzerGeloescht,
        [(Personenart.Mensch, Benutzerstand.Geloescht, Personenzustand.Stillgelegt)] = Anmeldungseinrichtungsentscheid.BenutzerGeloescht,
        [(Personenart.Agent, Benutzerstand.Keiner, Personenzustand.Aktiv)] = Anmeldungseinrichtungsentscheid.PersonIstAgent,
        [(Personenart.Agent, Benutzerstand.Keiner, Personenzustand.Stillgelegt)] = Anmeldungseinrichtungsentscheid.PersonIstAgent,
        [(Personenart.Agent, Benutzerstand.Aktiv, Personenzustand.Aktiv)] = Anmeldungseinrichtungsentscheid.PersonIstAgent,
        [(Personenart.Agent, Benutzerstand.Aktiv, Personenzustand.Stillgelegt)] = Anmeldungseinrichtungsentscheid.PersonIstAgent,
        [(Personenart.Agent, Benutzerstand.Geloescht, Personenzustand.Aktiv)] = Anmeldungseinrichtungsentscheid.PersonIstAgent,
        [(Personenart.Agent, Benutzerstand.Geloescht, Personenzustand.Stillgelegt)] = Anmeldungseinrichtungsentscheid.PersonIstAgent
    };

    [Test]
    public void Wenn_alle_Merkmalssaetze_abgetastet_werden_dann_entscheidet_die_Regel_je_Zelle_wie_die_Tabelle()
    {
        var arten = Enum.GetValues<Personenart>();
        var benutzerstaende = Enum.GetValues<Benutzerstand>();
        var zustaende = Enum.GetValues<Personenzustand>();
        var abgetastet = 0;

        foreach (var art in arten)
        {
            foreach (var benutzer in benutzerstaende)
            {
                foreach (var zustand in zustaende)
                {
                    Assert.That(Erwartung, Does.ContainKey((art, benutzer, zustand)),
                        $"Merkmalssatz außerhalb der Tabelle ({art}, {benutzer}, {zustand}): erst die Tabelle der ADR-0051 erweitern");
                    var entscheid = Anmeldungseinrichtungsregel.Entscheide(new Personenmerkmale(1, "Paula Koch", art, benutzer, zustand));
                    Assert.That(entscheid, Is.EqualTo(Erwartung[(art, benutzer, zustand)]), $"{art}, {benutzer}, {zustand}");
                    abgetastet++;
                }
            }
        }

        Assert.That(abgetastet, Is.EqualTo(Erwartung.Count), "die Tabelle nennt keine Zelle, die es nicht gibt");
        Assert.That(Erwartung.Values.Count(e => e == Anmeldungseinrichtungsentscheid.Einrichten), Is.EqualTo(1), "Einrichten ist genau Zustand 1");
    }

    [Test]
    public void Wenn_ein_unbekannter_Benutzerstand_vorliegt_dann_wird_nicht_eingerichtet_sondern_abgelehnt()
    {
        var unbekannt = new Personenmerkmale(1, "Paula Koch", Personenart.Mensch, (Benutzerstand)99, Personenzustand.Aktiv);

        Assert.That(() => Anmeldungseinrichtungsregel.Entscheide(unbekannt), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void Wenn_ein_unbekannter_Zustand_vorliegt_dann_wird_nicht_eingerichtet()
    {
        var unbekannt = new Personenmerkmale(1, "Paula Koch", Personenart.Mensch, Benutzerstand.Keiner, (Personenzustand)99);

        Assert.That(Anmeldungseinrichtungsregel.Entscheide(unbekannt), Is.Not.EqualTo(Anmeldungseinrichtungsentscheid.Einrichten));
    }

    [Test]
    public void Wenn_eine_unbekannte_Art_vorliegt_dann_wird_nicht_eingerichtet()
    {
        var unbekannt = new Personenmerkmale(1, "Paula Koch", (Personenart)99, Benutzerstand.Keiner, Personenzustand.Aktiv);

        Assert.That(Anmeldungseinrichtungsregel.Entscheide(unbekannt), Is.Not.EqualTo(Anmeldungseinrichtungsentscheid.Einrichten));
    }
}

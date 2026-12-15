using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Benutzer;

// B1503 (I0046, ADR-0101 Festlegung 1): „handelt als Agent“ ist genau Zugang Key und ein Handelnder — die einzige Lesestelle der Art der handelnden Person für Agentenregeln.
[TestFixture]
public class HandeltAlsAgentTests
{
    private static readonly Handelnder Entw = new(7, "entw", "Entwickler-Agent", Personenart.Agent);

    private static AngemeldeterBenutzer Mi(Zugangsart zugang, Handelnder? handelnde) =>
        new(1, "mira", "mi", false, "hash", false, 11, zugang, zugang == Zugangsart.Key ? Guid.NewGuid() : null, handelnde);

    [Test]
    public void Wenn_der_Zugang_eine_Sitzung_ohne_Handelnden_ist_dann_handelt_er_nicht_als_Agent()
    {
        Assert.That(Mi(Zugangsart.Sitzung, null).HandeltAlsAgent, Is.False);
    }

    [Test]
    public void Wenn_der_Zugang_ein_Key_ohne_Handelnden_ist_dann_handelt_er_als_sein_Benutzer_und_nicht_als_Agent()
    {
        Assert.That(Mi(Zugangsart.Key, null).HandeltAlsAgent, Is.False, "kein Kopf oder das eigene Kürzel: Handelnde ist null");
    }

    [Test]
    public void Wenn_der_Zugang_ein_Key_mit_einem_Handelnden_der_Art_Agent_ist_dann_handelt_er_als_Agent()
    {
        Assert.That(Mi(Zugangsart.Key, Entw).HandeltAlsAgent, Is.True);
    }

    [Test]
    public void Wenn_eine_Sitzung_einen_Handelnden_traegt_dann_handelt_sie_nie_als_Agent()
    {
        Assert.That(Mi(Zugangsart.Sitzung, Entw).HandeltAlsAgent, Is.False, "der Kopf wird bei einer Sitzung nie gelesen; ein künstlich gesetzter Wert wirkt nicht");
    }

    // ADR-0101 Festlegung 6 (zweites Schloss): eine Sitzung und ein Key als eigene Person richten ein, ein Key mit Agentenkopf nie.
    [Test]
    public void Wenn_die_Einrichtung_gefragt_wird_dann_darf_sie_eine_Sitzung_und_ein_Key_als_eigene_Person_nie_ein_Agent_und_der_Waechter_wirft_fuer_ihn()
    {
        var sitzung = Mi(Zugangsart.Sitzung, null);
        var eigenerKey = Mi(Zugangsart.Key, null);
        var agentenKey = Mi(Zugangsart.Key, Entw);

        Assert.Multiple(() =>
        {
            Assert.That((sitzung.DarfEinrichten, eigenerKey.DarfEinrichten, agentenKey.DarfEinrichten), Is.EqualTo((true, true, false)));
            Assert.That(sitzung.VerlangeDarfEinrichten, Throws.Nothing);
            Assert.That(eigenerKey.VerlangeDarfEinrichten, Throws.Nothing);
            Assert.That(agentenKey.VerlangeDarfEinrichten, Throws.InvalidOperationException);
        });
    }
}

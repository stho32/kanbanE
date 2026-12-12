using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Tests.Ereignisse.Nachtragen;

// B1226 (ADR-0080 Festlegung 1; Angriffsmatrix I0241 F3): die Abbildung Nachtragsergebnis → Abweisung steht an einer Stelle für alle drei Aufrufer.
[TestFixture]
public sealed class NachtragsabweisungTests
{
    [Test]
    public void Wenn_das_Recht_fehlt_dann_ist_der_Grund_recht_fehlt_und_das_Recht_ist_die_Ursache()
    {
        Assert.That(Nachtragsabweisung.Aus(new Nachtragsergebnis.OhneRecht()), Is.EqualTo(new Nachtragsabweisung("zeitpunkt.recht-fehlt", true)));
    }

    [Test]
    public void Wenn_der_Zeitpunkt_zu_spaet_oder_zu_frueh_ist_dann_tragen_sie_ihren_Code_ohne_Rechtsursache()
    {
        Assert.That(Nachtragsabweisung.Aus(new Nachtragsergebnis.Zukunft()), Is.EqualTo(new Nachtragsabweisung("zeitpunkt.zukunft", false)));
        Assert.That(Nachtragsabweisung.Aus(new Nachtragsergebnis.ZuFrueh()), Is.EqualTo(new Nachtragsabweisung("zeitpunkt.zu-frueh", false)));
    }

    [Test]
    public void Wenn_die_Entscheidung_keine_Abweisung_ist_dann_wirft_die_Abbildung()
    {
        Assert.Throws<InvalidOperationException>(() => Nachtragsabweisung.Aus(new Nachtragsergebnis.Entschieden(Zeitangabe.Jetzt(DateTimeOffset.UnixEpoch))));
    }
}

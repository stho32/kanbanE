using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Tests.Aufgaben;

// B1227 (R00120; ADR-0080 Festlegung 4; Angriffsmatrix I0241 A2, A3, A7, A12): die Regel „Administrator auf einem sichtbaren Board der Aufgabe oder
// Superadmin“ als reine Entscheidung über die sichtbaren Plätze; welche Plätze sichtbar sind (aktiv, nicht archiviert, nicht gelöscht), liest die
// Abfrage — dort prüft der Integrationstest KommentierenNachtragenTests A8.
[TestFixture]
public sealed class NachtragsrechtTests
{
    private static AngemeldeterBenutzer Benutzer(bool superadmin = false) =>
        new(1, "mi", "mi", superadmin, "hash", false, 10, Zugangsart.Sitzung);

    private static SichtbarerPlatz Platz(bool bearbeitbar, bool administrierbar) => new(1, "entwicklung", "Entwicklung", 1, "Zu erledigen", bearbeitbar, administrierbar);

    [Test]
    public void Wenn_ein_sichtbarer_Platz_administrierbar_ist_dann_gilt_das_Recht()
    {
        Assert.That(Nachtragsrecht.Gilt(Benutzer(), new SichtbarePlaetze([Platz(true, false), Platz(true, true)])), Is.True);
    }

    [Test]
    public void Wenn_kein_Platz_administrierbar_ist_dann_gilt_es_nicht_auch_nicht_bei_vielen_bearbeitbaren_Plaetzen()
    {
        Assert.That(Nachtragsrecht.Gilt(Benutzer(), new SichtbarePlaetze([Platz(true, false), Platz(true, false), Platz(false, false)])), Is.False);
    }

    [Test]
    public void Wenn_kein_Platz_sichtbar_ist_dann_gilt_es_nicht()
    {
        Assert.That(Nachtragsrecht.Gilt(Benutzer(), new SichtbarePlaetze([])), Is.False);
    }

    [Test]
    public void Wenn_der_Benutzer_Superadmin_ist_dann_gilt_es_auch_ohne_Platz_und_ohne_Stufe()
    {
        Assert.That(Nachtragsrecht.Gilt(Benutzer(superadmin: true), new SichtbarePlaetze([])), Is.True);
        Assert.That(Nachtragsrecht.Gilt(Benutzer(superadmin: true), new SichtbarePlaetze([Platz(false, false)])), Is.True);
    }

    [Test]
    public void Wenn_Administrierbar_gesetzt_aber_Bearbeitbar_nicht_dann_entscheidet_Administrierbar()
    {
        Assert.That(Nachtragsrecht.Gilt(Benutzer(), new SichtbarePlaetze([Platz(false, true)])), Is.True, "die Regel liest nicht Bearbeitbar");
    }
}

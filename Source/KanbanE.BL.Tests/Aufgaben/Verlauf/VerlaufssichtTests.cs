using KanbanE.BL.Aufgaben.Verlauf;

namespace KanbanE.BL.Tests.Aufgaben.Verlauf;

// B1806 (R00169 K4–K6, K11; Angriffsmatrix I0113 C3, D1–D4): die eine Sichtregel, abgetastet über jede Art × {ohne Board, sichtbares, nicht sichtbares Board}. Dass ein archiviertes, ein
// gelöschtes oder (für den Superadmin) ein fremdes Board „nicht sichtbar“ ist, entscheidet das Sichtprädikat der Abfrage (Integrationstest); hier gilt nur, was daraus folgt.
[TestFixture]
public sealed class VerlaufssichtTests
{
    private static readonly string[] Feldarten =
    [
        "aufgabe.titel", "aufgabe.klasse", "aufgabe.labels", "aufgabe.faellig", "aufgabe.beschreibung", "aufgabe.herkunft", "aufgabe.commits", "aufgabe.signal", "aufgabe.zustaendige",
        "aufgabe.reserviert", "aufgabe.freigegeben", "teilaufgabe.angelegt", "teilaufgabe.text", "teilaufgabe.erledigt", "teilaufgabe.geoeffnet", "teilaufgabe.entfernt",
        "teilaufgabe.wiederhergestellt", "teilaufgabe.verschoben", "aufgabe.ausgegliedert", "aufgabe.archiviert", "aufgabe.zurueckgeholt"
    ];

    private static Verlaufszeile Zeile(string art, Verlaufsherkunft herkunft, int? boardId, bool sichtbar, int? von = null) =>
        new(1, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, false, 1, 1, herkunft, art, boardId, sichtbar, von, boardId is null ? null : 2, null, null, Verlaufssichtart.Voll);

    [TestCaseSource(nameof(Feldarten))]
    public void Eine_Feldaenderung_ohne_Board_ist_fuer_jeden_voll_auch_wenn_ein_Board_der_Aufgabe_verborgen_ist(string art)
    {
        Assert.That(Verlaufssicht.Beurteile(Zeile(art, Verlaufsherkunft.Feldereignis, null, false)), Is.EqualTo(Verlaufssichtart.Voll));
        Assert.That(Verlaufssicht.Beurteile(Zeile(art, Verlaufsherkunft.Feldereignis, null, true)), Is.EqualTo(Verlaufssichtart.Voll));
    }

    [Test]
    public void Das_Anlegen_ohne_Board_ist_voll()
    {
        Assert.That(Verlaufssicht.Beurteile(Zeile("aufgabe.angelegt", Verlaufsherkunft.Feldereignis, null, false)), Is.EqualTo(Verlaufssichtart.Voll));
    }

    [Test]
    public void Das_Anlegen_auf_einem_sichtbaren_Board_ist_voll_und_auf_einem_verborgenen_ohne_Ort()
    {
        Assert.That(Verlaufssicht.Beurteile(Zeile("aufgabe.angelegt", Verlaufsherkunft.Feldereignis, 7, true)), Is.EqualTo(Verlaufssichtart.Voll));
        Assert.That(Verlaufssicht.Beurteile(Zeile("aufgabe.angelegt", Verlaufsherkunft.Feldereignis, 7, false)), Is.EqualTo(Verlaufssichtart.OhneOrt));
    }

    [TestCase("aufgabe.bewegt", 3)]
    [TestCase("aufgabe.zugang", null)]
    public void Jede_Bewegung_auf_einem_verborgenen_Board_ist_anonym_Bewegen_und_Zugang_gleich(string art, int? von)
    {
        Assert.That(Verlaufssicht.Beurteile(Zeile(art, Verlaufsherkunft.Spaltenwechsel, 7, false, von)), Is.EqualTo(Verlaufssichtart.Anonym));
        Assert.That(Verlaufssicht.Beurteile(Zeile(art, Verlaufsherkunft.Spaltenwechsel, 7, true, von)), Is.EqualTo(Verlaufssichtart.Voll));
    }

    [Test]
    public void Das_Entfernen_vom_Board_fehlt_auf_einem_verborgenen_Board_nie_anonym()
    {
        Assert.That(Verlaufssicht.Beurteile(Zeile("aufgabe.board-entfernt", Verlaufsherkunft.Feldereignis, 7, false)), Is.EqualTo(Verlaufssichtart.Verborgen));
        Assert.That(Verlaufssicht.Beurteile(Zeile("aufgabe.board-entfernt", Verlaufsherkunft.Feldereignis, 7, true)), Is.EqualTo(Verlaufssichtart.Voll));
    }

    [TestCaseSource(nameof(Feldarten))]
    public void Eine_neue_Art_mit_Board_ohne_Regel_fehlt_auf_einem_verborgenen_Board(string art)
    {
        Assert.That(Verlaufssicht.Beurteile(Zeile(art, Verlaufsherkunft.Feldereignis, 7, false)), Is.EqualTo(Verlaufssichtart.Verborgen), "geschlossen: eine unbekannte Art mit Ort verrät nie etwas");
        Assert.That(Verlaufssicht.Beurteile(Zeile("aufgabe.neu-erfunden", Verlaufsherkunft.Feldereignis, 7, false)), Is.EqualTo(Verlaufssichtart.Verborgen));
    }

    [Test]
    public void Eine_neue_Art_ohne_Board_ist_voll_aber_nur_mit_den_Grundfeldern_der_Darstellung()
    {
        Assert.That(Verlaufssicht.Beurteile(Zeile("aufgabe.neu-erfunden", Verlaufsherkunft.Feldereignis, null, false)), Is.EqualTo(Verlaufssichtart.Voll));
    }
}

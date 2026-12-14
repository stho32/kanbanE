using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.IntegrationTests.Nummernkreise;

// B0979 (R00100 K1; ADR-0061 Entscheidung 3): jeder Leser einer Nummer nennt die Art des Kreises; die Anzeige entsteht daraus.
[TestFixture]
public sealed class NummernanzeigeLesenTests
{
    [Test]
    public async Task Wenn_ein_Board_auf_NUM_steht_dann_nennen_Anlegeantwort_Leseantwort_Karte_und_Board_Sicht_die_Art_global()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync("Einkauf");
        var eigene = await welt.LegeAufgabeAnAsync("einkauf", "Eigene");
        await welt.LegeKreisAnAsync("NUM");
        await welt.StelleUmAsync("einkauf", "NUM");

        var globale = await welt.LegeAufgabeAnAsync("einkauf", "Globale");

        Assert.That((globale.Aufgabennummer, globale.Aufgabennummer.Anzeige), Is.EqualTo((new Aufgabennummer(Nummernkreisart.Global, "NUM", 1), "NUM-1")));
        Assert.That(eigene.Aufgabennummer.Anzeige, Is.EqualTo("einkauf#1"));
        var gelesen = await new AufgabeLesen(welt.Verbindung, TimeProvider.System).AusfuehrenAsync(welt.Sa, globale.Id.ToString());
        var kopf = ((Aufgabenleseergebnis.AufgabeGelesen)gelesen).Aufgabe.Kopf;
        Assert.That(kopf.Nummer, Is.EqualTo(new Aufgabennummer(Nummernkreisart.Global, "NUM", 1)));
        var sicht = await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Sa, "einkauf", new(null, false));
        var gefunden = (Boardleseergebnis.Gefunden)sicht;
        Assert.That(gefunden.Sicht.Nummernkreis, Is.EqualTo(new Nummernkreissicht(Nummernkreisart.Global, "NUM", 2)));
        var nummern = new List<string>();
        foreach (var spalte in gefunden.Sicht.Spalten)
        {
            foreach (var karte in spalte.Seite.Karten)
            {
                nummern.Add(karte.Nummer!.Anzeige);
            }
        }

        nummern.Sort(StringComparer.Ordinal);
        Assert.That(nummern, Is.EqualTo(new[] { "NUM-1", "einkauf#1" }), "Karte: globale Nummer vollständig, eigene weiter einkauf#1");
        Assert.That(board.Slug, Is.EqualTo("einkauf"));
    }
}

using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// I0090 F0103 B1366 (R00136, Welt-Regel E1, Angriffsmatrix I0090 X9): die Feldliste der Welt. Jeder Freitext von „Personal“ trägt den Marker; die Welt
// ohne „Personal“ trägt ihn nirgends, und die Aufgaben von „Entwicklung“ tragen ihn in keinem Feld. Kommt ein Textfeld hinzu, scheitert der Test mit der Zahl, bis die
// Welt es füllt (und hier einträgt) oder es als Feld ohne Besitzer „Personal“ gilt.
[TestFixture]
[Category("Akzeptanz")]
public class WeltFeldlisteTests
{
    private static readonly IReadOnlyList<string> FelderMitMarker =
    [
        "Aufgabe.Titel", "AufgabeBeschreibung.Text", "AufgabeEreignis.NeuerWert", "AufgabeHerkunft.Verweis", "AufgabeKommentar.Text", "AufgabeLabel.Label",
        "AufgabeReservierung.Instanz", "AufgabeSchluessel.Schluessel", "AufgabeTeilaufgabe.Text", "Board.Slug", "Board.Titel", "BoardEreignis.NeuerWert",
        "BoardInfo.Text", "BoardKlasse.Bezeichnung", "BoardTermin.Name", "Nummernkreis.Kennung", "Spalte.Name", "Spalte.Notiz"
    ];

    private const int Textfelder = 64;

    [Test]
    public async Task Wenn_die_Welt_mit_Personal_gebaut_ist_dann_tragen_genau_die_Textfelder_von_Personal_den_Marker()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        var mitMarker = await Datenbankleser.TextspaltenMitAsync(welt.Verbindung, Marker.Text);
        var alle = await Datenbankleser.AnzahlTextspaltenAsync(welt.Verbindung);
        // Die Wertemengen von Farbe und Eigentümer lassen den Freitextmarker nicht zu.
        var belegtePersonalspalten = await Datenbankleser.LiesIntAsync(welt.Verbindung, $"""
            SELECT COUNT(*)
              FROM dbo.Spalte
             WHERE Id = {welt.PersonalSpalte}
               AND Farbe = 'violet'
               AND Eigentuemer = 'human';
            """);

        using var pruefungen = Assert.EnterMultipleScope();
        Assert.That(mitMarker, Is.EquivalentTo(FelderMitMarker), "Textfelder mit Marker");
        Assert.That(belegtePersonalspalten, Is.EqualTo(1), "Spalte.Farbe und Spalte.Eigentuemer auf Personal");
        Assert.That(alle, Is.EqualTo(Textfelder), "Anzahl der Textfelder der Datenbank: ein neues Feld ist hier einzuordnen");
    }

    [Test]
    public async Task Wenn_die_Welt_ohne_Personal_gebaut_ist_dann_steht_der_Marker_in_keinem_Textfeld_und_keine_Aufgabe_von_Entwicklung_traegt_ihn()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);

        Assert.That(await Datenbankleser.TextspaltenMitAsync(welt.Verbindung, Marker.Text), Is.Empty);
        Assert.That(await Datenbankleser.TextspaltenMitAsync(welt.Verbindung, Marker.Slug), Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Welt_mit_Personal_gebaut_ist_dann_tragen_die_drei_Aufgaben_von_Entwicklung_den_Marker_in_keinem_Feld()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        foreach (var guid in welt.Aufgaben.Where(eintrag => eintrag.Key.StartsWith(Marker.Entwicklung, StringComparison.Ordinal)).Select(eintrag => eintrag.Value))
        {
            var antwort = await welt.LiesAsync($"/api/aufgaben/{guid}", welt.JbSitzung);
            Assert.That(Markerscan.Funde(antwort, [Marker.Text]), Is.Empty, $"Aufgabe {guid} aus der Sicht von jb");
        }
    }
}

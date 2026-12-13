using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using static KanbanE.AcceptanceTests.Testsprache.Eingeladener.Eingeladenenwelt;

namespace KanbanE.AcceptanceTests.Testsprache.Eingeladener;

// Angriffsmatrix I0089 Teil G und H: eine Aufgabe auf zwei Boards und die Herabstufung mitten im Betrieb.
internal sealed class Kontrollfaelle(Eingeladenenwelt welt)
{
    public async Task PruefeGemischtAsync()
    {
        var entwicklung = await welt.NeuesZielAsync();
        var betrieb = await welt.NeuesZielAsync();
        await entwicklung.LegeAuchAufAsync(betrieb.Slug);
        await Aufgabenbestand.SetzeStufeAsync(welt.Verbindung, betrieb.Slug, AufgabeAnlegen.Jb, 2);
        var aenderung = Koerper(new { beschreibung = "## Geändert vom Bearbeiter" });

        var aufgabeAendern = await welt.RufeAlsJbMitSitzungAsync("PATCH", entwicklung.Aufgabenpfad, aenderung);
        Assert.That(aufgabeAendern.Status, Is.EqualTo(200), "G1: eingeladen auf dem einen, bearbeiten auf dem anderen Board: die gemeinsame Aufgabe ändert er " + aufgabeAendern.Inhalt);
        var aufgabeMitKey = await welt.RufeAlsJbMitKeyAsync("POST", entwicklung.Aufgabenpfad + "/kommentare", Koerper(new { text = "Vom Key des Bearbeiters" }));
        Assert.That(aufgabeMitKey.Status, Is.EqualTo(201).Or.EqualTo(200), "G2: derselbe Weg mit Key " + aufgabeMitKey.Inhalt);

        var boardweg = await welt.RufeAlsJbMitSitzungAsync("PUT", $"/api/boards/{entwicklung.Slug}/titel", Koerper(new { titel = "Umbenannt" }));
        Assert.That((boardweg.Status, EingeladenerSchreibtNie.Fehlercode(boardweg)), Is.EqualTo((403, "recht.fehlt")), "G3: der Boardweg auf dem Board, wo er nur eingeladen ist");
        var boardwegMitKey = await welt.RufeAlsJbMitKeyAsync("PUT", $"/api/boards/{entwicklung.Slug}/info", Koerper(new { text = "Ein Key" }));
        Assert.That(boardwegMitKey.Status, Is.EqualTo(403), "G4: derselbe mit Key");

        var nurDort = await welt.NeuesZielAsync();
        var alleinAufEntwicklung = await welt.RufeAlsJbMitSitzungAsync("PATCH", nurDort.Aufgabenpfad, aenderung);
        Assert.That((alleinAufEntwicklung.Status, EingeladenerSchreibtNie.Fehlercode(alleinAufEntwicklung)), Is.EqualTo((403, "recht.fehlt")),
            "G5: liegt die Aufgabe nur auf dem Board, wo jb eingeladen ist, bleibt sie ihm verschlossen");
    }

    public async Task PruefeHerabstufungWirktSofortAsync()
    {
        var ziel = await welt.NeuesZielAsync();
        await Aufgabenbestand.SetzeStufeAsync(welt.Verbindung, ziel.Slug, AufgabeAnlegen.Jb, 2);
        var kommentar = Koerper(new { text = "Vorher" });
        Assert.That((await welt.RufeAlsJbMitSitzungAsync("POST", ziel.Aufgabenpfad + "/kommentare", kommentar)).Status, Is.EqualTo(201), "H0: als Bearbeiter schreibt er");
        Assert.That((await welt.RufeAlsJbMitKeyAsync("POST", ziel.Aufgabenpfad + "/kommentare", kommentar)).Status, Is.EqualTo(201), "H0: auch mit Key");

        await Aufgabenbestand.SetzeStufeAsync(welt.Verbindung, ziel.Slug, AufgabeAnlegen.Jb, 1);
        var mitSitzung = await welt.RufeAlsJbMitSitzungAsync("POST", ziel.Aufgabenpfad + "/kommentare", kommentar);
        Assert.That((mitSitzung.Status, EingeladenerSchreibtNie.Fehlercode(mitSitzung)), Is.EqualTo((403, "recht.fehlt")), "H4: die Herabstufung wirkt sofort mit derselben Sitzung");
        var mitKey = await welt.RufeAlsJbMitKeyAsync("POST", ziel.Aufgabenpfad + "/kommentare", kommentar);
        Assert.That((mitKey.Status, EingeladenerSchreibtNie.Fehlercode(mitKey)), Is.EqualTo((403, "recht.fehlt")), "H5: und mit demselben Key");
    }
}

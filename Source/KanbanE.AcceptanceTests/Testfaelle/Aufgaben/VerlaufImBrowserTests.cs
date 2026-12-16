using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// B1820 (R00170 K1; Fertig-Kriterium von I0113): die Ansicht „Verlauf“ im Fenster gegen das echte Programm — nur, was der Browser eigens leistet: der Reiter lädt, die Einträge stehen in der Reihenfolge
// der Antwort, der Titel „alt → neu“ steht als Text. Die Regeln der Liste laufen gegen den Weg (VerlaufUeberDieApiTests), die Sätze im Modultest (aufgabe-verlauf.test.cjs).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class VerlaufImBrowserTests
{
    [Test]
    public async Task K1_Wenn_die_Aufgabe_angelegt_umbenannt_und_zweimal_bewegt_wurde_und_mi_den_Reiter_Verlauf_waehlt_dann_stehen_vier_Eintraege_mit_Person_Zeit_und_alt_neu_neueste_zuerst()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.WennMiDenTitelAendertUndZweimalBewegtAsync(fall.Login, "Login repariert");
        await using var seite = await fall.GegebenMiImBrowserAsync();
        await seite.Aufgabenfenster.KlickeKarteAsync("Login repariert");

        await seite.Ansichten.WaehleAsync("Verlauf");
        var zeilen = await seite.Ansichten.VerlaufszeilenAsync();

        Assert.That(zeilen, Has.Count.EqualTo(4));
        Assert.That(zeilen[0], Does.Contain("mi Mira Imhof").And.Match(@"\d{2}\.\d{2}\.\d{4}, \d{2}:\d{2} Uhr").And.Contain("Auf Board „Entwicklung“ von „Erledigt“ nach „Zu erledigen“ bewegt."));
        Assert.That(zeilen[1], Does.Contain("Auf Board „Entwicklung“ von „In Arbeit“ nach „Erledigt“ bewegt."));
        Assert.That(zeilen[2], Does.Contain("mi Mira Imhof").And.Contain("Titel geändert: „Login reparieren“ → „Login repariert“"));
        Assert.That(zeilen[3], Does.Contain("Aufgabe angelegt.").And.Contain("Titel: „Login reparieren“"));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }
}

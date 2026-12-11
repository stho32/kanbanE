using KanbanE.AcceptanceTests.Testsprache.Keys;
using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

internal sealed partial class AlsAgent
{
    // Anmeldename und Kürzel unterscheiden sich im Alltag (stefan.h und st); der Anmeldename gehört zu den Zugangsdaten und steht nie in einer Antwort an Leser.
    public Task BenenneAnmeldenamenVonMiAsync(string anmeldename) =>
        FuehreAusAsync($"UPDATE dbo.Benutzer SET Anmeldename = N'{anmeldename}' WHERE Anmeldename = N'mi'");

    // Anmeldename und Kürzel unterscheiden sich im Alltag (stefan.h und st); der Anmeldename gehört zu den Zugangsdaten und steht nie in einer Antwort an Leser.
    public Task BenenneAnmeldenamenVonMiUmAsync(string anmeldename) =>
        FuehreAusAsync($"UPDATE dbo.Benutzer SET Anmeldename = N'{anmeldename}' WHERE Anmeldename = N'mi'");

    // Die Aufgabe „Release prüfen“ wird von der Person über den Key angelegt, kommentiert („Build grün“), ihr Fortschritt gesetzt und der Info-Text des Boards gesetzt.
    public async Task<Guid> SchreibeAlsAgentAsync(string person)
    {
        var angelegt = await LegeAufgabeAnAsync("Release prüfen", person);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var aufgabe = JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("id").GetGuid();
        var kommentar = await RufeAsync("POST", $"/api/aufgaben/{aufgabe}/kommentare", KeyAufrufe.Koerper(new { text = "Build grün" }), person);
        Assert.That(kommentar.Status, Is.EqualTo(201), kommentar.Inhalt);
        var fortschritt = await RufeAsync("PUT", $"/api/aufgaben/{aufgabe}/fortschritt", KeyAufrufe.Koerper(new { prozent = 75, kurzstatus = "Tests laufen" }), person);
        Assert.That(fortschritt.Status, Is.EqualTo(200), fortschritt.Inhalt);
        var info = await RufeAsync("PUT", $"/api/boards/{Keys.Entwicklung.Slug}/info", KeyAufrufe.Koerper(new { text = "Factory läuft" }), person);
        Assert.That(info.Status, Is.EqualTo(200), info.Inhalt);
        return aufgabe;
    }
}

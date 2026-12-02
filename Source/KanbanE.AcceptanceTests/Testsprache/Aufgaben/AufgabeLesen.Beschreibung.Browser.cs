using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine „Beschreibung im Fenster“ (B0492, B0503): die Beschreibung entsteht über den Änderungsweg der Anwendung.
internal sealed partial class AufgabeLesen
{
    public async Task<int> GegebenDieBeschreibungAsync(Guid aufgabe, string text, string? cookie = null)
    {
        var wer = cookie;
        if (wer is null)
        {
            wer = await MiAsync();
        }

        var antwort = await WennGeaendertWirdAsync(wer, aufgabe.ToString(), Koerper(text, null));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("version").GetInt32();
    }

    public Task<int> WennDerSuperadminSpeichertAsync(Guid aufgabe, string text) => GegebenDieBeschreibungAsync(aufgabe, text, Superadmin);
}

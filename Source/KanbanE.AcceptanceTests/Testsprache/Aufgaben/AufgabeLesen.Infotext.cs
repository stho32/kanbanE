using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed partial class AufgabeLesen
{
    public async Task SetzeInfotextPerSkriptAsync(string text, string? cookie = null)
    {
        if (cookie is null)
            cookie = await MiAsync();
        var inhalt = JsonSerializer.Serialize(new { text });
        var antwort = await _welt.WennInfoGesetztWirdAsync(cookie, inhalt);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }
}

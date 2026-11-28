using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BoardApi(Testinstanz instanz)
{
    public Task<Apiantwort> LegeAnAsync(string titel, string? cookie, string? herkunft = null)
    {
        var inhalt = JsonSerializer.Serialize(new { titel });
        return SendeAsync(inhalt, cookie, herkunft: herkunft);
    }

    public Task<Apiantwort> SendeAsync(string inhalt, string? cookie, string inhaltstyp = "application/json",
        string? herkunft = null, bool gestueckelt = false)
    {
        return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards", inhalt, inhaltstyp, cookie, herkunft,
            Gestueckelt: gestueckelt));
    }

    public async Task PruefeGleichzeitigeAnlageAsync(string titel, string cookie, int anzahl)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = new Task<Apiantwort>[anzahl];
        for (var index = 0; index < anzahl; index++)
        {
            anfragen[index] = LegeNachStartAnAsync(start.Task, titel, cookie);
        }

        start.SetResult();
        var antworten = await Task.WhenAll(anfragen);
        Assert.That(antworten.Count(antwort => antwort.Status == 201), Is.EqualTo(1));
        Assert.That(antworten.Count(antwort => antwort.Status == 409), Is.EqualTo(anzahl - 1));
    }

    private async Task<Apiantwort> LegeNachStartAnAsync(Task start, string titel, string cookie)
    {
        await start;
        return await LegeAnAsync(titel, cookie);
    }
}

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
}

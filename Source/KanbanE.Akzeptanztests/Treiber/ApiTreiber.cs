using System.Text.Json;
using KanbanE.Kern.Instanz;

namespace KanbanE.Akzeptanztests.Treiber;

internal sealed class ApiTreiber
{
    private static readonly HttpClient Client = new();

    public async Task<Instanzauskunft> RufeInstanzAsync(string adresse)
    {
        var antwort = await RufeAsync(adresse, "/api/instanz");
        if (antwort.Status != 200)
        {
            throw new InvalidOperationException($"GET /api/instanz antwortete {antwort.Status}.");
        }

        var gelesen = JsonSerializer.Deserialize<Instanzantwort>(antwort.Inhalt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (gelesen?.Adresse is null || gelesen.Version is null)
        {
            throw new InvalidOperationException("GET /api/instanz lieferte keine Adresse und Version.");
        }

        return new Instanzauskunft(gelesen.Adresse, gelesen.Version);
    }

    public async Task<Apiantwort> RufeAsync(string adresse, string pfad)
    {
        using var antwort = await Client.GetAsync($"{adresse}{pfad}");
        var inhalt = await antwort.Content.ReadAsStringAsync();
        return new Apiantwort((int)antwort.StatusCode, inhalt);
    }

    private sealed record Instanzantwort(string? Adresse, string? Version);
}

internal sealed record Apiantwort(int Status, string Inhalt);

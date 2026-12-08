using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    // Beantwortet GET /api/instanz der Oberfläche mit einem festen Körper (Zustände, die sich am echten Programm nicht herstellen lassen).
    public async Task AntworteAufInstanzMitAsync(string json)
    {
        await _seite.RouteAsync("**/api/instanz", route => route.FulfillAsync(new RouteFulfillOptions
        {
            Status = 200,
            ContentType = "application/json",
            Headers = new Dictionary<string, string> { ["Cache-Control"] = "no-store" },
            Body = json
        }));
    }
}

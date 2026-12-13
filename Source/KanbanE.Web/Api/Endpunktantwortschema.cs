using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace KanbanE.Web.Api;

// GET /api/endpunkte antwortet je nach Abfrage mit einer von drei Formen; die Beschreibung nennt alle drei als Alternativen der 200.
internal static class Endpunktantwortschema
{
    private const string Json = "application/json";

    public static async Task Ergaenze(OpenApiOperation operation, OpenApiOperationTransformerContext kontext, CancellationToken ct)
    {
        var istListenweg = kontext.Description.RelativePath == "api/endpunkte";
        if (!istListenweg)
        {
            return;
        }

        var kurzform = await kontext.GetOrCreateSchemaAsync(typeof(Kurzwegliste), cancellationToken: ct);
        var vollform = await kontext.GetOrCreateSchemaAsync(typeof(Wegliste), cancellationToken: ct);
        var einzelheiten = await kontext.GetOrCreateSchemaAsync(typeof(Einzelheitenantwort), cancellationToken: ct);
        var antwort = operation.Responses!["200"];
        antwort.Content![Json].Schema = new OpenApiSchema { OneOf = [kurzform, vollform, einzelheiten] };
    }
}

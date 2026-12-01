using KanbanE.BL.Instanz;
using KanbanE.Web.Anmeldung;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace KanbanE.Web.Api;

internal static class Dokumenttransformer
{
    public const string Sitzung = "Sitzung";

    public static async Task Ergaenze(OpenApiDocument dokument, OpenApiDocumentTransformerContext kontext, CancellationToken ct)
    {
        dokument.Info.Title = "kanbanE API";
        dokument.Info.Version = Programmversion.Lies();
        dokument.Servers = null;
        dokument.Components ??= new OpenApiComponents();
        dokument.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        dokument.Components.SecuritySchemes[Sitzung] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = Sitzungscookie.Name,
            Description = "Sitzungscookie aus der Anmeldung oder der Ersteinrichtung."
        };
        dokument.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        var fehler = await kontext.GetOrCreateSchemaAsync(typeof(Fehlerantwort), cancellationToken: ct);
        fehler.Required = new HashSet<string> { "fehler" };
        fehler.AdditionalPropertiesAllowed = false;
        dokument.Components.Schemas[nameof(Fehlerantwort)] = fehler;
        var wartezeit = await kontext.GetOrCreateSchemaAsync(typeof(Wartezeitantwort), cancellationToken: ct);
        wartezeit.Required = new HashSet<string> { "fehler", "wartezeitSekunden" };
        dokument.Components.Schemas[nameof(Wartezeitantwort)] = wartezeit;
    }
}

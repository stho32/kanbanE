using KanbanE.BL.Instanz;
using KanbanE.Web.Anmeldung;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace KanbanE.Web.Api;

internal static class Dokumenttransformer
{
    public const string Sitzung = "Sitzung";
    public const string Key = "Key";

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
        dokument.Components.SecuritySchemes[Key] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "kbe_<43 Zeichen>",
            Description = "API-Key eines Benutzers. " + Ausweisangabe.Standard.Satz() + " Ein Weg mit Zugang „sitzung“ nimmt keinen Key an: "
                + Ausweisangabe.Standard.NurSitzung + "."
        };
        dokument.Info.Description = "Ausweis: " + Ausweisangabe.Standard.Satz() + " Flut: " + Ausweisangabe.Standard.Flut + ".";
        dokument.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        var fehler = await kontext.GetOrCreateSchemaAsync(typeof(Fehlerantwort), cancellationToken: ct);
        fehler.Required = new HashSet<string> { "fehler" };
        fehler.AdditionalPropertiesAllowed = false;
        dokument.Components.Schemas[nameof(Fehlerantwort)] = fehler;
        var eintragsfehler = await kontext.GetOrCreateSchemaAsync(typeof(Eintragsfehler), cancellationToken: ct);
        eintragsfehler.Required = new HashSet<string> { "fehler", "eintrag" };
        eintragsfehler.AdditionalPropertiesAllowed = false;
        dokument.Components.Schemas[nameof(Eintragsfehler)] = eintragsfehler;
        var wartezeit = await kontext.GetOrCreateSchemaAsync(typeof(Wartezeitantwort), cancellationToken: ct);
        wartezeit.Required = new HashSet<string> { "fehler", "wartezeitSekunden" };
        dokument.Components.Schemas[nameof(Wartezeitantwort)] = wartezeit;
    }
}

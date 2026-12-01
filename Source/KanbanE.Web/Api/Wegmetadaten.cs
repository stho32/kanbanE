using Microsoft.OpenApi;

namespace KanbanE.Web.Api;

internal static class Wegmetadaten
{
    public static void PruefeEindeutigeFehlerstatus(IEndpointRouteBuilder app)
    {
        var wege = app.DataSources.SelectMany(quelle => quelle.Endpoints).OfType<RouteEndpoint>();
        foreach (var weg in wege)
        {
            PruefeFehlerstatusDesWegs(weg);
        }
    }

    public static TBuilder Beschreibe<TBuilder>(this TBuilder weg, string zusammenfassung) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Wegmetadatum(zusammenfassung));

    public static TBuilder Abfrage<TBuilder>(this TBuilder weg, string name, string text) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Abfrageangabe(name, text, JsonSchemaType.String));

    public static TBuilder Abfragezahl<TBuilder>(this TBuilder weg, string name, string text) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Abfrageangabe(name, text, JsonSchemaType.Integer));

    public static TBuilder Fehler<TBuilder>(this TBuilder weg, int status, string codes) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Fehlerangabe(status, codes));

    // Accepts<T> greift auch ins Routing ein; bei falschem Medientyp soll der Handler selbst antworten.
    public static RouteHandlerBuilder BeschreibeKoerper<T>(this RouteHandlerBuilder weg) =>
        weg.WithMetadata(new Koerperangabe(typeof(T)));

    private static void PruefeFehlerstatusDesWegs(RouteEndpoint weg)
    {
        var statusAmWeg = new HashSet<int>();
        foreach (var fehler in weg.Metadata.GetOrderedMetadata<Fehlerangabe>())
        {
            var istNeu = statusAmWeg.Add(fehler.Status);
            if (!istNeu)
            {
                throw new InvalidOperationException($"{weg.DisplayName}: .Fehler({fehler.Status}, …) ist doppelt angegeben.");
            }
        }
    }
}

internal sealed record Wegmetadatum(string Zusammenfassung);

internal sealed record Abfrageangabe(string Name, string Text, JsonSchemaType Typ);

internal sealed record Fehlerangabe(int Status, string Codes);

internal sealed record Koerperangabe(Type Typ);

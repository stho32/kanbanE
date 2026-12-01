using Microsoft.OpenApi;

namespace KanbanE.Web.Api;

internal static class Wegmetadaten
{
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
}

internal sealed record Wegmetadatum(string Zusammenfassung);

internal sealed record Abfrageangabe(string Name, string Text, JsonSchemaType Typ);

internal sealed record Fehlerangabe(int Status, string Codes);

internal sealed record Koerperangabe(Type Typ);

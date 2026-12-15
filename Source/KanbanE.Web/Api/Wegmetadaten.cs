using System.Reflection;
using KanbanE.BL.Start;
using KanbanE.BL.Wege;
using KanbanE.Web.Anmeldung;
using Microsoft.OpenApi;

namespace KanbanE.Web.Api;

internal static class Wegmetadaten
{
    private const string Boardabfrage = "board";

    public static void PruefeEindeutigeFehlerstatus(IEndpointRouteBuilder app)
    {
        var wege = app.DataSources.SelectMany(quelle => quelle.Endpoints).OfType<RouteEndpoint>();
        foreach (var weg in wege)
        {
            PruefeFehlerstatusDesWegs(weg);
        }
    }

    // Ein getypter Parameter ließe das Framework mit 400 ohne Körper antworten (ADR-0073): der Start verweigert solche Wege.
    public static void PruefeHandlersignaturen(IEndpointRouteBuilder app)
    {
        var wege = app.DataSources.SelectMany(quelle => quelle.Endpoints).OfType<RouteEndpoint>();
        var signaturen = wege.Select(LiesSignatur).ToList();
        var verstoesse = Handlersignaturen.Verstoesse(signaturen, [typeof(HttpContext), typeof(string)]);
        var hatVerstoesse = verstoesse.Count > 0;
        if (hatVerstoesse)
        {
            throw new StartVerweigertException(Startcode.Unerwartet, string.Join(" ", verstoesse));
        }
    }

    // ADR-0088, ADR-0089: jeder Weg, auch jeder lesende, nennt genau eine Wirkung; ein Weg ohne sie lässt das Programm nicht starten.
    public static void PruefeWirkungen(IEndpointRouteBuilder app)
    {
        var wege = app.DataSources.SelectMany(quelle => quelle.Endpoints).OfType<RouteEndpoint>();
        var wirkungswege = wege.Select(LiesWirkungsweg).ToList();
        var verstoesse = Wirkungspruefung.Verstoesse(wirkungswege);
        var hatVerstoesse = verstoesse.Count > 0;
        if (hatVerstoesse)
        {
            throw new StartVerweigertException(Startcode.Unerwartet, string.Join(" ", verstoesse));
        }
    }

    public static TBuilder Beschreibe<TBuilder>(this TBuilder weg, string zusammenfassung) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Wegmetadatum(zusammenfassung));

    public static TBuilder Abfrage<TBuilder>(this TBuilder weg, string name, string text) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Abfrageangabe(name, text, JsonSchemaType.String));

    public static TBuilder Abfragezahl<TBuilder>(this TBuilder weg, string name, string text) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Abfrageangabe(name, text, JsonSchemaType.Integer));

    // Ein Kopf, den genau dieser Weg liest (zusätzlich zum Wer-Kopf der Key-Wege): erscheint als Kopfparameter im OpenAPI-Dokument.
    public static TBuilder Kopf<TBuilder>(this TBuilder weg, string name, string text, bool erforderlich) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Kopfangabe(name, text, erforderlich));

    public static TBuilder Fehler<TBuilder>(this TBuilder weg, int status, string codes) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Fehlerangabe(status, codes));

    // Ein Status, an dem Fehler eines Eintrags (die Antwort trägt `fehler` und `eintrag`, Schema Eintragsfehler) und gegebenenfalls Fehler des ganzen Aufrufs liegen.
    public static TBuilder FehlerMitEintrag<TBuilder>(this TBuilder weg, int status, string eintragCodes, string ohneEintragCodes = "") where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Fehlerangabe(status, ohneEintragCodes, eintragCodes));

    // Accepts<T> greift auch ins Routing ein; bei falschem Medientyp soll der Handler selbst antworten.
    public static RouteHandlerBuilder BeschreibeKoerper<T>(this RouteHandlerBuilder weg) =>
        weg.WithMetadata(new Koerperangabe(typeof(T)));

    private static Wirkungsweg LiesWirkungsweg(RouteEndpoint weg)
    {
        var methoden = weg.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.ToList() ?? [];
        var muster = weg.RoutePattern.RawText ?? weg.DisplayName ?? "";
        var angaben = weg.Metadata.GetOrderedMetadata<Wegwirkung>().ToList();
        var ausnahme = weg.Metadata.GetMetadata<Wirkungsausnahmeangabe>()?.Ausnahme ?? Wirkungsausnahme.Keine;
        var istAnonym = Anonymitaet.Des(weg) != Anonymitaet.Keine;
        var traegtBoardabfrage = weg.Metadata.GetOrderedMetadata<Abfrageangabe>().Any(abfrage => abfrage.Name == Boardabfrage);
        return new Wirkungsweg(methoden, muster, angaben, ausnahme, istAnonym, Keyfreigabe.GiltFuer(weg), traegtBoardabfrage);
    }

    private static Wegsignatur LiesSignatur(RouteEndpoint weg)
    {
        var methoden = weg.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods;
        var methode = "*";
        var hatMethoden = methoden is { Count: > 0 };
        if (hatMethoden)
        {
            methode = string.Join("|", methoden!);
        }

        var muster = weg.RoutePattern.RawText;
        if (muster is null)
        {
            muster = weg.DisplayName;
        }

        var handler = weg.Metadata.GetMetadata<MethodInfo>();
        if (handler is null)
        {
            return Wegsignatur.Unlesbar(methode, muster!);
        }

        var parameter = handler.GetParameters().Select(LiesParameter).ToList();
        return new Wegsignatur(methode, muster!, parameter, true);
    }

    private static Handlerparameter LiesParameter(ParameterInfo parameter)
    {
        var bindungsangaben = parameter.GetCustomAttributes().Where(IstFrameworkBindung);
        var hatBindungsangabe = bindungsangaben.Any();
        return new Handlerparameter(parameter.Name!, parameter.ParameterType, hatBindungsangabe);
    }

    private static bool IstFrameworkBindung(Attribute angabe) =>
        angabe.GetType().Namespace?.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) == true;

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

internal sealed record Kopfangabe(string Name, string Text, bool Erforderlich);

internal sealed record Fehlerangabe(int Status, string Codes, string EintragCodes = "")
{
    public bool TraegtEintragsfehler => EintragCodes.Length > 0;

    public string AlleCodes => TraegtEintragsfehler && Codes.Length > 0 ? $"{Codes} | {EintragCodes}" : $"{Codes}{EintragCodes}";
}

internal sealed record Koerperangabe(Type Typ);

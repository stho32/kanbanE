using System.Globalization;
using System.Text.Json.Nodes;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Flut;
using KanbanE.BL.Wege;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Einrichtung;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace KanbanE.Web.Api;

internal static class Wegtransformer
{
    public const string Anonymitaetsfeld = "x-anonym";
    public const string Zugangsfeld = "x-zugangsgrenze";
    public const string Wirkungsfeld = "x-wirkung";
    public const string Mindeststufenfeld = "x-mindeststufe";
    public const string Nachtragsstufenfeld = "x-nachtragsstufe";
    private const string Json = "application/json";

    public static async Task Ergaenze(OpenApiOperation operation, OpenApiOperationTransformerContext kontext, CancellationToken ct)
    {
        var metadaten = kontext.Description.ActionDescriptor.EndpointMetadata;
        var anonymitaet = metadaten.OfType<Anonymitaet>().LastOrDefault() ?? Anonymitaet.Keine;
        operation.Summary = metadaten.OfType<Wegmetadatum>().LastOrDefault()?.Zusammenfassung;
        var dokument = kontext.Document ?? throw new InvalidOperationException("Das OpenAPI-Dokument fehlt im Wegtransformer.");
        var zugangsgrenze = Zugangsgrenze.Von(metadaten);
        ErgaenzeZugang(operation, dokument, anonymitaet, zugangsgrenze);
        ErgaenzeWirkung(operation, metadaten.OfType<Wegwirkung>().LastOrDefault());
        ErgaenzeAbfragen(operation, metadaten.OfType<Abfrageangabe>());
        ErgaenzeWerkopf(operation, zugangsgrenze);
        ErgaenzeKoepfe(operation, metadaten.OfType<Kopfangabe>());
        var koerper = metadaten.OfType<Koerperangabe>().LastOrDefault();
        if (koerper is not null)
        {
            var schema = await kontext.GetOrCreateSchemaAsync(koerper.Typ, cancellationToken: ct);
            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Content = new Dictionary<string, OpenApiMediaType> { [Json] = new() { Schema = schema } }
            };
        }

        ErgaenzeAbweisungen(operation, dokument, kontext.Description.HttpMethod ?? "", "/" + kontext.Description.RelativePath,
            anonymitaet, zugangsgrenze, metadaten.OfType<Fehlerangabe>(), Passwortpflicht.GiltFuer(metadaten), koerper is not null,
            zugangsgrenze == Zugangsgrenze.AuchKey && metadaten.OfType<Wegwirkung>().LastOrDefault() is { IstEinstellung: true });
        Statustexte.ErsetzeStandardtexte(operation.Responses ?? []);
    }

    private static void ErgaenzeZugang(OpenApiOperation operation, OpenApiDocument dokument, Anonymitaet anonymitaet, string zugangsgrenze)
    {
        operation.Extensions ??= new Dictionary<string, IOpenApiExtension>();
        operation.Extensions[Anonymitaetsfeld] = new JsonNodeExtension(JsonValue.Create(anonymitaet.Art));
        operation.Extensions[Zugangsfeld] = new JsonNodeExtension(JsonValue.Create(zugangsgrenze));
        operation.Security = [];
        if (anonymitaet == Anonymitaet.Immer)
        {
            return;
        }

        if (anonymitaet == Anonymitaet.WaehrendDerEinrichtung)
        {
            operation.Security.Add(new OpenApiSecurityRequirement());
        }

        var nimmtKeyAn = zugangsgrenze == Zugangsgrenze.AuchKey;
        if (nimmtKeyAn)
        {
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(Dokumenttransformer.Key, dokument)] = []
            });
        }

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(Dokumenttransformer.Sitzung, dokument)] = []
        });
    }

    // Die Felder stehen nur, wo sie belegt sind: ein lesender Weg trägt keine Wirkung, nur Board und Aufgabe tragen Stufen.
    private static void ErgaenzeWirkung(OpenApiOperation operation, Wegwirkung? wirkung)
    {
        if (wirkung is null)
        {
            return;
        }

        operation.Extensions ??= new Dictionary<string, IOpenApiExtension>();
        operation.Extensions[Wirkungsfeld] = new JsonNodeExtension(JsonValue.Create(wirkung.ArtText));
        if (wirkung.MindeststufeText is { } mindeststufe)
        {
            operation.Extensions[Mindeststufenfeld] = new JsonNodeExtension(JsonValue.Create(mindeststufe));
        }

        if (wirkung.NachtragsstufeText is { } nachtragsstufe)
        {
            operation.Extensions[Nachtragsstufenfeld] = new JsonNodeExtension(JsonValue.Create(nachtragsstufe));
        }
    }

    private static void ErgaenzeWerkopf(OpenApiOperation operation, string zugangsgrenze)
    {
        var nimmtKeyAn = zugangsgrenze == Zugangsgrenze.AuchKey;
        if (!nimmtKeyAn)
        {
            return;
        }

        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = Werangabe.Standard.Kopf,
            In = ParameterLocation.Header,
            Required = false,
            Description = Werangabe.Standard.ParameterText(),
            Schema = new OpenApiSchema { Type = JsonSchemaType.String, Pattern = "^[a-z0-9]{1,8}$" }
        });
    }

    private static void ErgaenzeKoepfe(OpenApiOperation operation, IEnumerable<Kopfangabe> koepfe)
    {
        foreach (var kopf in koepfe)
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = kopf.Name,
                In = ParameterLocation.Header,
                Required = kopf.Erforderlich,
                Description = kopf.Text,
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }
    }

    private static void ErgaenzeAbfragen(OpenApiOperation operation, IEnumerable<Abfrageangabe> abfragen)
    {
        foreach (var abfrage in abfragen)
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = abfrage.Name,
                In = ParameterLocation.Query,
                Description = abfrage.Text,
                Schema = new OpenApiSchema { Type = abfrage.Typ }
            });
        }
    }

    private static void ErgaenzeAbweisungen(OpenApiOperation operation, OpenApiDocument dokument, string methode, string pfad,
        Anonymitaet anonymitaet, string zugangsgrenze, IEnumerable<Fehlerangabe> fehler, bool istFreiUnterPasswortpflicht, bool hatKoerper,
        bool sperrtAgenten)
    {
        var antworten = operation.Responses ??= new OpenApiResponses();
        foreach (var angabe in fehler)
        {
            SetzeFehler(antworten, dokument, angabe);
        }

        if (hatKoerper)
        {
            // Jeder Weg mit Körper liest ihn über dieselbe Tür: ein zu langsamer Körper ergibt überall 408, auch an einem neuen Weg (R00075).
            SetzeFehler(antworten, dokument, new(408, "anfrage.zu-langsam"));
        }

        if (anonymitaet != Anonymitaet.Immer)
        {
            SetzeFehler(antworten, dokument, new(401, "anmeldung.erforderlich"));
        }

        var verlangtSitzung = zugangsgrenze == Zugangsgrenze.Sitzung;
        if (verlangtSitzung)
        {
            SetzeFehler(antworten, dokument, new(403, "anmeldung.sitzung-erforderlich"));
        }

        if (sperrtAgenten)
        {
            // ADR-0101: ein Weg, der Einstellungen eines Boards ändert und einen Key annimmt, weist einen Agenten ab — der Host, vor Körper und Board-Sicht.
            SetzeFehler(antworten, dokument, new(403, Agentensperre.Fehlercode));
        }

        if (!Einrichtungssperre.IstFreigegeben(methode, pfad))
        {
            var gruende = Einrichtungssperre.InAblageschrittFreigegeben(methode, pfad)
                ? "einrichtung.offen" : "einrichtung.offen | einrichtung.ablage-fehlt";
            SetzeFehler(antworten, dokument, new(409, gruende), mitAllgemeinerFehlerform: true);
        }

        var nimmtKeyAn = zugangsgrenze == Zugangsgrenze.AuchKey;
        if (nimmtKeyAn)
        {
            SetzeFehler(antworten, dokument, new(400, Wercodes.Ungueltig));
            SetzeFehler(antworten, dokument, new(403, string.Join(" | ", Wercodes.Alle.Skip(1))));
            // Der Takt je Key gilt für jeden Weg mit Key (ADR-0115 Festlegung 5); an Wegen nur mit Sitzung steht er einmal im Block ausweis, nicht je Weg (Größenbudget).
            SetzeFehler(antworten, dokument, new(503, Flutgruende.ZuVieleAnfragen));
        }

        var istUnterPasswortpflichtGesperrt = anonymitaet != Anonymitaet.Immer && !istFreiUnterPasswortpflicht;
        if (istUnterPasswortpflichtGesperrt)
        {
            SetzeFehler(antworten, dokument, new(403, Passwortpflicht.Fehlercode));
        }

        var istLesend = HttpMethods.IsGet(methode) || HttpMethods.IsHead(methode) || HttpMethods.IsOptions(methode);
        if (!istLesend)
        {
            SetzeFehler(antworten, dokument, new(403, "herkunft.unzulaessig"));
        }
    }

    private static void SetzeFehler(OpenApiResponses antworten, OpenApiDocument dokument, Fehlerangabe fehler,
        bool mitAllgemeinerFehlerform = false)
    {
        var status = fehler.Status.ToString(CultureInfo.InvariantCulture);
        antworten.TryGetValue(status, out var bisher);
        var beschreibung = bisher?.Description;
        var codes = fehler.AlleCodes;
        if (!string.IsNullOrEmpty(beschreibung) && !Statustexte.IstStandardtext(fehler.Status, beschreibung))
        {
            codes = $"{beschreibung} | {codes}";
        }

        var schemaname = nameof(Fehlerantwort);
        if (fehler.Status == 429)
        {
            schemaname = nameof(Wartezeitantwort);
        }

        IOpenApiSchema schema = new OpenApiSchemaReference(schemaname, dokument);
        if (fehler.TraegtEintragsfehler)
        {
            IOpenApiSchema eintragsform = new OpenApiSchemaReference(nameof(Eintragsfehler), dokument);
            schema = fehler.Codes.Length > 0 ? new OpenApiSchema { OneOf = [schema, eintragsform] } : eintragsform;
        }

        var inhalt = new OpenApiMediaType { Schema = schema };
        if (bisher?.Content?.TryGetValue(Json, out var bestehenderInhalt) == true && bestehenderInhalt.Schema is { } vorhandenesSchema)
        {
            inhalt = bestehenderInhalt;
            var istAllgemeineFormNeu = mitAllgemeinerFehlerform && vorhandenesSchema is not OpenApiSchemaReference { Reference.Id: nameof(Fehlerantwort) };
            var istEintragsformImSpiel = fehler.TraegtEintragsfehler || Alternativen(vorhandenesSchema).Any(IstEintragsfehler);
            if (istAllgemeineFormNeu || istEintragsformImSpiel)
            {
                inhalt.Schema = Schemaverbund(vorhandenesSchema, schema);
            }
        }

        antworten[status] = new OpenApiResponse { Description = codes, Content = new Dictionary<string, OpenApiMediaType> { [Json] = inhalt } };
    }

    private static OpenApiSchemaReference? Verweis(IOpenApiSchema schema) => schema as OpenApiSchemaReference;

    private static IEnumerable<IOpenApiSchema> Alternativen(IOpenApiSchema schema) => schema.OneOf is { Count: > 0 } liste ? liste.SelectMany(Alternativen) : [schema];

    private static bool IstEintragsfehler(IOpenApiSchema schema) => Verweis(schema)?.Reference.Id == nameof(Eintragsfehler);

    // Teilen sich ein Fehler des Eintrags und einer des ganzen Aufrufs einen Status (403: recht.fehlt und herkunft.unzulaessig), nennt die Beschreibung beide Formen.
    private static IOpenApiSchema Schemaverbund(IOpenApiSchema bisher, IOpenApiSchema neu)
    {
        var alle = Alternativen(bisher).ToList();
        var kenntNeu = alle.Any(vorhanden => Verweis(vorhanden)?.Reference.Id == Verweis(neu)?.Reference.Id);
        if (!kenntNeu)
        {
            alle.Add(neu);
        }

        return alle.Count == 1 ? alle[0] : new OpenApiSchema { OneOf = alle };
    }
}

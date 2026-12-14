using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Nodes;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web;

internal sealed class ApiBeschreibung(IOpenApiDocumentProvider anbieter)
{
    public const string Seite = "/api";
    public const string Dokument = Seite + "/openapi.json";
    public const string Liste = Seite + "/endpunkte";
    private const string Dokumentname = "v1";
    private const string Json = "application/json";
    private const string Html = "text/html; charset=utf-8";
    private const string Seitenrichtlinie =
        "default-src 'none'; style-src 'self'; font-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
    private readonly SemaphoreSlim _bauwache = new(1);
    private volatile Beschreibungssichten? _sichten;

    public static void Registriere(IServiceCollection dienste) =>
        dienste.AddOpenApi(Dokumentname, optionen =>
        {
            optionen.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
            optionen.ShouldInclude = beschreibung => beschreibung.RelativePath is { } pfad
                && (pfad == "api" || pfad.StartsWith("api/", StringComparison.Ordinal));
            optionen.CreateSchemaReferenceId = Schemanamen.Vergebe;
            optionen.AddOperationTransformer(Wegtransformer.Ergaenze);
            optionen.AddOperationTransformer(Endpunktantwortschema.Ergaenze);
            optionen.AddDocumentTransformer(Dokumenttransformer.Ergaenze);
        });

    public static void Bilde(IEndpointRouteBuilder app)
    {
        var anbieter = app.ServiceProvider.GetRequiredKeyedService<IOpenApiDocumentProvider>(Dokumentname);
        var beschreibung = new ApiBeschreibung(anbieter);
        Func<HttpContext, Task<IResult>> dokument = beschreibung.LiefereDokumentAsync;
        Func<HttpContext, Task<IResult>> liste = beschreibung.LiefereListeAsync;
        Func<HttpContext, Task<IResult>> seite = beschreibung.LiefereSeiteAsync;
        app.MapGet(Dokument, dokument).Wirkung(Wirkungen.Anonym).Anonym()
            .Beschreibe("Liefert die vollständige API-Beschreibung als OpenAPI 3.1.").Produces<JsonObject>();
        app.MapGet(Liste, liste).Wirkung(Wirkungen.Anonym).Anonym()
            .Beschreibe("Listet die Wege der Instanz knapp nach Pfad und Methode; mit weg die Einzelheiten eines Pfads, mit format=voll die Liste mit Zusammenfassungen.")
            .Abfrage("weg", "Ein Pfad wie in der Liste (mit {…}, roh oder kodiert, höchstens 256 Zeichen): liefert Zusammenfassung, Fehlercodes, Körperschema und Abfragen je Methode. Nicht zusammen mit format.")
            .Abfrage("format", "kurz (Vorgabe: Methode, Pfad und Zugang je Weg) oder voll (zusätzlich die Zusammenfassung je Weg). Nicht zusammen mit weg.")
            .Produces<Kurzwegliste>().Produces<Wegliste>().Produces<Einzelheitenantwort>()
            .Fehler(400, Endpunktfehler.Ungueltig).Fehler(404, Endpunktfehler.Unbekannt);
        app.MapGet(Seite, seite).Wirkung(Wirkungen.Anonym).Anonym()
            .Beschreibe("Zeigt die API-Beschreibung als lesbare HTML-Seite.").Produces<string>(contentType: "text/html");
    }

    private async Task<IResult> LiefereDokumentAsync(HttpContext kontext)
    {
        var sichten = await HoleOderBaueAsync(kontext.RequestAborted);
        VerbieteTypraten(kontext);
        return Results.Bytes(sichten.Dokument, Json);
    }

    private async Task<IResult> LiefereListeAsync(HttpContext kontext)
    {
        var wahl = Endpunktwahl.Aus(kontext.Request.Query);
        VerbieteTypraten(kontext);
        var istUngueltig = wahl is Endpunktwahl.Ungueltig;
        if (istUngueltig)
        {
            return Results.Json(Abweisung.Merke(kontext, Endpunktfehler.Ungueltig), statusCode: StatusCodes.Status400BadRequest);
        }

        var sichten = await HoleOderBaueAsync(kontext.RequestAborted);
        return wahl switch
        {
            Endpunktwahl.Kurzform => Results.Bytes(sichten.Kurzform, Json),
            Endpunktwahl.Vollform => Results.Bytes(sichten.Vollform, Json),
            Endpunktwahl.Einzelheiten einzelheiten => LiefereEinzelheiten(kontext, sichten, einzelheiten.Pfad),
            _ => throw new InvalidOperationException("Unbekannte Wahl der Endpunkteliste.")
        };
    }

    private static IResult LiefereEinzelheiten(HttpContext kontext, Beschreibungssichten sichten, string pfad)
    {
        var kenntDenPfad = sichten.Einzelheiten.TryGetValue(pfad, out var bytes);
        if (!kenntDenPfad)
        {
            return Results.Json(Abweisung.Merke(kontext, Endpunktfehler.Unbekannt), statusCode: StatusCodes.Status404NotFound);
        }

        return Results.Bytes(bytes!, Json);
    }

    private static void VerbieteTypraten(HttpContext kontext) => kontext.Response.Headers.XContentTypeOptions = "nosniff";

    private async Task<IResult> LiefereSeiteAsync(HttpContext kontext)
    {
        var sichten = await HoleOderBaueAsync(kontext.RequestAborted);
        VerbieteTypraten(kontext);
        kontext.Response.Headers.ContentSecurityPolicy = Seitenrichtlinie;
        return Results.Bytes(sichten.Seite, Html);
    }

    private async Task<Beschreibungssichten> HoleOderBaueAsync(CancellationToken ct)
    {
        var vorhanden = _sichten;
        if (vorhanden is not null)
        {
            return vorhanden;
        }

        await _bauwache.WaitAsync(ct);
        try
        {
            vorhanden = _sichten;
            if (vorhanden is not null)
            {
                return vorhanden;
            }

            // Ein Abbruch des ersten Clients soll den instanzweiten Bau nicht abbrechen.
            var gebaut = await BaueSichtenAsync();
            _sichten = gebaut;
            return gebaut;
        }
        finally
        {
            _bauwache.Release();
        }
    }

    private async Task<Beschreibungssichten> BaueSichtenAsync()
    {
        var dokument = await anbieter.GetOpenApiDocumentAsync(CancellationToken.None);
        using var strom = new MemoryStream();
        await dokument.SerializeAsJsonAsync(strom, OpenApiSpecVersion.OpenApi3_1, CancellationToken.None);
        strom.Position = 0;
        using var json = await JsonDocument.ParseAsync(strom, cancellationToken: CancellationToken.None);
        var kompaktesDokument = JsonSerializer.SerializeToUtf8Bytes(json.RootElement);
        var wege = Wegliste.Aus(json.RootElement);
        var sichten = new Beschreibungssichten(kompaktesDokument, wege.AlsKurzform(), wege.AlsVollform(), Wegeinzelheiten.Aus(json.RootElement),
            Beschreibungsseite.Rendere(json.RootElement));
        Log.Information("api.beschreibung-gebaut anzahl={Anzahl}", wege.Endpunkte.Count);
        return sichten;
    }

    private sealed class Beschreibungssichten(byte[] dokument, byte[] kurzform, byte[] vollform, FrozenDictionary<string, byte[]> einzelheiten, byte[] seite)
    {
        public byte[] Dokument { get; } = dokument;
        public byte[] Kurzform { get; } = kurzform;
        public byte[] Vollform { get; } = vollform;
        public FrozenDictionary<string, byte[]> Einzelheiten { get; } = einzelheiten;
        public byte[] Seite { get; } = seite;
    }
}

using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using Microsoft.Net.Http.Headers;
using Serilog;

namespace KanbanE.Web.Einrichtung;

internal static class Einrichtungsendpunkt
{
    public const string Pfad = "/api/einrichtung/superadmin";
    private const string Json = "application/json";
    private const string Utf8 = "utf-8";

    public static void Bilde(IEndpointRouteBuilder app, BL.Benutzer.Einrichtung einrichtung)
    {
        app.MapPost(Pfad, async (HttpContext kontext) =>
        {
            var istJson = IstJson(kontext.Request.ContentType);
            if (!istJson)
            {
                Log.Information("einrichtung.abgewiesen grund={Grund}", "kein-json");
                return Results.Json(new Fehlerantwort("anfrage.kein-json"), statusCode: StatusCodes.Status415UnsupportedMediaType);
            }

            var passwort = await LiesPasswortAsync(kontext.Request, kontext.RequestAborted);
            if (passwort is null)
            {
                Log.Information("einrichtung.abgewiesen grund={Grund}", "anfrage-ungueltig");
                return Results.BadRequest(new Fehlerantwort("anfrage.ungueltig"));
            }

            var ergebnis = await einrichtung.SuperadminFestlegenAsync(passwort, kontext.RequestAborted);
            return Beantworte(kontext.Response, ergebnis);
        });
    }

    private static bool IstJson(string? inhaltstyp)
    {
        var istLesbar = MediaTypeHeaderValue.TryParse(inhaltstyp, out var typ);
        if (!istLesbar || typ is null)
        {
            return false;
        }

        var istJsonTyp = string.Equals(typ.MediaType.Value, Json, StringComparison.OrdinalIgnoreCase);
        var zeichensatz = typ.Charset.Value;
        var istUtf8OderOhneZeichensatz = zeichensatz is null || string.Equals(zeichensatz, Utf8, StringComparison.OrdinalIgnoreCase);
        return istJsonTyp && istUtf8OderOhneZeichensatz;
    }

    private static async Task<string?> LiesPasswortAsync(HttpRequest anfrage, CancellationToken ct)
    {
        try
        {
            using var dokument = await JsonDocument.ParseAsync(anfrage.Body, cancellationToken: ct);
            var istObjekt = dokument.RootElement.ValueKind == JsonValueKind.Object;
            if (!istObjekt)
            {
                return null;
            }

            var hatPasswortAlsText = dokument.RootElement.TryGetProperty("passwort", out var passwort) && passwort.ValueKind == JsonValueKind.String;
            if (!hatPasswortAlsText)
            {
                return null;
            }

            return passwort.GetString();
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IResult Beantworte(HttpResponse antwort, Einrichtungsergebnis ergebnis)
    {
        switch (ergebnis.Ausgang)
        {
            case Einrichtungsausgang.Festgelegt:
                Sitzungscookie.Setze(antwort, ergebnis.Sitzung!);
                Log.Information("einrichtung.festgelegt anmeldename={Anmeldename}", Superadmin.Anmeldename);
                return Results.Ok(new Werantwort(Superadmin.Anmeldename));
            case Einrichtungsausgang.Abgeschlossen:
                Log.Information("einrichtung.abgewiesen grund={Grund}", "abgeschlossen");
                return Results.Conflict(new Fehlerantwort("einrichtung.abgeschlossen"));
            case Einrichtungsausgang.PasswortZuKurz:
                Log.Information("einrichtung.abgewiesen grund={Grund}", "passwort-zu-kurz");
                return Results.BadRequest(new Fehlerantwort("passwort.zu-kurz"));
            case Einrichtungsausgang.PasswortZuLang:
                Log.Information("einrichtung.abgewiesen grund={Grund}", "passwort-zu-lang");
                return Results.BadRequest(new Fehlerantwort("passwort.zu-lang"));
            default:
                throw new InvalidOperationException($"Unbekannter Ausgang der Einrichtung: {ergebnis.Ausgang}.");
        }
    }
}

using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;
using Serilog;

namespace KanbanE.Web.Einrichtung;

internal static class Einrichtungsendpunkt
{
    public const string Pfad = "/api/einrichtung/superadmin";
    private const string Json = "application/json";
    private const string Utf8 = "utf-8";
    private const int HoechstgroesseInByte = 16 * 1024;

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

            var istZuGross = BegrenzeInhalt(kontext.Request);
            var inhalt = istZuGross ? null : await LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
            if (inhalt is null)
            {
                Log.Information("einrichtung.abgewiesen grund={Grund}", "inhalt-zu-gross");
                return Results.Json(new Fehlerantwort("anfrage.zu-gross"), statusCode: StatusCodes.Status413PayloadTooLarge);
            }

            var zustand = await einrichtung.ZustandAsync(kontext.RequestAborted);
            if (zustand == Einrichtungszustand.Abgeschlossen)
            {
                return Beantworte(kontext.Response, new Einrichtungsergebnis(Einrichtungsausgang.Abgeschlossen, null));
            }

            var passwort = LiesPasswort(inhalt);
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
        var zeichensatz = typ.Charset.Value?.Trim('"');
        var istUtf8OderOhneZeichensatz = zeichensatz is null || string.Equals(zeichensatz, Utf8, StringComparison.OrdinalIgnoreCase);
        return istJsonTyp && istUtf8OderOhneZeichensatz;
    }

    private static bool BegrenzeInhalt(HttpRequest anfrage)
    {
        var grenze = anfrage.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (grenze is { IsReadOnly: false })
        {
            grenze.MaxRequestBodySize = HoechstgroesseInByte;
        }

        return anfrage.ContentLength > HoechstgroesseInByte;
    }

    private static async Task<byte[]?> LiesBegrenztAsync(HttpRequest anfrage, CancellationToken ct)
    {
        try
        {
            using var puffer = new MemoryStream();
            await anfrage.Body.CopyToAsync(puffer, ct);
            return puffer.ToArray();
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return null;
        }
    }

    private static string? LiesPasswort(byte[] inhalt)
    {
        try
        {
            using var dokument = JsonDocument.Parse(inhalt);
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
        catch (InvalidOperationException)
        {
            // GetString: ein einzelnes Surrogat ("\ud83d") ist kein gültiger Text.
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

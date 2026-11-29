using System.Globalization;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.Web.Protokoll;

namespace KanbanE.Web.Anmeldung;

// Die Antworten der Fehlversuchsbremse für jeden Weg, der ein Passwort prüft: derselbe Bau, nur der Grund unterscheidet sich.
internal static class Bremsantwort
{
    public static IResult Warten(HttpResponse antwort, TimeSpan rest, string grund)
    {
        var sekunden = Wartezeit.GanzeSekunden(rest);
        antwort.Headers.CacheControl = "no-store";
        antwort.Headers.RetryAfter = sekunden.ToString(CultureInfo.InvariantCulture);
        var gemerkt = Abweisung.Merke(antwort.HttpContext, grund);
        return Results.Json(new Wartezeitantwort(gemerkt.Fehler, sekunden), statusCode: StatusCodes.Status429TooManyRequests);
    }

    public static IResult Ueberlastet(HttpResponse antwort, string grund)
    {
        antwort.Headers.CacheControl = "no-store";
        antwort.Headers.RetryAfter = "1";
        return Results.Json(Abweisung.Merke(antwort.HttpContext, grund), statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}

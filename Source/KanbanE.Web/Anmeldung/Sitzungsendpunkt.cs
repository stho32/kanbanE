using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Anmeldung;

internal static class Sitzungsendpunkt
{
    private const string Pfad = "/api/sitzung";

    public static void Bilde(IEndpointRouteBuilder app, BL.Benutzer.Anmelden.Anmeldung anmeldung, Sitzung sitzung)
    {
        Func<HttpContext, Task<IResult>> anmelden = async kontext =>
        {
            var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
            if (!istJson)
            {
                Log.Information("anmeldung.abgewiesen grund={Grund}", "kein-json");
                return Results.Json(Abweisung.Merke(kontext, "anfrage.kein-json"), statusCode: StatusCodes.Status415UnsupportedMediaType);
            }

            var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
            if (inhalt is null)
            {
                Log.Warning("anmeldung.abgewiesen grund={Grund}", "inhalt-zu-gross");
                return Results.Json(Abweisung.Merke(kontext, "anfrage.zu-gross"), statusCode: StatusCodes.Status413PayloadTooLarge);
            }

            var zugangsdaten = LiesZugangsdaten(inhalt);
            if (zugangsdaten is null)
            {
                Log.Information("anmeldung.abgewiesen grund={Grund}", "anfrage-ungueltig");
                return Results.BadRequest(Abweisung.Merke(kontext, "anfrage.ungueltig"));
            }

            var alterWert = Sitzungscookie.Lies(kontext.Request);
            var ergebnis = await anmeldung.AnmeldenAsync(zugangsdaten.Anmeldename, zugangsdaten.Passwort, alterWert, kontext.RequestAborted);
            return Beantworte(kontext.Response, ergebnis);
        };
        app.MapPost(Pfad, anmelden).Wirkung(Wirkungen.Anonym).Anonym()
            .Beschreibe("Meldet den Benutzer mit Passwort an und setzt sein Sitzungscookie.")
            .BeschreibeKoerper<Zugangsdaten>().Produces<Anmeldeantwort>()
            .Fehler(400, "anfrage.ungueltig").Fehler(401, "anmeldung.fehlgeschlagen")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json")
            .Fehler(429, "anmeldung.warten").Fehler(503, "anmeldung.ueberlastet");

        app.MapDelete(Pfad, async (HttpContext kontext) =>
        {
            var warBeendet = await sitzung.BeendenAsync(Sitzungscookie.Lies(kontext.Request), kontext.RequestAborted);
            Sitzungscookie.LasseAblaufen(kontext.Response);
            Log.Information("anmeldung.abgemeldet sitzung={Sitzung}", BeschreibeAbmeldung(warBeendet));
            return Results.NoContent();
        }).Wirkung(Wirkungen.Anonym).Anonym().WithMetadata(new PruefeAutorisierungAuchAnonym())
            .Beschreibe("Beendet die Sitzung und lässt das Sitzungscookie ablaufen.").Produces(204)
            .Fehler(401, "anmeldung.erforderlich").Fehler(403, "anmeldung.sitzung-erforderlich");
    }

    private static string BeschreibeAbmeldung(bool warBeendet)
    {
        if (warBeendet)
        {
            return "beendet";
        }

        return "keine";
    }

    private static Zugangsdaten? LiesZugangsdaten(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var anmeldename = Jsonanfrage.Textfeld(dokument, "anmeldename");
        var passwort = Jsonanfrage.Textfeld(dokument, "passwort");
        if (anmeldename is null || passwort is null)
        {
            return null;
        }

        return new Zugangsdaten(anmeldename, passwort);
    }

    private static IResult Beantworte(HttpResponse antwort, Anmeldeergebnis ergebnis)
    {
        return ergebnis.Ausgang switch
        {
            Anmeldeausgang.Angemeldet => BeantworteAngemeldet(antwort, ergebnis),
            Anmeldeausgang.Gesperrt => BeantworteGesperrt(antwort, ergebnis.Wartezeit!.Value),
            Anmeldeausgang.Ueberlastet => BeantworteUeberlastet(antwort),
            _ => BeantworteFehlgeschlagen(antwort, ergebnis.Begonnen)
        };
    }

    private static IResult BeantworteAngemeldet(HttpResponse antwort, Anmeldeergebnis ergebnis)
    {
        Sitzungscookie.Setze(antwort, ergebnis.Sitzung!);
        Log.Information("anmeldung.angemeldet anmeldename={Anmeldename}", ergebnis.Anmeldename);
        return Results.Ok(new Anmeldeantwort(ergebnis.Anmeldename));
    }

    private static IResult BeantworteFehlgeschlagen(HttpResponse antwort, BegonneneWartezeit? begonnen)
    {
        Log.Information("anmeldung.fehlgeschlagen");
        if (begonnen is not null)
        {
            Log.Information("anmeldung.gesperrt fehlversuche={Fehlversuche} wartezeitSekunden={WartezeitSekunden}",
                begonnen.Fehlversuche, Wartezeit.GanzeSekunden(begonnen.Wartezeit));
        }

        return Results.Json(Abweisung.Merke(antwort.HttpContext, "anmeldung.fehlgeschlagen"), statusCode: StatusCodes.Status401Unauthorized);
    }

    private static IResult BeantworteGesperrt(HttpResponse antwort, TimeSpan rest)
    {
        Log.Information("anmeldung.abgewiesen grund={Grund}", "anmeldung.warten");
        return Bremsantwort.Warten(antwort, rest, "anmeldung.warten");
    }

    private static IResult BeantworteUeberlastet(HttpResponse antwort)
    {
        Log.Warning("anmeldung.abgewiesen grund={Grund}", "anmeldung.ueberlastet");
        return Bremsantwort.Ueberlastet(antwort, "anmeldung.ueberlastet");
    }

    private sealed record Zugangsdaten([property: JsonRequired] string Anmeldename, [property: JsonRequired] string Passwort);
}

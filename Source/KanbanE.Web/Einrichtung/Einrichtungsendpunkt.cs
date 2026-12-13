using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Einrichtung;

internal static class Einrichtungsendpunkt
{
    public const string Pfad = "/api/einrichtung/superadmin";

    public static void Bilde(IEndpointRouteBuilder app, BL.Benutzer.Einrichtung einrichtung)
    {
        Func<HttpContext, Task<IResult>> handler = async kontext =>
        {
            var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
            if (!istJson)
            {
                Log.Information("einrichtung.abgewiesen grund={Grund}", "kein-json");
                return Results.Json(Abweisung.Merke(kontext, "anfrage.kein-json"), statusCode: StatusCodes.Status415UnsupportedMediaType);
            }

            var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
            if (inhalt is null)
            {
                Log.Warning("einrichtung.abgewiesen grund={Grund}", "inhalt-zu-gross");
                return Results.Json(Abweisung.Merke(kontext, "anfrage.zu-gross"), statusCode: StatusCodes.Status413PayloadTooLarge);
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
                return Results.BadRequest(Abweisung.Merke(kontext, "anfrage.ungueltig"));
            }

            var ergebnis = await einrichtung.SuperadminFestlegenAsync(passwort, kontext.RequestAborted);
            return Beantworte(kontext.Response, ergebnis);
        };
        app.MapPost(Pfad, handler).Wirkung(Wirkungen.Anonym).AnonymWaehrendDerEinrichtung()
            .Beschreibe("Legt bei offener Einrichtung den Superadmin fest und setzt sein Sitzungscookie.")
            .BeschreibeKoerper<Einrichtungseingabe>().Produces<Anmeldeantwort>()
            .Fehler(400, "anfrage.ungueltig | passwort.zu-kurz | passwort.zu-lang")
            .Fehler(409, "einrichtung.abgeschlossen")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static string? LiesPasswort(byte[] inhalt)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        return Jsonanfrage.Textfeld(dokument, "passwort");
    }

    private sealed record Einrichtungseingabe([property: JsonRequired] string Passwort);

    private static IResult Beantworte(HttpResponse antwort, Einrichtungsergebnis ergebnis)
    {
        switch (ergebnis.Ausgang)
        {
            case Einrichtungsausgang.Festgelegt:
                Sitzungscookie.Setze(antwort, ergebnis.Sitzung!);
                Log.Information("einrichtung.festgelegt anmeldename={Anmeldename}", Superadmin.Anmeldename);
                return Results.Ok(new Anmeldeantwort(Superadmin.Anmeldename));
            case Einrichtungsausgang.Abgeschlossen:
                Log.Information("einrichtung.abgewiesen grund={Grund}", "abgeschlossen");
                return Results.Conflict(Abweisung.Merke(antwort.HttpContext, "einrichtung.abgeschlossen"));
            case Einrichtungsausgang.PasswortZuKurz:
                Log.Information("einrichtung.abgewiesen grund={Grund}", "passwort-zu-kurz");
                return Results.BadRequest(Abweisung.Merke(antwort.HttpContext, "passwort.zu-kurz"));
            case Einrichtungsausgang.PasswortZuLang:
                Log.Information("einrichtung.abgewiesen grund={Grund}", "passwort-zu-lang");
                return Results.BadRequest(Abweisung.Merke(antwort.HttpContext, "passwort.zu-lang"));
            default:
                throw new InvalidOperationException($"Unbekannter Ausgang der Einrichtung: {ergebnis.Ausgang}.");
        }
    }
}

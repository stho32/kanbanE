using KanbanE.BL.Ablage;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Ablage;

internal static class Ablageverwaltungsendpunkt
{
    internal const string Pfad = "/api/ablage";

    internal static void Bilde(IEndpointRouteBuilder app, Ablageordner ablage)
    {
        Func<HttpContext, Task<IResult>> lesen = kontext => LiesAsync(kontext, ablage);
        app.MapGet(Pfad, lesen).NurVonEigenerHerkunft()
            .Beschreibe("Nennt den aktuellen Ablageordner mit Zustand, Festlegung und früheren Ordnern. Nur der Superadmin mit Sitzung.")
            .Produces<Ablageantwort>()
            .Fehler(403, "recht.fehlt | herkunft.unzulaessig")
            .Fehler(409, "einrichtung.ablage-fehlt");
    }

    internal static void ProtokolliereAbweisung(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            await weiter(kontext);
            var istAblageweg = kontext.Request.Path.Equals(Pfad, StringComparison.OrdinalIgnoreCase);
            if (istAblageweg && Abweisung.GrundVon(kontext) is { } grund)
            {
                Log.Information("ablage.abgewiesen methode={Methode} grund={Grund}", kontext.Request.Method, grund.Replace('.', '-'));
            }
        });
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, Ablageordner ablage)
    {
        var abfrage = await ablage.LiesAuskunftAsync(Anmeldepflicht.BenutzerAus(kontext), kontext.RequestAborted);
        return abfrage.Ausgang switch
        {
            Ablageabfrageausgang.Gelesen => Results.Ok(Ablageantwort.Aus(abfrage.Auskunft!)),
            Ablageabfrageausgang.RechtFehlt => Fehler(kontext, "recht.fehlt", 403),
            Ablageabfrageausgang.NichtFestgelegt => Fehler(kontext, "einrichtung.ablage-fehlt", 409),
            _ => throw new ArgumentOutOfRangeException(nameof(kontext))
        };
    }

    private static IResult Fehler(HttpContext kontext, string code, int status) =>
        Results.Json(Abweisung.Merke(kontext, code), statusCode: status);
}

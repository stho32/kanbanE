using System.Text.Json.Serialization;
using KanbanE.BL.Ablage;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Einrichtung;

internal static class Ablageendpunkt
{
    internal const string Pfad = "/api/einrichtung/ablage";

    internal static void Bilde(IEndpointRouteBuilder app, Ablageordner ablage)
    {
        Func<HttpContext, Task<IResult>> handler = kontext => FestlegenAsync(kontext, ablage);
        app.MapPost(Pfad, handler)
            .Beschreibe("Legt einmalig den geprüften Ablageordner fest. Nur der Superadmin mit Sitzung darf ihn wählen.")
            .BeschreibeKoerper<Ablageeingabe>().Produces<Ablageantwort>()
            .Fehler(400, "anfrage.ungueltig | ablage.pfad-ungueltig | ablage.nicht-erlaubt | ablage.nicht-vorhanden | ablage.kein-ordner | ablage.nicht-schreibbar")
            .Fehler(403, "recht.fehlt | herkunft.unzulaessig")
            .Fehler(409, "einrichtung.offen | ablage.bereits-festgelegt")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    internal static void ProtokolliereAbweisung(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            await weiter(kontext);
            var istAblage = HttpMethods.IsPost(kontext.Request.Method) && kontext.Request.Path.Equals(Pfad, StringComparison.OrdinalIgnoreCase);
            if (istAblage && Abweisung.GrundVon(kontext) is { } grund)
            {
                var protokollgrund = grund == "anfrage.ungueltig" ? "ablage-pfad-ungueltig" : grund.Replace('.', '-');
                Log.Information("einrichtung.abgewiesen grund={Grund}", protokollgrund);
            }
        });
    }

    private static async Task<IResult> FestlegenAsync(HttpContext kontext, Ablageordner ablage)
    {
        if (!Jsonanfrage.IstJson(kontext.Request.ContentType))
        {
            return Fehler(kontext, "anfrage.kein-json", 415);
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Fehler(kontext, "anfrage.zu-gross", 413);
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        var pfad = dokument is null ? null : Jsonanfrage.Textfeld(dokument, "pfad");
        if (pfad is null)
        {
            return Fehler(kontext, "anfrage.ungueltig", 400);
        }

        var ergebnis = await ablage.FestlegenAsync(Anmeldepflicht.BenutzerAus(kontext), pfad, kontext.RequestAborted);
        return Beantworte(kontext, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, Ablagefestlegung ergebnis)
    {
        if (ergebnis.Pfad is { } pfad)
        {
            Log.Information("einrichtung.ablage-festgelegt ordner={Ordner}", pfad);
            return Results.Ok(new Ablageantwort(pfad));
        }

        return ergebnis.Ausgang switch
        {
            Ablageausgang.RechtFehlt => Fehler(kontext, "recht.fehlt", 403),
            Ablageausgang.Abgeschlossen => Fehler(kontext, "ablage.bereits-festgelegt", 409),
            Ablageausgang.PfadUngueltig => Fehler(kontext, "ablage.pfad-ungueltig", 400),
            Ablageausgang.NichtErlaubt => Fehler(kontext, "ablage.nicht-erlaubt", 400),
            Ablageausgang.NichtVorhanden => Fehler(kontext, "ablage.nicht-vorhanden", 400),
            Ablageausgang.KeinOrdner => Fehler(kontext, "ablage.kein-ordner", 400),
            Ablageausgang.NichtSchreibbar => Fehler(kontext, "ablage.nicht-schreibbar", 400),
            _ => throw new ArgumentOutOfRangeException(nameof(ergebnis))
        };
    }

    private static IResult Fehler(HttpContext kontext, string code, int status) =>
        Results.Json(Abweisung.Merke(kontext, code), statusCode: status);

    private sealed record Ablageeingabe([property: JsonRequired] string Pfad);
    private sealed record Ablageantwort(string Pfad);
}

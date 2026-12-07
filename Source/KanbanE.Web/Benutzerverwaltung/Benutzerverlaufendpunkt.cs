using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Verlauf;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed class Benutzerverlaufendpunkt(BenutzerVerlaufLesen verlaufLesen)
{
    public const string Pfad = "/api/benutzer/{kuerzel}/verlauf";
    private const string Abgewiesen = "benutzer.verwaltung-abgewiesen grund={Grund}";

    public void Bilde(IEndpointRouteBuilder app)
    {
        Func<HttpContext, string, Task<IResult>> lies = LiesAsync;
        app.MapGet(Pfad, lies).Beschreibe("Liest als Superadmin den Verlauf eines Benutzers, neueste Einträge zuerst; durch ist null beim Notweg am Server.")
            .Abfragezahl("limit", "1 bis 100 Einträge (Vorgabe 20).")
            .Produces<Verlaufsantwort>()
            .Fehler(400, "lesen.limit-ungueltig").Fehler(403, "recht.fehlt | anmeldung.sitzung-erforderlich").Fehler(404, "benutzer.unbekannt");
    }

    private async Task<IResult> LiesAsync(HttpContext kontext, string kuerzel)
    {
        var aufrufer = Anmeldepflicht.BenutzerAus(kontext);
        var limit = Abfragewert.Aus(kontext.Request.Query["limit"]);
        var ergebnis = await verlaufLesen.LiesAsync(aufrufer, kuerzel, limit, kontext.RequestAborted);
        return ergebnis switch
        {
            Verlaufsergebnis.VerlaufGeliefert gelesen => AntworteMitVerlauf(gelesen.Eintraege),
            Verlaufsergebnis.OhneVerwaltungsrecht => Abweisen(kontext, StatusCodes.Status403Forbidden, "recht.fehlt", "kein-recht"),
            Verlaufsergebnis.LimitUngueltig => Abweisen(kontext, StatusCodes.Status400BadRequest, "lesen.limit-ungueltig", "ungueltig"),
            Verlaufsergebnis.Unbekannt => Abweisen(kontext, StatusCodes.Status404NotFound, "benutzer.unbekannt", "unbekannt"),
            _ => throw new InvalidOperationException("Der Ausgang des Verlaufslesens ist unbekannt.")
        };
    }

    private static IResult AntworteMitVerlauf(Verlaufseintraege verlauf)
    {
        Log.Information("benutzer.verlauf-gelesen eintraege={Eintraege} zeilen={Zeilen}", verlauf.Eintragsanzahl, verlauf.Lesemass.GelieferteZeilen);
        var eintraege = new List<Verlaufsantwort.Eintrag>(verlauf.Eintragsanzahl);
        foreach (var eintrag in verlauf)
        {
            eintraege.Add(Verlaufsantwort.Eintrag.Aus(eintrag));
        }

        return Results.Ok(new Verlaufsantwort(eintraege.AsReadOnly()));
    }

    private static IResult Abweisen(HttpContext kontext, int status, string fehlercode, string grund)
    {
        Log.Information(Abgewiesen, grund);
        return Results.Json(Abweisung.Merke(kontext, fehlercode), statusCode: status);
    }
}

using KanbanE.BL.Benutzer;
using KanbanE.Web.Api;

namespace KanbanE.Web.Anmeldung;

internal static class Anmeldeendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/wer", (HttpContext kontext) =>
        {
            var benutzer = Anmeldepflicht.BenutzerAus(kontext);
            var zugang = Anmeldepflicht.Zugangstext(benutzer.Zugang);
            return Results.Ok(new Werantwort(benutzer.Anmeldename, benutzer.Kuerzel, Instanzrecht.DarfSignalePflegen(benutzer), zugang));
        }).AuchMitKey().Beschreibe("Nennt Anmeldename, Kürzel, Recht zur Signalpflege und Zugang des angemeldeten Benutzers.").Produces<Werantwort>();
    }
}

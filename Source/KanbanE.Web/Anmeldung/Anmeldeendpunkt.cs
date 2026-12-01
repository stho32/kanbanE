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
            return Results.Ok(new Werantwort(benutzer.Anmeldename, benutzer.Kuerzel, Instanzrecht.DarfSignalePflegen(benutzer)));
        }).Beschreibe("Nennt Anmeldename, Kürzel und Recht zur Signalpflege des angemeldeten Benutzers.").Produces<Werantwort>();
    }
}

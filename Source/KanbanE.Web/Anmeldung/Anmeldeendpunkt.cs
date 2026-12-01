using KanbanE.Web.Api;

namespace KanbanE.Web.Anmeldung;

internal static class Anmeldeendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/wer", (HttpContext kontext) =>
        {
            var benutzer = Anmeldepflicht.BenutzerAus(kontext);
            return Results.Ok(new Werantwort(benutzer.Anmeldename, benutzer.Kuerzel));
        }).Beschreibe("Nennt Anmeldename und Kürzel des angemeldeten Benutzers.").Produces<Werantwort>();
    }
}

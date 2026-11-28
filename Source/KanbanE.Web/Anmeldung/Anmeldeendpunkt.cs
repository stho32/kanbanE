using KanbanE.BL.Benutzer;

namespace KanbanE.Web.Anmeldung;

internal static class Anmeldeendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app, Sitzung sitzung)
    {
        app.MapGet("/api/wer", async (HttpContext kontext) =>
        {
            var wert = Sitzungscookie.Lies(kontext.Request);
            if (wert is null)
            {
                return Results.Json(new Fehlerantwort("anmeldung.fehlt"), statusCode: StatusCodes.Status401Unauthorized);
            }

            var benutzer = await sitzung.AufloesenAsync(wert, kontext.RequestAborted);
            if (benutzer is null)
            {
                return Results.Json(new Fehlerantwort("anmeldung.fehlt"), statusCode: StatusCodes.Status401Unauthorized);
            }

            return Results.Ok(new Werantwort(benutzer.Anmeldename));
        });
    }
}

using KanbanE.Web.Anmeldung;

namespace KanbanE.Web;

internal static class ApiBeschreibung
{
    private static readonly string[] Pfade = ["/api", "/api/openapi.json", "/api/endpunkte"];

    public static void Bilde(IEndpointRouteBuilder app)
    {
        foreach (var pfad in Pfade)
        {
            app.MapGet(pfad, () => Results.NotFound()).Anonym();
        }
    }
}

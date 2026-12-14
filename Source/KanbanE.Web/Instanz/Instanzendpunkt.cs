using KanbanE.BL.Instanz;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;

namespace KanbanE.Web.Instanz;

internal static class Instanzendpunkt
{
    public const string Pfad = "/api/instanz";

    public static void Bilde(IEndpointRouteBuilder app, InstanzInteractor interactor, Instanzgesundheit gesundheit)
    {
        // Kein Körper wird gelesen. `Cache-Control: no-store` setzt `Anmeldepflicht` vor jeder Antwort unter /api, auch bei Fehler.
        Func<HttpContext, Task<IResult>> lies = async kontext => Results.Ok(interactor.Auskunft(await gesundheit.LiesAsync(kontext.RequestAborted)));
        app.MapGet(Pfad, lies).Wirkung(Wirkungen.Anonym).Anonym()
            .Beschreibe("Nennt Adresse, Programmversion, Einrichtungszustand und den Zustand von Datenbank und Ablageordner der Instanz.")
            .Produces<Instanzauskunft>();
    }
}

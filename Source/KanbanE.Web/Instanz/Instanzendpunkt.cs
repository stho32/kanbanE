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
        app.MapGet(Pfad, async (CancellationToken ct) => Results.Ok(interactor.Auskunft(await gesundheit.LiesAsync(ct)))).Anonym()
            .Beschreibe("Nennt Adresse, Programmversion, Einrichtungszustand und den Zustand von Datenbank und Ablageordner der Instanz.")
            .Produces<Instanzauskunft>();
    }
}

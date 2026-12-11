using KanbanE.BL.Pfad;
using KanbanE.Web.Protokoll;
using Microsoft.AspNetCore.Http.Features;

namespace KanbanE.Web.Pfad;

internal static class Punktsegmentsperre
{
    public const string Grund = "pfad.ungueltig";

    // Kestrel löst Punktsegmente vor der Anwendung auf und das Routing wählt dann den Weg des Elternobjekts mit derselben Methode (#75):
    // geprüft wird deshalb das Rohziel, nie Request.Path. Die Sperre steht vor allem, was den Pfad liest, damit die Antwort an nichts außer
    // der Anforderungszeile hängt.
    public static void Setze(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            var rohziel = RohzielVon(kontext);
            var trifftEinPunktsegment = Punktsegmente.EnthaeltEines(rohziel);
            if (!trifftEinPunktsegment)
            {
                await weiter(kontext);
                return;
            }

            kontext.Response.StatusCode = StatusCodes.Status400BadRequest;
            kontext.Response.Headers.CacheControl = "no-store";
            await kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, Grund), kontext.RequestAborted);
        });
    }

    public static string RohzielVon(HttpContext kontext)
    {
        var anfrage = kontext.Features.Get<IHttpRequestFeature>();
        return anfrage?.RawTarget ?? "";
    }
}

using KanbanE.BL.Benutzer.Herkunft;
using KanbanE.Web.Protokoll;

namespace KanbanE.Web.Anmeldung;

// Ein lesender Weg mit Serverdetails prüft die Herkunft wie ein schreibender (ADR-0047, Matrix I0195 E1);
// die globale Regel lässt GET weiter zu, damit Ereignisstrom und andere Leser unverändert bleiben.
internal static class StrengeHerkunft
{
    public static RouteHandlerBuilder NurVonEigenerHerkunft(this RouteHandlerBuilder weg) =>
        weg.AddEndpointFilter(async (aufruf, weiter) =>
        {
            var anfrage = aufruf.HttpContext.Request;
            var istZulaessig = Herkunftsregel.IstZulaessig(HttpMethods.Post, anfrage.Scheme, anfrage.Host.ToString(),
                anfrage.Headers.Origin.ToString(), anfrage.Headers["Sec-Fetch-Site"].ToString());
            if (!istZulaessig)
            {
                return Results.Json(Abweisung.Merke(aufruf.HttpContext, "herkunft.unzulaessig"), statusCode: StatusCodes.Status403Forbidden);
            }

            return await weiter(aufruf);
        });
}

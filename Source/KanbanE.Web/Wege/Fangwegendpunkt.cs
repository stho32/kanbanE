using KanbanE.Web.Api;
using KanbanE.BL.Wege;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Protokoll;

namespace KanbanE.Web.Wege;

// Dünner Adapter: nimmt, was kein Weg unter /api beantwortet, und antwortet 404 oder 405. Die Anmeldepflicht läuft davor
// (.AuchMitKey, nie anonym, nie unter der Passwortpflicht); der Körper der Anfrage wird nicht gelesen, nichts geschrieben.
internal static class Fangwegendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app)
    {
        var wegmethoden = new Wegmethoden(app);
        Func<HttpContext, Task> fange = async kontext =>
        {
            var methoden = wegmethoden.DesPfads(kontext);
            var antwort = Fangweg.Entscheide(kontext.Request.Method, methoden);
            await SendeAsync(kontext, antwort);
        };
        app.MapFallback("/api/{**rest}", fange).OhneWirkung(Wirkungsausnahme.Fangweg).AuchMitKey();
    }

    private static async Task SendeAsync(HttpContext kontext, Fangantwort antwort)
    {
        var fehler = Abweisung.Merke(kontext, antwort.Fehler);
        kontext.Response.StatusCode = antwort.Status;
        var nenntMethoden = antwort.Erlaubt.Count > 0;
        if (nenntMethoden)
        {
            kontext.Response.Headers.Allow = string.Join(", ", antwort.Erlaubt);
        }

        var istHead = HttpMethods.IsHead(kontext.Request.Method);
        if (istHead)
        {
            kontext.Response.ContentType = "application/json; charset=utf-8";
            return;
        }

        await kontext.Response.WriteAsJsonAsync(fehler, kontext.RequestAborted);
    }
}

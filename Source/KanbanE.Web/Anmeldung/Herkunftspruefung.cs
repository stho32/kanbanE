using KanbanE.BL.Benutzer.Herkunft;
using Serilog;

namespace KanbanE.Web.Anmeldung;

internal static class Herkunftspruefung
{
    public static void Setze(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            var anfrage = kontext.Request;
            var istZulaessig = Herkunftsregel.IstZulaessig(anfrage.Method, anfrage.Scheme, anfrage.Host.ToString(), anfrage.Headers.Origin.ToString(), anfrage.Headers["Sec-Fetch-Site"].ToString());
            if (!istZulaessig)
            {
                Log.Error("herkunft.abgewiesen methode={Methode} pfad={Pfad}", anfrage.Method, anfrage.Path.Value);
                kontext.Response.StatusCode = StatusCodes.Status403Forbidden;
                await kontext.Response.WriteAsJsonAsync(new Fehlerantwort("herkunft.unzulaessig"), kontext.RequestAborted);
                return;
            }

            await weiter(kontext);
        });
    }
}

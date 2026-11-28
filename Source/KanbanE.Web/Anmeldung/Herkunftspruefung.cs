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
            var istZulaessig = Herkunftsregel.IstZulaessig(anfrage.Method, anfrage.Scheme, anfrage.Host.Value ?? "", anfrage.Headers.Origin.ToString(), anfrage.Headers["Sec-Fetch-Site"].ToString());
            if (!istZulaessig)
            {
                Log.Information("herkunft.abgewiesen methode={Methode}", anfrage.Method);
                kontext.Response.StatusCode = StatusCodes.Status403Forbidden;
                await kontext.Response.WriteAsJsonAsync(new Fehlerantwort("herkunft.unzulaessig"), kontext.RequestAborted);
                return;
            }

            await weiter(kontext);
        });
    }
}

using KanbanE.BL.Benutzer.Herkunft;
using KanbanE.Web.Protokoll;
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
                Log.Warning("herkunft.abgewiesen methode={Methode} pfad={Pfad} pfad_laenge={pfad_laenge}", anfrage.Method, Pfadfeld.Kappe(anfrage.Path.Value), Pfadfeld.Laenge(anfrage.Path.Value));
                kontext.Response.StatusCode = StatusCodes.Status403Forbidden;
                await kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, "herkunft.unzulaessig"), kontext.RequestAborted);
                return;
            }

            await weiter(kontext);
        });
    }
}

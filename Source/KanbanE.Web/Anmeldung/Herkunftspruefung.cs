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
            var istStrom = HttpMethods.IsGet(anfrage.Method) &&
                string.Equals(anfrage.Path.Value?.TrimEnd('/'), Strom.EreignisstromEndpunkt.Route, StringComparison.OrdinalIgnoreCase);
            var methodeFuerHerkunft = anfrage.Method;
            if (istStrom)
            {
                methodeFuerHerkunft = HttpMethods.Post;
            }

            var abrufstelle = anfrage.Headers["Sec-Fetch-Site"].ToString();
            var istFremderStrom = istStrom && anfrage.Headers["Sec-Fetch-Site"].Any(
                wert => string.Equals(wert, "same-site", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(wert, "cross-site", StringComparison.OrdinalIgnoreCase));
            var istZulaessig = !istFremderStrom && Herkunftsregel.IstZulaessig(methodeFuerHerkunft, anfrage.Scheme,
                anfrage.Host.ToString(), anfrage.Headers.Origin.ToString(), abrufstelle);
            if (!istZulaessig)
            {
                Log.Warning("herkunft.abgewiesen methode={Methode} pfad={Pfad} pfad_laenge={pfad_laenge}", anfrage.Method, Pfadfeld.Standard(anfrage), Pfadfeld.Laenge(anfrage.Path.Value));
                kontext.Response.StatusCode = StatusCodes.Status403Forbidden;
                await kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, "herkunft.unzulaessig"), kontext.RequestAborted);
                return;
            }

            await weiter(kontext);
        });
    }
}

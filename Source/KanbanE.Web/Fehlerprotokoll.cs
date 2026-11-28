using Serilog;

namespace KanbanE.Web;

internal static class Fehlerprotokoll
{
    public static void Setze(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            try
            {
                await weiter(kontext);
            }
            catch (OperationCanceledException) when (kontext.RequestAborted.IsCancellationRequested)
            {
            }
            catch (Exception fehler) when (!kontext.Response.HasStarted)
            {
                // Nur Pfad und Ausnahmeart: Meldung und Eingaben können Geheimnisse tragen.
                Log.Error("anfrage.fehlgeschlagen methode={Methode} pfad={Pfad} ausnahme={Ausnahme}", kontext.Request.Method, kontext.Request.Path.Value, fehler.GetType().Name);
                kontext.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await kontext.Response.WriteAsJsonAsync(new Fehlerantwort("server.fehler"), CancellationToken.None);
            }
        });
    }
}

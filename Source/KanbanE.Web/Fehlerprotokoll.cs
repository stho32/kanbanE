using KanbanE.Web.Protokoll;
using Microsoft.Data.SqlClient;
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
                var pfad = kontext.Request.Path.Value;
                MitSqlNummer(fehler).Error("anfrage.fehlgeschlagen methode={Methode} pfad={Pfad} pfad_laenge={pfad_laenge} ausnahme={Ausnahme}", kontext.Request.Method, Pfadfeld.Kappe(pfad), Pfadfeld.Laenge(pfad), fehler.GetType().Name);
                kontext.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await kontext.Response.WriteAsJsonAsync(new Fehlerantwort("server.fehler"), CancellationToken.None);
            }
        });
    }

    // Die Fehlernummer des Servers sagt, was in der Datenbank scheiterte; Meldung und Parameter bleiben draußen.
    private static Serilog.ILogger MitSqlNummer(Exception fehler)
    {
        if (fehler is SqlException sql)
        {
            return Log.ForContext("sql_nummer", sql.Number);
        }

        return Log.Logger;
    }
}

using KanbanE.BL.Protokoll;
using KanbanE.Web.Protokoll;
using Microsoft.Data.SqlClient;
using Serilog;

namespace KanbanE.Web;

internal static class Fehlerprotokoll
{
    private const int AbbruchDurchDenClient = 0;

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
            catch (SqlException sql) when (kontext.RequestAborted.IsCancellationRequested && sql.Number == AbbruchDurchDenClient)
            {
                // Gibt der Client auf, während die Datenbank antwortet, meldet der Treiber den Abbruch als SqlException ohne Nummer — kein Fehler des Servers.
            }
            catch (Exception fehler) when (!kontext.Response.HasStarted)
            {
                // Nur Pfad und Ausnahmeart: Meldung und Eingaben können Geheimnisse tragen.
                var pfad = kontext.Request.Path.Value;
                MitSqlNummer(fehler).Error("anfrage.fehlgeschlagen methode={Methode} pfad={Pfad} pfad_laenge={pfad_laenge} ausnahme={Ausnahme}",
                    Methodenfeld.Standard(kontext.Request.Method), Pfadfeld.Standard(kontext.Request), Pfadfeld.Laenge(pfad), fehler.GetType().Name);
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

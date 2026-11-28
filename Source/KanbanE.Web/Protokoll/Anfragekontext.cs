using System.Diagnostics;
using Serilog;
using Serilog.Context;

namespace KanbanE.Web.Protokoll;

internal static class Anfragekontext
{
    private const string GrundUnbenannt = "ohne-grund";
    private const int ErsteAbweisung = 400;
    private const int LetzteAbweisung = 499;

    public static void Setze(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            var uhr = Stopwatch.StartNew();
            using var kennung = LogContext.PushProperty("anfrage", kontext.TraceIdentifier);
            try
            {
                await weiter(kontext);
            }
            finally
            {
                Protokolliere(kontext, uhr.ElapsedMilliseconds);
            }
        });
    }

    // Nur feste Felder: Rumpf, Köpfe und Abfragezeichenkette gelangen nie in eine Zeile.
    private static void Protokolliere(HttpContext kontext, long dauerMs)
    {
        var anfrage = kontext.Request;
        var status = kontext.Response.StatusCode;
        Log.Debug("anfrage.beantwortet status={Status} methode={Methode} pfad={Pfad} dauer_ms={dauer_ms}", status, anfrage.Method, anfrage.Path.Value, dauerMs);
        var istAbgewiesen = status is >= ErsteAbweisung and <= LetzteAbweisung;
        if (istAbgewiesen)
        {
            var grund = Abweisung.GrundVon(kontext) ?? GrundUnbenannt;
            Log.Information("anfrage.abgewiesen status={Status} grund={Grund} methode={Methode} pfad={Pfad}", status, grund, anfrage.Method, anfrage.Path.Value);
        }
    }
}

using System.Diagnostics;
using Serilog;
using Serilog.Context;

namespace KanbanE.Web.Protokoll;

internal static class Anfragekontext
{
    private const string GrundUnbenannt = "ohne-grund";
    private const string RouteUnbekannt = "keine-route";
    private const int ErsteAbweisung = 400;
    private const int LetzteAbweisung = 499;
    private const long LangsamAbMillisekunden = 1000;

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
        var pfad = Pfadfeld.Standard(anfrage);
        var pfadLaenge = Pfadfeld.Laenge(anfrage.Path.Value);
        Log.Debug("anfrage.beantwortet status={Status} methode={Methode} pfad={Pfad} pfad_laenge={pfad_laenge} dauer_ms={dauer_ms}", status, anfrage.Method, pfad, pfadLaenge, dauerMs);
        var istStrom = string.Equals(RouteVon(kontext), Strom.EreignisstromEndpunkt.Route, StringComparison.Ordinal);
        var istAntwortAufLesenOderSchreiben = !istStrom &&
            (HttpMethods.IsGet(anfrage.Method) || HttpMethods.IsPost(anfrage.Method) || HttpMethods.IsPut(anfrage.Method));
        var istLangsam = istAntwortAufLesenOderSchreiben && dauerMs >= LangsamAbMillisekunden;
        if (istLangsam)
        {
            // Auf der Standardstufe nie der Pfad: Er enthält den Slug des Boards, und der entsteht aus dessen Titel. Die Vorlage der Route ist fest.
            Log.Warning("anfrage.langsam status={Status} methode={Methode} route={Route} pfad_laenge={pfad_laenge} dauer_ms={dauer_ms}", status, anfrage.Method, RouteVon(kontext), pfadLaenge, dauerMs);
        }

        // Eine 5xx ist nur dann eine Abweisung, wenn die Stelle ihren Grund gemerkt hat (503 „überlastet“); ein Fehler des Servers bleibt anfrage.fehlgeschlagen.
        var gemerkterGrund = Abweisung.GrundVon(kontext);
        var istAbgewiesen = status >= ErsteAbweisung && (status <= LetzteAbweisung || gemerkterGrund is not null);
        if (istAbgewiesen)
        {
            var grund = gemerkterGrund ?? GrundUnbenannt;
            Log.Information("anfrage.abgewiesen status={Status} grund={Grund} methode={Methode} pfad={Pfad} pfad_laenge={pfad_laenge}",
                status, grund, anfrage.Method, Pfadfeld.Standard(anfrage), pfadLaenge);
        }
    }

    private static string RouteVon(HttpContext kontext)
    {
        var vorlage = (kontext.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        return vorlage ?? RouteUnbekannt;
    }
}

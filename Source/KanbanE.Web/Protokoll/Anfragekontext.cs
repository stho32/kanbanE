using System.Diagnostics;
using KanbanE.BL.Protokoll;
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
    private static readonly object Zugangsschluessel = new();
    private static readonly object Handelndenschluessel = new();

    public static void Setze(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            var uhr = Stopwatch.StartNew();
            var koerper = new Koerperzaehler(kontext.Request.Body);
            kontext.Request.Body = koerper;
            using var kennung = LogContext.PushProperty("anfrage", kontext.TraceIdentifier);
            try
            {
                await weiter(kontext);
            }
            finally
            {
                Protokolliere(kontext, uhr.ElapsedMilliseconds, koerper.Gelesen);
            }
        });
    }

    public static void MerkeZugang(HttpContext kontext, string zugang, Guid? keyId)
    {
        kontext.Items[Zugangsschluessel] = new Zugangsfelder(zugang, keyId);
    }

    public static void MerkeHandelnde(HttpContext kontext, int? personId)
    {
        kontext.Items[Handelndenschluessel] = personId;
    }

    // Nur feste Felder: Rumpf, Köpfe und Abfragezeichenkette gelangen nie in eine Zeile.
    private static void Protokolliere(HttpContext kontext, long dauerMs, long koerperGelesen)
    {
        var protokoll = MitZugangsfeldern(kontext);
        var anfrage = kontext.Request;
        var status = kontext.Response.StatusCode;
        var istPunktziel = Abweisung.GrundVon(kontext) == Pfad.Punktsegmentsperre.Grund;
        if (istPunktziel)
        {
            ProtokolliereEinPunktziel(protokoll, kontext, dauerMs, koerperGelesen);
            return;
        }

        var pfad = Pfadfeld.Standard(anfrage);
        var pfadLaenge = Pfadfeld.Laenge(anfrage.Path.Value);
        protokoll.Debug("anfrage.beantwortet status={Status} methode={Methode} pfad={Pfad} pfad_laenge={pfad_laenge} dauer_ms={dauer_ms} koerper_gelesen={koerper_gelesen}", status, Methodenfeld.Standard(anfrage.Method), pfad, pfadLaenge, dauerMs, koerperGelesen);
        var istStrom = string.Equals(RouteVon(kontext), Strom.EreignisstromEndpunkt.Route, StringComparison.Ordinal);
        var istAntwortAufLesenOderSchreiben = !istStrom &&
            (HttpMethods.IsGet(anfrage.Method) || HttpMethods.IsPost(anfrage.Method) || HttpMethods.IsPut(anfrage.Method));
        var istLangsam = istAntwortAufLesenOderSchreiben && dauerMs >= LangsamAbMillisekunden;
        if (istLangsam)
        {
            // Auf der Standardstufe nie der Pfad: Er enthält den Slug des Boards, und der entsteht aus dessen Titel. Die Vorlage der Route ist fest.
            protokoll.Warning("anfrage.langsam status={Status} methode={Methode} route={Route} pfad_laenge={pfad_laenge} dauer_ms={dauer_ms}", status, Methodenfeld.Standard(anfrage.Method), RouteVon(kontext), pfadLaenge, dauerMs);
        }

        // Eine 5xx ist nur dann eine Abweisung, wenn die Stelle ihren Grund gemerkt hat (503 „überlastet“); ein Fehler des Servers bleibt anfrage.fehlgeschlagen.
        var gemerkterGrund = Abweisung.GrundVon(kontext);
        var istAbgewiesen = status >= ErsteAbweisung && (status <= LetzteAbweisung || gemerkterGrund is not null);
        if (istAbgewiesen)
        {
            var grund = gemerkterGrund ?? GrundUnbenannt;
            protokoll.Information("anfrage.abgewiesen status={Status} grund={Grund} methode={Methode} pfad={Pfad} pfad_laenge={pfad_laenge}",
                status, grund, Methodenfeld.Standard(anfrage.Method), pfad, pfadLaenge);
        }
    }

    // Der normalisierte Pfad nennt das Elternobjekt und täuscht, das Rohziel ist Fremdtext: beide fehlen, nur seine Länge steht in der Zeile.
    private static void ProtokolliereEinPunktziel(Serilog.ILogger protokoll, HttpContext kontext, long dauerMs, long koerperGelesen)
    {
        var status = kontext.Response.StatusCode;
        var rohzielLaenge = Pfad.Punktsegmentsperre.RohzielVon(kontext).Length;
        protokoll.Debug("anfrage.beantwortet status={Status} methode={Methode} pfad_laenge={pfad_laenge} dauer_ms={dauer_ms} koerper_gelesen={koerper_gelesen}",
            status, Methodenfeld.Standard(kontext.Request.Method), rohzielLaenge, dauerMs, koerperGelesen);
        protokoll.Information("anfrage.abgewiesen status={Status} grund={Grund} methode={Methode} pfad_laenge={pfad_laenge}",
            status, Pfad.Punktsegmentsperre.Grund, Methodenfeld.Standard(kontext.Request.Method), rohzielLaenge);
    }

    private static Serilog.ILogger MitZugangsfeldern(HttpContext kontext)
    {
        var hatZugangsfelder = kontext.Items.TryGetValue(Zugangsschluessel, out var gemerkt);
        if (!hatZugangsfelder || gemerkt is not Zugangsfelder felder)
        {
            return Log.Logger;
        }

        var protokoll = Log.ForContext("zugang", felder.Zugang);
        if (felder.KeyId is Guid keyId)
        {
            protokoll = protokoll.ForContext("keyId", keyId);
        }

        var hatHandelnde = kontext.Items.TryGetValue(Handelndenschluessel, out var handelnde) && handelnde is int;
        if (hatHandelnde)
        {
            protokoll = protokoll.ForContext("handelnde", (int)handelnde!);
        }

        return protokoll;
    }

    private static string RouteVon(HttpContext kontext)
    {
        var vorlage = (kontext.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        return vorlage ?? RouteUnbekannt;
    }

    private sealed record Zugangsfelder(string Zugang, Guid? KeyId);
}

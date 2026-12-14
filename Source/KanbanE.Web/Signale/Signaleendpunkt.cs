using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Signale;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Signale;

internal sealed class Signaleendpunkt(SignalAuskunft auskunft, SignalePflegen pflege)
{
    private const string Pfad = "/api/signale";
    private const string Einzelpfad = Pfad + "/{schluessel}";
    private const string UngueltigeWerte = "signal.bezeichnung-ungueltig | signal.farbe-ungueltig";
    private const string SchluesselUngueltig = "signal.schluessel-ungueltig";
    private const string AnfrageUngueltig = "anfrage.ungueltig";
    private const string ZuGross = "anfrage.zu-gross";
    private const string KeinJson = "anfrage.kein-json";
    private const string Unbekannt = "signal.unbekannt";
    private const string Eingebaut = "signal.eingebaut";
    private const string BezeichnungVergeben = "signal.bezeichnung-vergeben";
    private const string SchluesselVergeben = "signal.schluessel-vergeben";
    private const string ZuViele = "signal.zu-viele";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Pfad, (Func<HttpContext, Task<IResult>>)LiesAsync).Wirkung(Wirkungen.Offen)
            .Beschreibe("Listet die eingerichteten Signale und zuletzt das eingebaute Signal „Fällig“.")
            .Produces<Signallistenantwort>();
        BeschreibeSchreibkoerper(app.MapPost(Pfad, (Func<HttpContext, Task<IResult>>)LegeAnAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Legt als Superadmin ein Signal mit festem Schlüssel an.")
            .BeschreibeKoerper<Signalanlage>().Produces<Signal>(201))
            .Fehler(400, $"{AnfrageUngueltig} | {SchluesselUngueltig} | signal.schluessel-reserviert | {UngueltigeWerte}")
            .Fehler(409, $"{SchluesselVergeben} | {BezeichnungVergeben} | {ZuViele}");
        BeschreibeSchreibkoerper(app.MapPut(Einzelpfad, AendereAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Ändert als Superadmin Bezeichnung und Farbe eines Signals.")
            .BeschreibeKoerper<Signalpflegeangaben>().Produces<Signal>())
            .Fehler(400, $"{AnfrageUngueltig} | {SchluesselUngueltig} | {UngueltigeWerte}")
            .Fehler(404, Unbekannt).Fehler(409, $"{Eingebaut} | {BezeichnungVergeben}");
        app.MapDelete(Einzelpfad, EntferneAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Entfernt als Superadmin ein Signal, ohne Aufgaben zu ändern.")
            .Produces(204).Fehler(400, SchluesselUngueltig).Fehler(403, SignalePflegen.KeinRecht)
            .Fehler(404, Unbekannt).Fehler(409, Eingebaut);
    }

    private static RouteHandlerBuilder BeschreibeSchreibkoerper(RouteHandlerBuilder route) =>
        route.Fehler(403, SignalePflegen.KeinRecht).Fehler(413, ZuGross).Fehler(415, KeinJson);

    private async Task<IResult> LiesAsync(HttpContext kontext)
    {
        var signale = await auskunft.LiesAsync(kontext.RequestAborted);
        kontext.Response.Headers.CacheControl = "no-cache";
        kontext.Response.Headers.Vary = "Cookie";
        return Results.Ok(new Signallistenantwort([.. signale]));
    }

    private Task<IResult> LegeAnAsync(HttpContext kontext) =>
        MitAngabenAsync(kontext, null, pflege.AnlegenAsync, StatusCodes.Status201Created);

    private Task<IResult> AendereAsync(HttpContext kontext, string schluessel) =>
        MitAngabenAsync(kontext, schluessel, pflege.AendernAsync, StatusCodes.Status200OK);

    private async Task<IResult> MitAngabenAsync(HttpContext kontext, string? pfadschluessel,
        Func<AngemeldeterBenutzer, string, string, string, CancellationToken, Task<SignalPflegeergebnis>> pflegen, int erfolgsstatus)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Instanzrecht.DarfSignalePflegen(benutzer))
        {
            return Abweisen(kontext, SignalePflegen.KeinRecht, StatusCodes.Status403Forbidden);
        }

        if (!Jsonanfrage.IstJson(kontext.Request.ContentType))
        {
            return Abweisen(kontext, KeinJson, StatusCodes.Status415UnsupportedMediaType);
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, ZuGross, StatusCodes.Status413PayloadTooLarge);
        }

        var angaben = LiesAngaben(inhalt, pfadschluessel);
        if (angaben is null)
        {
            return Abweisen(kontext, AnfrageUngueltig, StatusCodes.Status400BadRequest);
        }

        var ergebnis = await pflegen(benutzer, angaben.Schluessel, angaben.Bezeichnung, angaben.Farbe, kontext.RequestAborted);
        return BeantwortePflege(kontext, ergebnis, erfolgsstatus);
    }

    private static IResult BeantwortePflege(HttpContext kontext, SignalPflegeergebnis ergebnis, int erfolgsstatus)
    {
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Abweisen(kontext, fehler, StatusFuer(fehler));
        }

        return Results.Json(ergebnis.Signal, statusCode: erfolgsstatus);
    }

    private async Task<IResult> EntferneAsync(HttpContext kontext, string schluessel)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await pflege.EntfernenAsync(benutzer, schluessel, kontext.RequestAborted);
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Abweisen(kontext, fehler, StatusFuer(fehler));
        }

        return Results.NoContent();
    }

    private static Signalanlage? LiesAngaben(byte[] inhalt, string? pfadschluessel)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        if (!HatErwarteteFeldzahl(dokument.RootElement, pfadschluessel is not null))
        {
            return null;
        }

        var bezeichnung = Jsonanfrage.Textfeld(dokument, "bezeichnung");
        var farbe = Jsonanfrage.Textfeld(dokument, "farbe");
        var schluessel = pfadschluessel;
        if (schluessel is null)
        {
            schluessel = Jsonanfrage.Textfeld(dokument, "schluessel");
        }

        var fehlenPflichtfelder = schluessel is null || bezeichnung is null || farbe is null;
        if (fehlenPflichtfelder)
        {
            return null;
        }

        return new Signalanlage(schluessel!, bezeichnung!, farbe!);
    }

    private static bool HatErwarteteFeldzahl(System.Text.Json.JsonElement objekt, bool istAenderung)
    {
        var anzahl = objekt.EnumerateObject().Count();
        if (istAenderung)
        {
            return anzahl == 2;
        }

        return anzahl == 3;
    }

    private static int StatusFuer(string fehler) => fehler switch
    {
        SignalePflegen.KeinRecht => StatusCodes.Status403Forbidden,
        Unbekannt => StatusCodes.Status404NotFound,
        Eingebaut or BezeichnungVergeben or SchluesselVergeben or ZuViele => StatusCodes.Status409Conflict,
        SchluesselUngueltig or "signal.schluessel-reserviert" or "signal.bezeichnung-ungueltig" or "signal.farbe-ungueltig" => StatusCodes.Status400BadRequest,
        _ => throw new ArgumentOutOfRangeException(nameof(fehler), fehler, "Kein HTTP-Status für diese Abweisung.")
    };

    private static IResult Abweisen(HttpContext kontext, string fehler, int status)
    {
        Log.Information("signal.abgewiesen grund={Grund}", fehler);
        return Results.Json(Abweisung.Merke(kontext, fehler), statusCode: status);
    }

    private sealed record Signallistenantwort(IReadOnlyList<Signal> Signale);
    private sealed record Signalanlage([property: JsonRequired] string Schluessel, [property: JsonRequired] string Bezeichnung,
        [property: JsonRequired] string Farbe);
    private sealed record Signalpflegeangaben([property: JsonRequired] string Bezeichnung, [property: JsonRequired] string Farbe);
}

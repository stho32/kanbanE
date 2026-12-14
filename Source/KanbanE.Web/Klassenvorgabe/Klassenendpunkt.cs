using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Klassenvorgabe;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Klassenvorgabe;

internal sealed class Klassenendpunkt(KlassenAuskunft auskunft, KlassenvorgabePflegen pflege)
{
    private const string Pfad = "/api/klassen";
    private const string Einzelpfad = Pfad + "/{schluessel}";
    private const string Schluesselfehler = "klasse.schluessel-ungueltig | klasse.schluessel-reserviert";
    private const string Eingabefehler =
        "anfrage.ungueltig | " + Schluesselfehler + " | klasse.bezeichnung-ungueltig | klasse.farbe-ungueltig | klasse.farbe-kontrast";
    private const string Unbekannt = "klasse.unbekannt";
    private const string KeinRecht = "recht.fehlt";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Pfad, (Func<HttpContext, Task<IResult>>)LiesAsync).Wirkung(Wirkungen.Offen)
            .Beschreibe("Listet die Klassen-Vorgabe in Anlegereihenfolge.").Produces<KlassenlistenAntwort>();
        BeschreibeSchreibkoerper(app.MapPost(Pfad, (Func<HttpContext, Task<IResult>>)LegeAnAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Legt als Superadmin eine Klasse mit festem Schlüssel an.")
                .BeschreibeKoerper<Klassenanlage>().Produces<Klasse>(201))
            .Fehler(409, "klasse.schluessel-vergeben | klasse.bezeichnung-vergeben | klasse.zu-viele | klasse.schluessel-erschoepft");
        BeschreibeSchreibkoerper(app.MapPut(Einzelpfad, AendereAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Ändert als Superadmin Bezeichnung und Farbe einer Klasse.")
                .BeschreibeKoerper<Klassenpflegeangaben>().Produces<Klasse>())
            .Fehler(404, Unbekannt).Fehler(409, "klasse.bezeichnung-vergeben");
        app.MapDelete(Einzelpfad, EntferneAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Entfernt als Superadmin eine Klasse, ohne Aufgaben zu ändern.")
            .Produces(204).Fehler(400, Schluesselfehler).Fehler(403, KeinRecht).Fehler(404, Unbekannt);
    }

    private static RouteHandlerBuilder BeschreibeSchreibkoerper(RouteHandlerBuilder route) =>
        route.Fehler(400, Eingabefehler).Fehler(403, KeinRecht)
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");

    private async Task<IResult> LiesAsync(HttpContext kontext)
    {
        var klassen = await auskunft.LiesVorgabeAsync(kontext.RequestAborted);
        kontext.Response.Headers.CacheControl = "no-cache";
        kontext.Response.Headers.Vary = "Cookie";
        return Results.Ok(new KlassenlistenAntwort([.. klassen]));
    }

    private Task<IResult> LegeAnAsync(HttpContext kontext) =>
        MitAngabenAsync(kontext, null, pflege.AnlegenAsync, StatusCodes.Status201Created);

    private Task<IResult> AendereAsync(HttpContext kontext, string schluessel) =>
        MitAngabenAsync(kontext, schluessel, pflege.AendernAsync, StatusCodes.Status200OK);

    private async Task<IResult> MitAngabenAsync(HttpContext kontext, string? pfadschluessel,
        Func<AngemeldeterBenutzer, string, string, string, CancellationToken, Task<Klassenpflegeergebnis>> pflegen, int erfolgsstatus)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var darfPflegen = Instanzrecht.DarfKlassenvorgabePflegen(benutzer);
        if (!darfPflegen)
        {
            return Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden);
        }

        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Abweisen(kontext, "anfrage.kein-json", StatusCodes.Status415UnsupportedMediaType);
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return Abweisen(kontext, "anfrage.zu-gross", StatusCodes.Status413PayloadTooLarge);
        }

        var angaben = LiesAngaben(inhalt, pfadschluessel);
        if (angaben is null)
        {
            return Abweisen(kontext, "anfrage.ungueltig", StatusCodes.Status400BadRequest);
        }

        var ergebnis = await pflegen(benutzer, angaben.Schluessel, angaben.Bezeichnung, angaben.Farbe, kontext.RequestAborted);
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Abweisen(kontext, fehler, StatusFuer(fehler));
        }

        return Results.Json(ergebnis.Klasse, statusCode: erfolgsstatus);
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

    private static Klassenanlage? LiesAngaben(byte[] inhalt, string? pfadschluessel)
    {
        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return null;
        }

        var feldzahl = 2;
        var schluessel = pfadschluessel;
        if (pfadschluessel is null)
        {
            feldzahl = 3;
            schluessel = Jsonanfrage.Textfeld(dokument, "schluessel");
        }

        var bezeichnung = Jsonanfrage.Textfeld(dokument, "bezeichnung");
        var farbe = Jsonanfrage.Textfeld(dokument, "farbe");
        var hatGenauDiePflichtfelder = schluessel is not null && bezeichnung is not null && farbe is not null &&
            dokument.RootElement.EnumerateObject().Count() == feldzahl;
        if (!hatGenauDiePflichtfelder)
        {
            return null;
        }

        return new Klassenanlage(schluessel!, bezeichnung!, farbe!);
    }

    private static int StatusFuer(string fehler) => fehler switch
    {
        KeinRecht => StatusCodes.Status403Forbidden,
        Unbekannt => StatusCodes.Status404NotFound,
        "klasse.bezeichnung-vergeben" or "klasse.schluessel-vergeben" or "klasse.zu-viele" or "klasse.schluessel-erschoepft" => StatusCodes.Status409Conflict,
        "klasse.schluessel-ungueltig" or "klasse.schluessel-reserviert" or "klasse.bezeichnung-ungueltig" or
            "klasse.farbe-ungueltig" or "klasse.farbe-kontrast" => StatusCodes.Status400BadRequest,
        _ => throw new ArgumentOutOfRangeException(nameof(fehler), fehler, "Kein HTTP-Status für diese Abweisung.")
    };

    private static IResult Abweisen(HttpContext kontext, string fehler, int status)
    {
        Log.Information("klasse.abgewiesen grund={Grund}", fehler);
        return Results.Json(Abweisung.Merke(kontext, fehler), statusCode: status);
    }

    private sealed record KlassenlistenAntwort(IReadOnlyList<Klasse> Klassen);
    private sealed record Klassenanlage([property: JsonRequired] string Schluessel, [property: JsonRequired] string Bezeichnung,
        [property: JsonRequired] string Farbe);
    private sealed record Klassenpflegeangaben([property: JsonRequired] string Bezeichnung, [property: JsonRequired] string Farbe);
}

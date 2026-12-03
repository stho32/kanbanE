using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Anwendungsregister;

internal sealed class Anwendungsendpunkt(Anwendungsauskunft auskunft, AnwendungsregisterPflegen pflege)
{
    private const string Pfad = "/api/anwendungen";
    private const string Einzelpfad = Pfad + "/{kuerzel}";
    private const string Unbekannt = "anwendung.unbekannt";
    private const string KeinRecht = "recht.fehlt";
    private const string Kuerzelfehler = "anwendung.kuerzel-ungueltig";
    private const string Verwendet = "anwendung.verwendet";
    private const string Eingabefehler =
        "anfrage.ungueltig | " + Kuerzelfehler + " | anwendung.name-ungueltig | anwendung.repository-ungueltig";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Pfad, (Func<HttpContext, Task<IResult>>)LiesAsync)
            .Beschreibe("Listet die registrierten Anwendungen nach Kürzel.").Produces<AnwendungslisteAntwort>();
        BeschreibeSchreibkoerper(app.MapPost(Pfad, (Func<HttpContext, Task<IResult>>)LegeAnAsync)
                .Beschreibe("Trägt als Superadmin eine Anwendung ein; auch frühere Kürzel bleiben vergeben.")
                .BeschreibeKoerper<AnwendungAnlegenKoerper>().Produces<Anwendung>(201))
            .Fehler(409, "anwendung.kuerzel-vergeben | anwendung.name-vergeben | anwendung.zu-viele");
        BeschreibeSchreibkoerper(app.MapPut(Einzelpfad, AendereAsync)
                .Beschreibe("Ändert als Superadmin Name und Repository-Text einer Anwendung.")
                .BeschreibeKoerper<AnwendungAendernKoerper>().Produces<Anwendung>())
            .Fehler(404, Unbekannt).Fehler(409, "anwendung.name-vergeben");
        app.MapDelete(Einzelpfad, EntferneAsync)
            .Beschreibe("Entfernt als Superadmin eine Anwendung aus dem Register.")
            .Produces(204).Fehler(400, Kuerzelfehler).Fehler(403, KeinRecht).Fehler(404, Unbekannt).Fehler(409, Verwendet);
    }

    private static RouteHandlerBuilder BeschreibeSchreibkoerper(RouteHandlerBuilder route) =>
        route.Fehler(400, Eingabefehler).Fehler(403, KeinRecht)
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");

    private async Task<IResult> LiesAsync(HttpContext kontext)
    {
        var anwendungen = await auskunft.LiesAsync(kontext.RequestAborted);
        kontext.Response.Headers.CacheControl = "no-cache";
        kontext.Response.Headers.Vary = "Cookie";
        return Results.Ok(new AnwendungslisteAntwort([.. anwendungen]));
    }

    private Task<IResult> LegeAnAsync(HttpContext kontext) =>
        MitKoerperAsync(kontext, null, pflege.AnlegenAsync, StatusCodes.Status201Created);

    private Task<IResult> AendereAsync(HttpContext kontext, string kuerzel) =>
        MitKoerperAsync(kontext, kuerzel, pflege.AendernAsync, StatusCodes.Status200OK);

    private async Task<IResult> MitKoerperAsync(HttpContext kontext, string? pfadkuerzel,
        Func<AngemeldeterBenutzer, string, string, string?, CancellationToken, Task<AnwendungspflegeErgebnis>> speichern,
        int erfolgsstatus)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var darfPflegen = Instanzrecht.DarfAnwendungsregisterPflegen(benutzer);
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

        var angaben = LiesAngaben(inhalt, pfadkuerzel);
        if (angaben is null)
        {
            return Abweisen(kontext, "anfrage.ungueltig", StatusCodes.Status400BadRequest);
        }

        var ergebnis = await speichern(benutzer, angaben.Kuerzel, angaben.Name, angaben.Repository, kontext.RequestAborted);
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Abweisen(kontext, fehler, StatusFuer(fehler));
        }

        return Results.Json(ergebnis.Anwendung, statusCode: erfolgsstatus);
    }

    private async Task<IResult> EntferneAsync(HttpContext kontext, string kuerzel)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await pflege.EntfernenAsync(benutzer, kuerzel, kontext.RequestAborted);
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Abweisen(kontext, fehler, StatusFuer(fehler), ergebnis.Aufgaben);
        }

        return Results.NoContent();
    }

    private static AnwendungAnlegenKoerper? LiesAngaben(byte[] inhalt, string? pfadkuerzel)
    {
        using var objekt = Jsonanfrage.LiesObjekt(inhalt);
        if (objekt is null)
        {
            return null;
        }

        var kuerzel = pfadkuerzel;
        var erwarteteFelder = 1;
        if (pfadkuerzel is null)
        {
            kuerzel = Jsonanfrage.Textfeld(objekt, "kuerzel");
            erwarteteFelder += 1;
        }

        var name = Jsonanfrage.Textfeld(objekt, "name");
        if (kuerzel is null || name is null)
        {
            return null;
        }

        string? repository = null;
        if (objekt.RootElement.TryGetProperty("repository", out var feld))
        {
            erwarteteFelder += 1;
            repository = Jsonanfrage.Textfeld(objekt, "repository");
            var istTextOderNull = repository is not null || feld.ValueKind == JsonValueKind.Null;
            if (!istTextOderNull)
            {
                return null;
            }
        }

        if (objekt.RootElement.EnumerateObject().Count() != erwarteteFelder)
        {
            return null;
        }

        return new AnwendungAnlegenKoerper(kuerzel, name, repository);
    }

    private static int StatusFuer(string fehler) => fehler switch
    {
        KeinRecht => StatusCodes.Status403Forbidden,
        Unbekannt => StatusCodes.Status404NotFound,
        "anwendung.kuerzel-vergeben" or "anwendung.name-vergeben" or "anwendung.zu-viele" or Verwendet => StatusCodes.Status409Conflict,
        Kuerzelfehler or "anwendung.name-ungueltig" or "anwendung.repository-ungueltig" => StatusCodes.Status400BadRequest,
        _ => throw new ArgumentOutOfRangeException(nameof(fehler), fehler, "Kein HTTP-Status für diese Abweisung.")
    };

    // Bei anwendung.verwendet nennt der Rumpf die Zahl der Aufgaben, die die Anwendung als Herkunft haben (PO #108).
    private static IResult Abweisen(HttpContext kontext, string fehler, int status, int? aufgaben = null)
    {
        Log.Information("anwendung.abgewiesen grund={Grund}", fehler);
        var antwort = Abweisung.Merke(kontext, fehler);
        if (aufgaben is int zahl)
        {
            return Results.Json(new Verwendungsantwort(antwort.Fehler, zahl), statusCode: status);
        }

        return Results.Json(antwort, statusCode: status);
    }

    private sealed record Verwendungsantwort(string Fehler, int Aufgaben);
    private sealed record AnwendungslisteAntwort(IReadOnlyList<Anwendung> Anwendungen);
    private sealed record AnwendungAnlegenKoerper([property: JsonRequired] string Kuerzel,
        [property: JsonRequired] string Name, string? Repository = null);
    private sealed record AnwendungAendernKoerper([property: JsonRequired] string Name, string? Repository = null);
}

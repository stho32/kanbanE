using System.Text.Json.Serialization;
using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Anwendungsregister;

// Dünner Adapter (A00089, ADR-0050): Lesen mit Sitzung oder Key für jeden Angemeldeten, Pflegen nur mit Sitzung des Superadmins — die
// Pflegewege tragen kein .AuchMitKey(), ein Key bekommt 403 vor dem Weg (Angriffsmatrix I0202 A1). Die Reihenfolge am Weg: Recht, Typ, Größe, Form.
internal sealed class Remoteendpunkt(Remoteauskunft auskunft, RemoteregisterPflegen pflege)
{
    private const string Pfad = "/api/git-remotes";
    private const string Einzelpfad = Pfad + "/{kuerzel}";
    private const string Unbekannt = "remote.unbekannt";
    private const string KeinRecht = "recht.fehlt";
    private const string Verwendet = "remote.verwendet";
    private const string Eingabefehler = "anfrage.ungueltig | remote.kuerzel-ungueltig | remote.name-ungueltig | remote.basis-ungueltig | remote.basis-zugangsdaten";
    private const string Zweck = " Klon-Adresse für Agenten: kanbanE prüft die Form der Adresse, ruft sie nie auf und speichert keine Zugangsdaten.";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Pfad, (Func<HttpContext, Task<IResult>>)LiesAsync).Wirkung(Wirkungen.Offen).AuchMitKey()
            .Beschreibe("Listet die Git-Remotes der Instanz nach Kürzel mit der Zahl der zugeordneten Anwendungen." + Zweck +
                " Die Adresse einer Anwendung ist Basis + Pfad der Zuordnung; aufgerufen wird sie als git clone -- <klonAdresse> mit dem eigenen Schlüssel des Agenten.")
            .Produces<RemotelisteAntwort>();
        BeschreibeSchreibkoerper(app.MapPost(Pfad, (Func<HttpContext, Task<IResult>>)LegeAnAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Trägt als Superadmin mit Sitzung einen Git-Remote ein: Kürzel, Name und Basis in einer von drei Formen " +
                    "(ssh://[benutzer@]host[:port]/pfad/, https mit host[:port] und Pfad /[segment/]* ohne Benutzerangabe, benutzer@host:pfad/); der Port ist optional." + Zweck)
                .BeschreibeKoerper<RemoteKoerper>().Produces<GitRemoteeingabe>(201))
            .Fehler(409, "remote.kuerzel-vergeben | remote.name-vergeben | remote.zu-viele");
        BeschreibeSchreibkoerper(app.MapPut(Einzelpfad, AendereAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Ändert als Superadmin mit Sitzung Kürzel, Name und Basis eines Remotes; alle Verweise hängen an der Id, das Kürzel ist änderbar." + Zweck)
                .BeschreibeKoerper<RemoteKoerper>().Produces<GitRemoteeingabe>())
            .Fehler(404, Unbekannt).Fehler(409, "remote.kuerzel-vergeben | remote.name-vergeben");
        app.MapDelete(Einzelpfad, EntferneAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Entfernt als Superadmin mit Sitzung einen Remote, dem keine Anwendung zugeordnet ist.")
            .Produces(204).Fehler(400, "remote.kuerzel-ungueltig").Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich")
            .Fehler(404, Unbekannt).Fehler(409, Verwendet);
    }

    private static RouteHandlerBuilder BeschreibeSchreibkoerper(RouteHandlerBuilder route) =>
        route.Fehler(400, Eingabefehler).Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");

    private async Task<IResult> LiesAsync(HttpContext kontext)
    {
        var remotes = await auskunft.LiesAsync(kontext.RequestAborted);
        kontext.Response.Headers.CacheControl = "no-cache";
        kontext.Response.Headers.Vary = "Cookie";
        return Results.Ok(new RemotelisteAntwort([.. remotes]));
    }

    private Task<IResult> LegeAnAsync(HttpContext kontext) =>
        MitKoerperAsync(kontext, StatusCodes.Status201Created, (benutzer, angaben, ct) =>
            pflege.AnlegenAsync(benutzer, angaben.Kuerzel, angaben.Name, angaben.Basis, ct));

    private Task<IResult> AendereAsync(HttpContext kontext, string kuerzel) =>
        MitKoerperAsync(kontext, StatusCodes.Status200OK, (benutzer, angaben, ct) =>
            pflege.AendernAsync(benutzer, kuerzel, angaben.Kuerzel, angaben.Name, angaben.Basis, ct));

    private async Task<IResult> MitKoerperAsync(HttpContext kontext, int erfolgsstatus,
        Func<AngemeldeterBenutzer, RemoteKoerper, CancellationToken, Task<Remotepflegeergebnis>> speichern)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var darfPflegen = Instanzrecht.DarfRemotesPflegen(benutzer);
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

        var angaben = LiesAngaben(inhalt);
        if (angaben is null)
        {
            return Abweisen(kontext, "anfrage.ungueltig", StatusCodes.Status400BadRequest);
        }

        var ergebnis = await speichern(benutzer, angaben, kontext.RequestAborted);
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Beantworte(kontext, fehler, ergebnis.Anwendungen);
        }

        return Results.Json(ergebnis.Remote, statusCode: erfolgsstatus);
    }

    private async Task<IResult> EntferneAsync(HttpContext kontext, string kuerzel)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var darfPflegen = Instanzrecht.DarfRemotesPflegen(benutzer);
        if (!darfPflegen)
        {
            return Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden);
        }

        var ergebnis = await pflege.EntfernenAsync(benutzer, kuerzel, kontext.RequestAborted);
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Beantworte(kontext, fehler, ergebnis.Anwendungen);
        }

        return Results.NoContent();
    }

    // Genau drei Textfelder, jedes einmal: ein viertes, ein doppeltes (die Feldzahl zählt beide) oder ein falsch getyptes Feld ist ein Formfehler.
    private static RemoteKoerper? LiesAngaben(byte[] inhalt)
    {
        using var objekt = Jsonanfrage.LiesObjekt(inhalt);
        if (objekt is null)
        {
            return null;
        }

        var kuerzel = Jsonanfrage.Textfeld(objekt, "kuerzel");
        var name = Jsonanfrage.Textfeld(objekt, "name");
        var basis = Jsonanfrage.Textfeld(objekt, "basis");
        var hatGenauDieDreiFelder = objekt.RootElement.EnumerateObject().Count() == 3;
        if (kuerzel is null || name is null || basis is null || !hatGenauDieDreiFelder)
        {
            return null;
        }

        return new RemoteKoerper(kuerzel, name, basis);
    }

    private static IResult Abweisen(HttpContext kontext, string fehler, int status)
    {
        Log.Information("remote.abgewiesen grund={Grund}", fehler);
        return Results.Json(Abweisung.Merke(kontext, fehler), statusCode: status);
    }

    // Der Interactor hat seine Abweisung schon protokolliert (Grund und Länge, nie den Wert); hier wird nur der Grund an die Anfrage gehängt.
    private static IResult Beantworte(HttpContext kontext, string fehler, int? anwendungen)
    {
        var antwort = Abweisung.Merke(kontext, fehler);
        var status = StatusFuer(fehler);
        if (anwendungen is int zahl)
        {
            return Results.Json(new Verwendungsantwort(antwort.Fehler, zahl), statusCode: status);
        }

        if (fehler == Basisabweisung.Zugangsdaten)
        {
            return Results.Json(new Zugangsdatenantwort(antwort.Fehler, Basisabweisung.ZugangsdatenMeldung), statusCode: status);
        }

        return Results.Json(antwort, statusCode: status);
    }

    private static int StatusFuer(string fehler) => fehler switch
    {
        KeinRecht => StatusCodes.Status403Forbidden,
        Unbekannt => StatusCodes.Status404NotFound,
        "remote.kuerzel-vergeben" or "remote.name-vergeben" or "remote.zu-viele" or Verwendet => StatusCodes.Status409Conflict,
        "remote.kuerzel-ungueltig" or "remote.name-ungueltig" or Basisabweisung.Ungueltig or Basisabweisung.Zugangsdaten => StatusCodes.Status400BadRequest,
        _ => throw new ArgumentOutOfRangeException(nameof(fehler), fehler, "Kein HTTP-Status für diese Abweisung.")
    };

    private sealed record Verwendungsantwort(string Fehler, int Anwendungen);
    private sealed record Zugangsdatenantwort(string Fehler, string Meldung);
    private sealed record RemotelisteAntwort(IReadOnlyList<GitRemote> Remotes);
    private sealed record RemoteKoerper([property: JsonRequired] string Kuerzel, [property: JsonRequired] string Name,
        [property: JsonRequired] string Basis);
}

using System.Text.Json;
using System.Text.Json.Serialization;
using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Remotes;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Anwendungsregister;

internal sealed class Anwendungsendpunkt(Anwendungsauskunft auskunft, AnwendungsregisterPflegen pflege, ZuordnungenSetzen zuordnen)
{
    private const string Pfad = "/api/anwendungen";
    private const string Einzelpfad = Pfad + "/{kuerzel}";
    private const string Unbekannt = "anwendung.unbekannt";
    private const string KeinRecht = "recht.fehlt";
    private const string Kuerzelfehler = "anwendung.kuerzel-ungueltig";
    private const string Verwendet = "anwendung.verwendet";
    private const string Gebunden = "anwendung.gebunden";
    private const string Zuordnungsfehler = "anfrage.ungueltig | " + Kuerzelfehler + " | anwendung.pfad-ungueltig | anwendung.remote-doppelt | " +
        "anwendung.klonquelle-ungueltig | anwendung.remote-unbekannt | anwendung.zuordnungen-zu-viele";
    private const string Zweck = " Die Klon-Adresse ist die Basis des Remotes plus der Pfad der Zuordnung; aufgerufen wird sie als git clone -- <klonAdresse> mit " +
        "dem eigenen Schlüssel des Agenten, kanbanE ruft sie nie auf. Mit API-Key fehlt die Notiz (repository).";
    // Die Grenze der Zuordnungsliste folgt aus den fachlichen Höchstwerten, nicht aus der allgemeinen 16-KiB-Grenze (M3 der Nacharbeit 2):
    // ein Eintrag trägt höchstens remote 8 + pfad 200 (ASCII) + name 60 Codepunkte zu je 12 Byte (ein Nicht-BMP-Zeichen als zwei \uXXXX-Escapes
    // ist der längste Fall; roh sind es höchstens 4) + basis 500 (nur sichtbares ASCII) + Rahmen der fünf Schlüssel mit Anführungszeichen,
    // Doppelpunkten, klonenVon und Komma (rund 80) = 8 + 200 + 720 + 500 + 80 = 1508 Byte; 20 Einträge (Zuordnungsliste.HoechstzahlJeAnwendung)
    // plus {"remotes":[]} (14 Byte) ergeben 30.174 Byte, aufgerundet auf 31.000.
    private const int HoechstgroesseDerListeInByte = 20 * (8 + 200 + 60 * 12 + 500 + 80) + 14 + 826;
    private const string Eingabefehler =
        "anfrage.ungueltig | " + Kuerzelfehler + " | anwendung.name-ungueltig | anwendung.repository-ungueltig";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Pfad, (Func<HttpContext, Task<IResult>>)LiesAsync).Wirkung(Wirkungen.Offen).AuchMitKey()
            .Beschreibe("Listet die registrierten Anwendungen nach Kürzel, je mit Klon-Adresse (klonAdresse) und Zuordnungen (remotes) zu den Git-Remotes." + Zweck)
            .Produces<AnwendungslisteAntwort>();
        app.MapGet(Einzelpfad, (Func<HttpContext, string, Task<IResult>>)LiesEineAsync).Wirkung(Wirkungen.Offen).AuchMitKey()
            .Beschreibe("Liest eine Anwendung mit Klon-Adresse (klonAdresse) und Zuordnungen (remotes)." + Zweck)
            .Produces<Anwendungsansicht>().Fehler(400, Kuerzelfehler).Fehler(404, Unbekannt);
        app.MapPut(Einzelpfad + "/remotes", (Func<HttpContext, string, Task<IResult>>)SetzeRemotesAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Ersetzt als Superadmin mit Sitzung alle Zuordnungen einer Anwendung zu Git-Remotes in einer Transaktion: je Eintrag das Kürzel des Remotes, " +
                "der Pfad und klonenVon; höchstens ein Pfad je Remote, bei mindestens einem Eintrag genau eine Klonquelle, eine leere Liste ist gültig. " +
                "Optional nennt ein Eintrag zusammen name und basis des Remotes, wie der Absender sie gelesen hat; trifft das Kürzel heute einen anderen Remote, " +
                "kommt 409 anwendung.remote-geaendert und nichts wird gespeichert." + Zweck)
            .BeschreibeKoerper<ZuordnungenKoerper>().Produces<Anwendungsansicht>()
            .Fehler(400, Zuordnungsfehler).Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich").Fehler(404, Unbekannt)
            .Fehler(409, "anwendung.remote-geaendert").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        BeschreibeSchreibkoerper(app.MapPost(Pfad, (Func<HttpContext, Task<IResult>>)LegeAnAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Trägt als Superadmin eine Anwendung ein; auch frühere Kürzel bleiben vergeben.")
                .BeschreibeKoerper<AnwendungAnlegenKoerper>().Produces<Anwendung>(201))
            .Fehler(409, "anwendung.kuerzel-vergeben | anwendung.name-vergeben | anwendung.zu-viele");
        BeschreibeSchreibkoerper(app.MapPut(Einzelpfad, AendereAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Ändert als Superadmin Name und Repository-Text einer Anwendung.")
                .BeschreibeKoerper<AnwendungAendernKoerper>().Produces<Anwendung>())
            .Fehler(404, Unbekannt).Fehler(409, "anwendung.name-vergeben");
        app.MapDelete(Einzelpfad, EntferneAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Entfernt als Superadmin eine Anwendung aus dem Register.")
            .Produces(204).Fehler(400, Kuerzelfehler).Fehler(403, KeinRecht).Fehler(404, Unbekannt).Fehler(409, Verwendet + " | " + Gebunden);
    }

    private static RouteHandlerBuilder BeschreibeSchreibkoerper(RouteHandlerBuilder route) =>
        route.Fehler(400, Eingabefehler).Fehler(403, KeinRecht)
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");

    private async Task<IResult> LiesAsync(HttpContext kontext)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var anwendungen = await auskunft.LiesAnsichtenAsync(kontext.RequestAborted);
        kontext.Response.Headers.CacheControl = "no-cache";
        kontext.Response.Headers.Vary = "Cookie";
        if (DarfNotizSehen(benutzer))
        {
            return Results.Ok(new AnwendungslisteAntwort(anwendungen));
        }

        return Results.Ok(new SchluesselListeAntwort([.. anwendungen.Select(FuerKey)]));
    }

    private async Task<IResult> LiesEineAsync(HttpContext kontext, string kuerzel)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await auskunft.LiesAnsichtAsync(kuerzel, kontext.RequestAborted);
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Abweisen(kontext, fehler, StatusFuer(fehler));
        }

        kontext.Response.Headers.CacheControl = "no-cache";
        kontext.Response.Headers.Vary = "Cookie";
        if (DarfNotizSehen(benutzer))
        {
            return Results.Ok(ergebnis.Anwendung);
        }

        return Results.Ok(FuerKey(ergebnis.Anwendung!));
    }

    // Die Notiz (Repository-Text) hat keine Zugangsdaten-Regel und kann ein altes Passwort tragen: sie geht nur an die Sitzung. Ein Key, auch ein
    // unbekannter Zugang, bekommt sie nie (PO 2026-12-03, Angriffsmatrix I0202 E1, L3); es gibt keinen Zweig, der auf die Sitzung fällt.
    private static bool DarfNotizSehen(AngemeldeterBenutzer benutzer) => benutzer.Zugang == Zugangsart.Sitzung;

    private static SchluesselAnwendung FuerKey(Anwendungsansicht ansicht) =>
        new(ansicht.Kuerzel, ansicht.Name, ansicht.KlonAdresse, ansicht.Remotes);

    private async Task<IResult> SetzeRemotesAsync(HttpContext kontext, string kuerzel)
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

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseDerListeInByte);
        if (inhalt is null)
        {
            return Abweisen(kontext, "anfrage.zu-gross", StatusCodes.Status413PayloadTooLarge);
        }

        var liste = LiesZuordnungen(inhalt);
        if (liste is null)
        {
            return Abweisen(kontext, "anfrage.ungueltig", StatusCodes.Status400BadRequest);
        }

        var ergebnis = await zuordnen.SetzeAsync(benutzer, kuerzel, liste, kontext.RequestAborted);
        if (ergebnis.Fehlercode is { } fehler)
        {
            return Abweisen(kontext, fehler, StatusFuer(fehler));
        }

        return Results.Ok(ergebnis.Anwendung);
    }

    // Genau ein Feld „remotes“ mit einer Liste; jeder Eintrag ein Objekt mit den drei Feldern, jedes einmal und vom richtigen Typ, dazu entweder
    // keinem oder beiden Feldern name und basis (der gesehene Stand des Remotes); ein doppelter Schlüssel zählt als zusätzliches Feld. Die Regeln über die Liste und die Werte prüft der Interactor, bevor er die Datenbank berührt.
    private static List<Zuordnungseingabe>? LiesZuordnungen(byte[] inhalt)
    {
        using var objekt = Jsonanfrage.LiesObjekt(inhalt);
        if (objekt is null)
        {
            return null;
        }

        var hatNurDasFeld = objekt.RootElement.EnumerateObject().Count() == 1;
        var hatListe = objekt.RootElement.TryGetProperty("remotes", out var feld) && feld.ValueKind == JsonValueKind.Array;
        if (!hatNurDasFeld || !hatListe)
        {
            return null;
        }

        var liste = new List<Zuordnungseingabe>();
        foreach (var eintrag in feld.EnumerateArray())
        {
            var zuordnung = LiesEintrag(eintrag);
            if (zuordnung is null)
            {
                return null;
            }

            liste.Add(zuordnung);
        }

        return liste;
    }

    private static Zuordnungseingabe? LiesEintrag(JsonElement eintrag)
    {
        var felder = eintrag.ValueKind == JsonValueKind.Object ? eintrag.EnumerateObject().Count() : 0;
        var hatErlaubteFeldzahl = felder is 3 or 5;
        if (!hatErlaubteFeldzahl)
        {
            return null;
        }

        var gesehen = LiesGesehenen(eintrag, felder == 5);
        if (felder == 5 && gesehen is null)
        {
            return null;
        }

        var hatRemote = eintrag.TryGetProperty("remote", out var remote) && remote.ValueKind == JsonValueKind.String;
        var hatPfad = eintrag.TryGetProperty("pfad", out var pfad) && pfad.ValueKind == JsonValueKind.String;
        var hatKlonquelle = eintrag.TryGetProperty("klonenVon", out var klon) && klon.ValueKind is JsonValueKind.True or JsonValueKind.False;
        if (!hatRemote || !hatPfad || !hatKlonquelle)
        {
            return null;
        }

        return new Zuordnungseingabe(remote.GetString()!, pfad.GetString()!, klon.GetBoolean(), gesehen);
    }

    private static Remotestand? LiesGesehenen(JsonElement eintrag, bool erwartet)
    {
        if (!erwartet)
        {
            return null;
        }

        var hatName = eintrag.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String;
        var hatBasis = eintrag.TryGetProperty("basis", out var basis) && basis.ValueKind == JsonValueKind.String;
        if (!hatName || !hatBasis)
        {
            return null;
        }

        return new Remotestand(name.GetString()!, basis.GetString()!);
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
            return Abweisen(kontext, fehler, StatusFuer(fehler), ergebnis.Aufgaben, ergebnis.Boards, ergebnis.Archiviert);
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
        "anwendung.kuerzel-vergeben" or "anwendung.name-vergeben" or "anwendung.zu-viele" or Verwendet or Gebunden or "anwendung.remote-geaendert" => StatusCodes.Status409Conflict,
        Kuerzelfehler or "anwendung.name-ungueltig" or "anwendung.repository-ungueltig" or "anwendung.pfad-ungueltig" or "anwendung.remote-doppelt" or
            "anwendung.klonquelle-ungueltig" or "anwendung.remote-unbekannt" or "anwendung.zuordnungen-zu-viele" => StatusCodes.Status400BadRequest,
        _ => throw new ArgumentOutOfRangeException(nameof(fehler), fehler, "Kein HTTP-Status für diese Abweisung.")
    };

    // Bei anwendung.verwendet nennt der Rumpf die Zahl der Aufgaben, die die Anwendung als Herkunft haben (PO #108).
    private static IResult Abweisen(HttpContext kontext, string fehler, int status, int? aufgaben = null, int? boards = null, int? archiviert = null)
    {
        Log.Information("anwendung.abgewiesen grund={Grund}", fehler);
        var antwort = Abweisung.Merke(kontext, fehler);
        if (boards is int aktive && archiviert is int archivierte)
        {
            return Results.Json(new Bindungsantwort(antwort.Fehler, aktive, archivierte), statusCode: status);
        }

        if (aufgaben is int zahl)
        {
            return Results.Json(new Verwendungsantwort(antwort.Fehler, zahl), statusCode: status);
        }

        return Results.Json(antwort, statusCode: status);
    }

    private sealed record Verwendungsantwort(string Fehler, int Aufgaben);
    private sealed record Bindungsantwort(string Fehler, int Boards, int Archiviert);
    private sealed record AnwendungslisteAntwort(IReadOnlyList<Anwendungsansicht> Anwendungen);
    private sealed record SchluesselListeAntwort(IReadOnlyList<SchluesselAnwendung> Anwendungen);
    private sealed record SchluesselAnwendung(string Kuerzel, string Name, string? KlonAdresse, IReadOnlyList<Zuordnung> Remotes);
    private sealed record ZuordnungenKoerper([property: JsonRequired] IReadOnlyList<ZuordnungKoerper> Remotes);
    private sealed record ZuordnungKoerper([property: JsonRequired] string Remote, [property: JsonRequired] string Pfad,
        [property: JsonRequired] bool KlonenVon, string? Name = null, string? Basis = null);
    private sealed record AnwendungAnlegenKoerper([property: JsonRequired] string Kuerzel,
        [property: JsonRequired] string Name, string? Repository = null);
    private sealed record AnwendungAendernKoerper([property: JsonRequired] string Name, string? Repository = null);
}

using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Nummernkreiszuordnung;
using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Protokoll;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Nummernkreise;

// Dünner Adapter (A00109, ADR-0061): alle Wege nur für den Superadmin mit Sitzung — kein .AuchMitKey(), ein Key bekommt 403 vor dem Weg (Angriffsmatrix I0025 R3).
// Reihenfolge am Weg: Recht → Typ (415) → Größe (413) → JSON-Form (400) → Fachlogik; „Recht vor Existenz“ heißt, dass kein anderer Benutzer etwas über Boards und Kreise erfährt.
internal sealed class Nummernkreisendpunkt(NummernkreisAnlegen anlegen, NummernkreisPraefixBestaetigen bestaetigen, BoardNummernkreisSetzen setzen,
    NummernkreisListeLesen lesen)
{
    internal const string Pfad = "/api/nummernkreise";
    internal const string Einzelpfad = Pfad + "/{praefix}";
    internal const string Zuordnungsroute = "/api/boards/{slug}/nummernkreis";
    private const int HoechsteBoardseite = 100000;
    private const string KeinRecht = "recht.fehlt";
    private const string PraefixUngueltig = "nummernkreis.praefix-ungueltig";
    private const string PraefixVergeben = "nummernkreis.praefix-vergeben";
    private const string PraefixUnveraenderlich = "nummernkreis.praefix-unveraenderlich";
    private const string KreisUnbekannt = "nummernkreis.unbekannt";
    private const string BoardUnbekannt = "board.unbekannt";
    private const string KeinJson = "anfrage.kein-json";
    private const string ZuGross = "anfrage.zu-gross";
    private const string Formfehler = "anfrage.ungueltig";
    private const string SeiteUngueltig = "lesen.seite-ungueltig";
    private const string Zweck = " Ein Präfix hat 2–8 Zeichen aus A–Z und 0–9 und beginnt mit einem Buchstaben; Kleinbuchstaben werden abgewiesen, nie umgedeutet.";

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Pfad, (Func<HttpContext, Task<IResult>>)LiesAsync).Wirkung(Wirkungen.Instanz)
            .Beschreibe("Listet als Superadmin mit Sitzung die globalen Nummernkreise mit Stand, nächster Nummer, der Zahl ihrer Boards und je Kreis höchstens 20 Boards nach Titel; " +
                "seite wählt die Boardseite (ab 1). Die Liste nennt die Titel aller Boards, auch solcher, die kein Benutzer sonst sieht; sie ist nie für einen Key bestimmt.")
            .Abfrage("seite", "Nummer der Boardseite je Kreis, ab 1; Standard 1.")
            .Produces<Nummernkreislisteantwort>()
            .Fehler(400, Formfehler).Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich");
        BeschreibeSchreibkoerper(app.MapPost(Pfad, (Func<HttpContext, Task<IResult>>)LegeAnAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Legt als Superadmin mit Sitzung einen boardübergreifenden Nummernkreis an. Das Präfix ist danach nie änderbar und wird nie wieder vergeben." + Zweck)
                .BeschreibeKoerper<Praefixeingabe>().Produces<Nummernkreisantwort>(201))
            .Fehler(409, PraefixVergeben);
        BeschreibeSchreibkoerper(app.MapPut(Einzelpfad, BestaetigeAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Bestätigt als Superadmin mit Sitzung das Präfix eines Nummernkreises: ein gleiches Präfix antwortet 200 ohne Änderung, ein abweichendes 409, weil ein Präfix nie geändert wird." + Zweck)
                .BeschreibeKoerper<Praefixeingabe>().Produces<Nummernkreisantwort>())
            .Fehler(404, KreisUnbekannt).Fehler(409, PraefixUnveraenderlich);
        BeschreibeSchreibkoerper(app.MapPut(Zuordnungsroute, StelleUmAsync).Wirkung(Wirkungen.Instanz)
                .Beschreibe("Stellt als Superadmin mit Sitzung ein Board auf einen Nummernkreis: kreis ist das Präfix eines globalen Kreises oder genau eigen für den eigenen Kreis des Boards. " +
                    "Die Umstellung wirkt auf Aufgaben, deren Anlegen danach beginnt; vorhandene Aufgaben behalten ihre Nummer, der Zähler eines Kreises wird nie zurückgesetzt.")
                .BeschreibeKoerper<Kreiseingabe>().Produces<Kreisantwort>())
            .Fehler(404, BoardUnbekannt + " | " + KreisUnbekannt);
    }

    // Jede Abweisung auf diesen Wegen schreibt genau eine Zeile mit Methode und Grund, nie mit Text der Anfrage (Leitplanke 11).
    public static void ProtokolliereAbweisung(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            await weiter(kontext);
            var istKreisweg = kontext.Request.Path.StartsWithSegments(Pfad, StringComparison.OrdinalIgnoreCase);
            if (istKreisweg && Abweisung.GrundVon(kontext) is { } grund)
            {
                Log.Information("nummernkreis.abgewiesen methode={Methode} grund={Grund}", Methodenfeld.Standard(kontext.Request.Method), grund.Replace('.', '-'));
            }
        });
    }

    private static RouteHandlerBuilder BeschreibeSchreibkoerper(RouteHandlerBuilder route) =>
        route.Fehler(400, Formfehler + " | " + PraefixUngueltig).Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich")
            .Fehler(413, ZuGross).Fehler(415, KeinJson);

    private async Task<IResult> LiesAsync(HttpContext kontext)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var darfPflegen = Instanzrecht.DarfNummernkreisePflegen(benutzer);
        if (!darfPflegen)
        {
            return Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden);
        }

        var hatNurErlaubteSchluessel = kontext.Request.Query.Keys.All(schluessel => string.Equals(schluessel, "seite", StringComparison.Ordinal));
        if (!hatNurErlaubteSchluessel)
        {
            return Abweisen(kontext, Formfehler, StatusCodes.Status400BadRequest);
        }

        var seite = LiesBoardseite(kontext.Request.Query);
        if (seite is null)
        {
            return Abweisen(kontext, SeiteUngueltig, StatusCodes.Status400BadRequest);
        }

        var liste = await lesen.AusfuehrenAsync(benutzer, seite.Value, kontext.RequestAborted);
        return Results.Ok(Nummernkreislisteantwort.Aus(liste, seite.Value));
    }

    // Nur der Schlüssel „seite“, höchstens einmal, als positive ganze Zahl bis 100000 in kanonischer Schreibweise; alles andere ist ein Formfehler, nie die ganze Liste.
    private static int? LiesBoardseite(IQueryCollection abfrage)
    {
        var seite = Ziffernspanne.Lies(Abfragewert.Aus(abfrage["seite"]), vorgabe: 1, kleinste: 1, groesste: HoechsteBoardseite);
        if (seite is null)
        {
            return null;
        }

        return (int)seite.Value;
    }

    private async Task<IResult> LegeAnAsync(HttpContext kontext)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var (abweisung, koerper) = await PrueferechtUndKoerperAsync(kontext, benutzer);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var praefix = LiesText(koerper!, "praefix");
        if (praefix is null)
        {
            return Abweisen(kontext, Formfehler, StatusCodes.Status400BadRequest);
        }

        var anlage = await anlegen.AusfuehrenAsync(benutzer, praefix, kontext.RequestAborted);
        return anlage.Ausgang switch
        {
            Nummernkreisanlageausgang.Angelegt => Results.Json(Nummernkreisantwort.Aus(anlage.Kreis!), statusCode: StatusCodes.Status201Created),
            Nummernkreisanlageausgang.PraefixUngueltig => Abweisen(kontext, PraefixUngueltig, StatusCodes.Status400BadRequest),
            Nummernkreisanlageausgang.PraefixVergeben => Abweisen(kontext, PraefixVergeben, StatusCodes.Status409Conflict),
            Nummernkreisanlageausgang.KeinRecht => Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden),
            _ => throw new ArgumentOutOfRangeException(nameof(anlage), anlage.Ausgang, "Kein HTTP-Status für diesen Ausgang.")
        };
    }

    private async Task<IResult> BestaetigeAsync(HttpContext kontext, string praefix)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var (abweisung, koerper) = await PrueferechtUndKoerperAsync(kontext, benutzer);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var praefixImKoerper = LiesText(koerper!, "praefix");
        if (praefixImKoerper is null)
        {
            return Abweisen(kontext, Formfehler, StatusCodes.Status400BadRequest);
        }

        var (ausgang, kreis) = await bestaetigen.AusfuehrenAsync(benutzer, praefix, praefixImKoerper, kontext.RequestAborted);
        return ausgang switch
        {
            Praefixbestaetigung.Gleich => Results.Ok(Nummernkreisantwort.Aus(kreis!)),
            Praefixbestaetigung.PraefixUngueltig => Abweisen(kontext, PraefixUngueltig, StatusCodes.Status400BadRequest),
            Praefixbestaetigung.KreisUnbekannt => Abweisen(kontext, KreisUnbekannt, StatusCodes.Status404NotFound),
            Praefixbestaetigung.Unveraenderlich => Abweisen(kontext, PraefixUnveraenderlich, StatusCodes.Status409Conflict),
            Praefixbestaetigung.KeinRecht => Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden),
            _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Kein HTTP-Status für diesen Ausgang.")
        };
    }

    private async Task<IResult> StelleUmAsync(HttpContext kontext, string slug)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var (abweisung, koerper) = await PrueferechtUndKoerperAsync(kontext, benutzer);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var kreis = LiesText(koerper!, "kreis");
        if (kreis is null)
        {
            return Abweisen(kontext, Formfehler, StatusCodes.Status400BadRequest);
        }

        var zuordnung = await setzen.AusfuehrenAsync(benutzer, slug, kreis, kontext.RequestAborted);
        return zuordnung.Ausgang switch
        {
            Kreiszuordnungsausgang.Gesetzt or Kreiszuordnungsausgang.Unveraendert => Results.Ok(Kreisantwort.Aus(zuordnung.Kreis!)),
            Kreiszuordnungsausgang.BoardUnbekannt => Abweisen(kontext, BoardUnbekannt, StatusCodes.Status404NotFound),
            Kreiszuordnungsausgang.KreisUnbekannt => Abweisen(kontext, KreisUnbekannt, StatusCodes.Status404NotFound),
            Kreiszuordnungsausgang.KeinRecht => Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden),
            _ => throw new ArgumentOutOfRangeException(nameof(zuordnung), zuordnung.Ausgang, "Kein HTTP-Status für diesen Ausgang.")
        };
    }

    // Recht, Typ, Größe in genau dieser Reihenfolge; erst danach wird gelesen und die Form geprüft. Gibt die Abweisung oder den gelesenen Körper zurück.
    private static async Task<(IResult? Abweisung, byte[]? Koerper)> PrueferechtUndKoerperAsync(HttpContext kontext, AngemeldeterBenutzer benutzer)
    {
        var darfPflegen = Instanzrecht.DarfNummernkreisePflegen(benutzer);
        if (!darfPflegen)
        {
            return (Abweisen(kontext, KeinRecht, StatusCodes.Status403Forbidden), null);
        }

        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return (Abweisen(kontext, KeinJson, StatusCodes.Status415UnsupportedMediaType), null);
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (inhalt is null)
        {
            return (Abweisen(kontext, ZuGross, StatusCodes.Status413PayloadTooLarge), null);
        }

        return (null, inhalt);
    }

    // Genau ein Textfeld mit diesem Namen: ein weiteres, ein doppeltes oder ein falsch getyptes Feld und jede andere JSON-Form ist ein Formfehler.
    private static string? LiesText(byte[] inhalt, string feldname)
    {
        using var objekt = Jsonanfrage.LiesObjekt(inhalt);
        if (objekt is null)
        {
            return null;
        }

        var hatGenauEinFeld = objekt.RootElement.EnumerateObject().Count() == 1;
        var text = Jsonanfrage.Textfeld(objekt, feldname);
        if (!hatGenauEinFeld || text is null)
        {
            return null;
        }

        return text;
    }

    private static IResult Abweisen(HttpContext kontext, string fehler, int status) =>
        Results.Json(Abweisung.Merke(kontext, fehler), statusCode: status);

    internal sealed record Praefixeingabe(string Praefix);

    internal sealed record Kreiseingabe(string Kreis);
}

internal sealed record Nummernkreisantwort(string Praefix, long Letzte, long Naechste)
{
    public static Nummernkreisantwort Aus(GlobalerNummernkreis kreis) => new(kreis.Praefix, kreis.Letzte, kreis.Naechste);
}

internal sealed record Nummernkreislisteantwort(IReadOnlyList<Nummernkreislisteantwort.Kreis> Kreise)
{
    public static Nummernkreislisteantwort Aus(Nummernkreisliste liste, int boardseite) =>
        new([.. liste.Kreise.Select(kreis => new Kreis(kreis.Praefix, kreis.Letzte, kreis.Naechste, kreis.BoardZahl,
            [.. kreis.Boards.Select(board => new Board(board.Slug, board.Titel))], kreis.BoardZahl > boardseite * NummernkreisListeLesen.BoardsJeSeite))]);

    internal sealed record Kreis(string Praefix, long Letzte, long Naechste, int BoardZahl, IReadOnlyList<Board> Boards, bool Weitere);

    internal sealed record Board(string Slug, string Titel);
}

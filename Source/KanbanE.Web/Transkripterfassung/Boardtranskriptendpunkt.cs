using System.Text.Json.Serialization;
using System.Text.Unicode;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Protokoll;
using KanbanE.BL.Transkripterfassung;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Transkripterfassung;

// Dünner Adapter (A00106, ADR-0059, ADR-0087): „Transkripte erfassen“ eines Boards. Lesen darf jeder mit Leserecht am Board, auch mit Key; ein Board ohne Leserecht und ein unbekanntes Board antworten
// gleich (404). Wählen (`PUT`) und Zurücksetzen (`DELETE`) nur für Administrator und Superadmin und nur mit Sitzung — beide Wege tragen kein .AuchMitKey(), ein Key bekommt 403 vor Pfad und Board
// (Angriffsmatrix I0082 A2). Reihenfolge der Abweisung: 401 → 403 Sitzung → 404 Board → 403 Recht → (nur PUT) 415 → 413 → 400 Form; Körper höchstens 1 KiB, vor dem Puffern geprüft und vor der Sperre
// der Boardzeile gelesen (E1). `DELETE` liest nie einen Körper. Die Antwort aller drei Verben ist {erfassen, quelle, vorgabe}; Wert, Setzer oder Text aus der Anfrage stehen nie im Protokoll.
internal sealed class Boardtranskriptendpunkt(BoardTranskriptLesen lesen, Transkriptzugang zugang, BoardTranskriptSetzen setzen, BoardTranskriptZuruecksetzen zuruecksetzen)
{
    internal const string Pfad = "/api/boards/{slug}/transkripte";
    private const int HoechstgroesseInByte = 1024;
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string BoardUnbekannt = "board.nicht-gefunden";
    private const string FormUngueltig = "anfrage.ungueltig";
    private const string Verboten = KeinRecht + " | " + SitzungErforderlich;

    public void Bilde(IEndpointRouteBuilder app)
    {
        app.MapGet(Pfad, (HttpContext kontext, string slug) => LiesAsync(kontext, slug)).Wirkung(Wirkungen.BoardLesen).AuchMitKey()
            .Beschreibe("Nennt für ein lesbares Board, ob Transkripte erfasst werden (erfassen), woher der Wert kommt (quelle: vorgabe oder board) und die derzeitige Vorgabe der Instanz (vorgabe): " +
                "der eigene Wert des Boards, sonst die Vorgabe. Ein Board ohne Leserecht und ein unbekanntes Board antworten gleich.")
            .Produces<Boardtranskriptantwort>().Fehler(404, BoardUnbekannt);
        app.MapPut(Pfad, (HttpContext kontext, string slug) => WaehleAsync(kontext, slug)).Wirkung(Wirkungen.BoardAdministrator)
            .Beschreibe("Stellt „Transkripte erfassen“ des Boards als Administrator mit Sitzung auf einen eigenen Wert: erfassen ist genau true oder false. Der eigene Wert gilt bei jeder Vorgabe der Instanz; " +
                "er wirkt nur auf künftig abgelegte Transkripte. Antwort wie beim Lesen.")
            .BeschreibeKoerper<Boardtranskripteingabe>().Produces<Boardtranskriptantwort>()
            .Fehler(400, FormUngueltig).Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt).Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapDelete(Pfad, (HttpContext kontext, string slug) => SetzeZurueckAsync(kontext, slug)).Wirkung(Wirkungen.BoardAdministrator)
            .Beschreibe("Setzt „Transkripte erfassen“ des Boards als Administrator mit Sitzung zurück auf die Vorgabe der Instanz: der eigene Wert entfällt, das Board folgt jedem späteren Wechsel der Vorgabe. " +
                "Ohne Körper; ein mitgesendeter Körper wird nicht gelesen. Antwort wie beim Lesen.")
            .Produces<Boardtranskriptantwort>()
            .Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt);
    }

    private async Task<IResult> LiesAsync(HttpContext kontext, string slug)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var wert = await lesen.LiesAsync(benutzer, slug, kontext.RequestAborted);
        if (wert is null)
        {
            return Results.Json(Abweisung.Merke(kontext, BoardUnbekannt), statusCode: StatusCodes.Status404NotFound);
        }

        return Antworte(kontext, wert);
    }

    private async Task<IResult> WaehleAsync(HttpContext kontext, string slug)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var vorpruefung = await PruefeVorAsync(kontext, benutzer, slug);
        if (vorpruefung.Abweisung is not null)
        {
            return vorpruefung.Abweisung;
        }

        var erlaubt = vorpruefung.Erlaubt!;
        var eingabe = await LiesWahlAsync(kontext, erlaubt.BoardId);
        if (eingabe.Abweisung is not null)
        {
            return eingabe.Abweisung;
        }

        var ergebnis = await setzen.AusfuehrenAsync(benutzer, erlaubt, eingabe.Wahl!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private async Task<IResult> SetzeZurueckAsync(HttpContext kontext, string slug)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var vorpruefung = await PruefeVorAsync(kontext, benutzer, slug);
        if (vorpruefung.Abweisung is not null)
        {
            return vorpruefung.Abweisung;
        }

        // Ein mitgesendeter Körper wird weder gelesen noch gepuffert; der Rest der Verbindung wird nicht weiterverwendet.
        var hatKoerper = kontext.Request.ContentLength is > 0 || kontext.Request.Headers.ContainsKey("Transfer-Encoding");
        if (hatKoerper)
        {
            SchliesseBeiEinsPunktEins(kontext);
        }

        var ergebnis = await zuruecksetzen.AusfuehrenAsync(benutzer, vorpruefung.Erlaubt!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    // Sitzung → Board → Recht, ohne Sperre und vor jedem Körper.
    private async Task<Vorpruefung> PruefeVorAsync(HttpContext kontext, AngemeldeterBenutzer benutzer, string slug)
    {
        if (!Transkriptzugang.HatSitzung(benutzer))
        {
            return Vorpruefung.Mit(WeiseAb(kontext, 403, SitzungErforderlich));
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is Einstellungszugriff.Erlaubt erlaubt)
        {
            return Vorpruefung.Von(erlaubt);
        }

        return Vorpruefung.Mit(WeiseAbNachZugriff(kontext, zugriff));
    }

    // Typ, Größe und Form des Körpers in dieser Reihenfolge, erst nach dem Recht und vor jeder Sperre.
    private static async Task<GelesenWahl> LiesWahlAsync(HttpContext kontext, int boardId)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return GelesenWahl.Mit(WeiseAb(kontext, 415, "anfrage.kein-json", boardId));
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseInByte);
        if (inhalt is null)
        {
            return GelesenWahl.Mit(WeiseAb(kontext, 413, "anfrage.zu-gross", boardId));
        }

        if (!Utf8.IsValid(inhalt))
        {
            return GelesenWahl.Mit(WeiseAb(kontext, 400, FormUngueltig, boardId));
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return GelesenWahl.Mit(WeiseAb(kontext, 400, FormUngueltig, boardId));
        }

        if (Transkriptwahl.Lies(dokument.RootElement) is not Transkriptwahl.An wahl)
        {
            return GelesenWahl.Mit(WeiseAb(kontext, 400, FormUngueltig, boardId));
        }

        return GelesenWahl.Von(wahl);
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Transkriptergebnis ergebnis)
    {
        switch (ergebnis)
        {
            case Transkriptergebnis.Gesetzt gesetzt:
                Log.Information("board.transkripte gesetzt boardId={BoardId} von={Von} nach={Nach} benutzerId={BenutzerId}", gesetzt.BoardId, gesetzt.Alt, gesetzt.Neu, benutzerId);
                return Antworte(kontext, gesetzt.Stand);
            case Transkriptergebnis.Unveraendert unveraendert:
                return Antworte(kontext, unveraendert.Stand);
            case Transkriptergebnis.SitzungErforderlich:
                return WeiseAb(kontext, 403, SitzungErforderlich);
            case Transkriptergebnis.BoardUnbekannt:
                return WeiseAb(kontext, 404, BoardUnbekannt);
            case Transkriptergebnis.KeinRecht verboten:
                return WeiseAb(kontext, 403, KeinRecht, verboten.BoardId);
            default:
                throw new InvalidOperationException("Der Ausgang der Transkript-Handlung ist unbekannt.");
        }
    }

    private static IResult Antworte(HttpContext kontext, WirksamerTranskriptwert wert)
    {
        kontext.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new Boardtranskriptantwort(wert.Erfasst, Quellname(wert.Quelle), wert.Vorgabe));
    }

    private static string Quellname(Transkriptquelle quelle) => quelle switch
    {
        Transkriptquelle.Board => "board",
        Transkriptquelle.Vorgabe => "vorgabe",
        _ => throw new ArgumentOutOfRangeException(nameof(quelle), quelle, null)
    };

    private static IResult WeiseAbNachZugriff(HttpContext kontext, Einstellungszugriff zugriff) => zugriff switch
    {
        Einstellungszugriff.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Einstellungszugriff.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Einstellungszugriff.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Vorprüfung von „Transkripte erfassen“ ist unbekannt.")
    };

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        var antwort = Abweisung.Merke(kontext, grund);
        Protokolliere(kontext, grund, boardId);
        SchliesseBeiEinsPunktEins(kontext);
        return Results.Json(antwort, statusCode: status);
    }

    // Der Grund und die Methode stehen im Protokoll, nie ein Wert und nie Text aus dem Körper.
    private static void Protokolliere(HttpContext kontext, string grund, int? boardId)
    {
        if (boardId is int id)
        {
            Log.Information("board.transkripte abgewiesen methode={Methode} grund={Grund} boardId={BoardId}", Methodenfeld.Standard(kontext.Request.Method), grund, id);
        }
        else
        {
            Log.Information("board.transkripte abgewiesen methode={Methode} grund={Grund}", Methodenfeld.Standard(kontext.Request.Method), grund);
        }
    }

    private static void SchliesseBeiEinsPunktEins(HttpContext kontext)
    {
        var istHttpEinsPunktEins = kontext.Request.Protocol == "HTTP/1.1";
        if (istHttpEinsPunktEins)
        {
            kontext.Response.Headers.Connection = "close";
        }
    }

    private readonly record struct Vorpruefung(Einstellungszugriff.Erlaubt? Erlaubt, IResult? Abweisung)
    {
        public static Vorpruefung Mit(IResult abweisung) => new(null, abweisung);

        public static Vorpruefung Von(Einstellungszugriff.Erlaubt erlaubt) => new(erlaubt, null);
    }

    private readonly record struct GelesenWahl(Transkriptwahl.An? Wahl, IResult? Abweisung)
    {
        public static GelesenWahl Mit(IResult abweisung) => new(null, abweisung);

        public static GelesenWahl Von(Transkriptwahl.An wahl) => new(wahl, null);
    }

    internal sealed record Boardtranskripteingabe([property: JsonRequired] bool Erfassen);
}

internal sealed record Boardtranskriptantwort(bool Erfassen, string Quelle, bool Vorgabe);

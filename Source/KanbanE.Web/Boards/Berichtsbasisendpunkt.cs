using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using KanbanE.BL.Boards.Berichtsbasis;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

// Dünner Adapter der Berichtsbasis eines Boards (A00139, ADR-0085): der Lese-Weg ist für jeden Sichtberechtigten da (auch mit Key); die zwei Schreib-Wege nur für Administrator und Superadmin und
// nur mit Sitzung — kein .AuchMitKey(), ein Key bekommt 403 vor Pfad und Board (Angriffsmatrix I0080 A2). Reihenfolge der Abweisung: 401 → 403 Sitzung → 404 Board → 403 Recht → 415 → 413 → 400 Form
// → 400 Wert → 404 Spalte. Körper höchstens 1 KiB, vor dem Puffern geprüft; weder Datum noch Spalten-Id noch ein Name stehen im Protokoll.
internal static class Berichtsbasisendpunkt
{
    private const int HoechstgroesseInByte = 1024;
    private const string Lesepfad = "/api/boards/{slug}/berichtsbasis";
    private const string RechnenAbPfad = "/api/boards/{slug}/rechnen-ab";
    private const string ErledigtHeisstPfad = "/api/boards/{slug}/erledigt-heisst";
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string BoardUnbekannt = "board.nicht-gefunden";
    private const string SpalteUnbekannt = "spalte.nicht-gefunden";
    private const string Verboten = KeinRecht + " | " + SitzungErforderlich;

    public static void Bilde(IEndpointRouteBuilder app, Berichtsbasiszugang zugang, Boardberichtsbasis lesen, RechnenAbSetzen rechnenAb, ErledigtHeisstSetzen erledigtHeisst)
    {
        app.MapGet(Lesepfad, (HttpContext kontext, string slug) => LiesAsync(kontext, slug, lesen)).AuchMitKey()
            .Beschreibe("Liest, ab wann die Berichte eines sichtbaren Boards rechnen und welche Spalte als erledigt zählt (ohne Wahl die Abschlussspalte, gesetzt = false).")
            .Produces<Berichtsbasisantwort>().Fehler(404, BoardUnbekannt);
        app.MapPut(RechnenAbPfad, (HttpContext kontext, string slug) => SetzeAsync(kontext, slug, zugang, "rechnen-ab", Eingabe.Datum, (benutzer, erlaubt, eingabe, ct) =>
                rechnenAb.AusfuehrenAsync(benutzer, erlaubt, ((Berichtsbasiseingabe.Datum)eingabe).Wert, ct)))
            .Beschreibe("Setzt „Rechnen ab“ (ein Tag JJJJ-MM-TT von 2000-01-01 bis 2100-12-31) oder mit null zurück, als Administrator mit Sitzung. Die Antwort nennt den ganzen Stand.")
            .BeschreibeKoerper<Datumseingabe>().Produces<Berichtsbasisantwort>()
            .Fehler(400, "anfrage.ungueltig | berichtsbasis.datum-ungueltig").Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt)
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapPut(ErledigtHeisstPfad, (HttpContext kontext, string slug) => SetzeAsync(kontext, slug, zugang, "erledigt-heisst", Eingabe.Spalte, (benutzer, erlaubt, eingabe, ct) =>
                erledigtHeisst.AusfuehrenAsync(benutzer, erlaubt, ((Berichtsbasiseingabe.Spalte)eingabe).Id, ct)))
            .Beschreibe("Setzt „Erledigt heißt“ (die Id einer aktiven Spalte des Boards) oder mit null zurück auf die Abschlussspalte, als Administrator mit Sitzung. Die Antwort nennt den ganzen Stand.")
            .BeschreibeKoerper<Spalteneingabe>().Produces<Berichtsbasisantwort>()
            .Fehler(400, "anfrage.ungueltig | berichtsbasis.spalte-ungueltig").Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt + " | " + SpalteUnbekannt)
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string slug, Boardberichtsbasis lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var stand = await lesen.LiesFuerAsync(benutzer, slug, kontext.RequestAborted);
        if (stand is null)
        {
            return WeiseAb(kontext, 404, BoardUnbekannt);
        }

        return Results.Ok(Antwort(stand));
    }

    private static async Task<IResult> SetzeAsync(HttpContext kontext, string slug, Berichtsbasiszugang zugang, string art, Eingabe weg,
        Func<KanbanE.BL.Benutzer.AngemeldeterBenutzer, Einstellungszugriff.Erlaubt, Berichtsbasiseingabe, CancellationToken, Task<Berichtsbasisergebnis>> handlung)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Berichtsbasiszugang.HatSitzung(benutzer))
        {
            return WeiseAb(kontext, 403, SitzungErforderlich);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var eingabe = await LiesEingabeAsync(kontext, weg, erlaubt.BoardId);
        if (eingabe.Abweisung is not null)
        {
            return eingabe.Abweisung;
        }

        var ergebnis = await handlung(benutzer, erlaubt, eingabe.Wert!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, art, ergebnis);
    }

    // Typ, Größe und Form des Körpers in dieser Reihenfolge, erst nach dem Recht und vor jeder Sperre.
    private static async Task<Gelesen> LiesEingabeAsync(HttpContext kontext, Eingabe weg, int boardId)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Gelesen.Mit(WeiseAb(kontext, 415, "anfrage.kein-json", boardId));
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseInByte);
        if (inhalt is null)
        {
            return Gelesen.Mit(WeiseAb(kontext, 413, "anfrage.zu-gross", boardId));
        }

        if (!Utf8.IsValid(inhalt))
        {
            return Gelesen.Mit(WeiseAb(kontext, 400, Berichtsbasiseingabe.FormUngueltig, boardId));
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return Gelesen.Mit(WeiseAb(kontext, 400, Berichtsbasiseingabe.FormUngueltig, boardId));
        }

        var eingabe = weg == Eingabe.Datum ? Berichtsbasiseingabe.LiesDatum(dokument.RootElement) : Berichtsbasiseingabe.LiesSpalte(dokument.RootElement);
        if (eingabe is Berichtsbasiseingabe.Abgewiesen abgewiesen)
        {
            return Gelesen.Mit(WeiseAb(kontext, 400, abgewiesen.Fehlercode, boardId));
        }

        return Gelesen.Von(eingabe);
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, string art, Berichtsbasisergebnis ergebnis)
    {
        switch (ergebnis)
        {
            case Berichtsbasisergebnis.Gesetzt gesetzt:
                Log.Information("board.berichtsbasis-geaendert boardId={BoardId} art={Art} benutzerId={BenutzerId}", gesetzt.BoardId, art, benutzerId);
                return Results.Ok(Antwort(gesetzt.Stand));
            case Berichtsbasisergebnis.Unveraendert unveraendert:
                return Results.Ok(Antwort(unveraendert.Stand));
            case Berichtsbasisergebnis.SitzungErforderlich:
                return WeiseAb(kontext, 403, SitzungErforderlich);
            case Berichtsbasisergebnis.BoardUnbekannt:
                return WeiseAb(kontext, 404, BoardUnbekannt);
            case Berichtsbasisergebnis.KeinRecht verboten:
                return WeiseAb(kontext, 403, KeinRecht, verboten.BoardId);
            case Berichtsbasisergebnis.SpalteUnbekannt unbekannt:
                return WeiseAb(kontext, 404, SpalteUnbekannt, unbekannt.BoardId);
            default:
                throw new InvalidOperationException("Der Ausgang der Berichtsbasis-Handlung ist unbekannt.");
        }
    }

    private static Berichtsbasisantwort Antwort(Berichtsbasisstand stand)
    {
        string? rechnenAb = null;
        if (stand.RechnenAb is DateOnly tag)
        {
            rechnenAb = tag.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return new Berichtsbasisantwort(rechnenAb, new ErledigtHeisstAntwort(stand.ErledigtSpalteId, stand.ErledigtSpalteName, stand.Gesetzt));
    }

    private static IResult WeiseAbNachZugriff(HttpContext kontext, Einstellungszugriff zugriff) => zugriff switch
    {
        Einstellungszugriff.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Einstellungszugriff.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Einstellungszugriff.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Vorprüfung der Berichtsbasis ist unbekannt.")
    };

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        var antwort = Abweisung.Merke(kontext, grund);
        Protokolliere(grund, boardId);
        SchliesseBeiEinsPunktEins(kontext);
        return Results.Json(antwort, statusCode: status);
    }

    // Der Grund steht im Protokoll, nie ein Datum, eine Spalten-Id oder ein Name.
    private static void Protokolliere(string grund, int? boardId)
    {
        if (boardId is int id)
        {
            Log.Information("board.berichtsbasis-abgewiesen grund={Grund} boardId={BoardId}", grund, id);
        }
        else
        {
            Log.Information("board.berichtsbasis-abgewiesen grund={Grund}", grund);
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

    private enum Eingabe
    {
        Datum,
        Spalte
    }

    private readonly record struct Gelesen(Berichtsbasiseingabe? Wert, IResult? Abweisung)
    {
        public static Gelesen Mit(IResult abweisung) => new(null, abweisung);

        public static Gelesen Von(Berichtsbasiseingabe wert) => new(wert, null);
    }

    internal sealed record Datumseingabe([property: JsonRequired] string? Datum);

    internal sealed record Spalteneingabe([property: JsonRequired] int? SpalteId);

    internal sealed record ErledigtHeisstAntwort(int SpalteId, string Name, bool Gesetzt);

    internal sealed record Berichtsbasisantwort(string? RechnenAb, ErledigtHeisstAntwort ErledigtHeisst);
}

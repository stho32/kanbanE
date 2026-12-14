using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Fever;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

// Dünner Adapter der Fever-Einstellungen eines Boards (A00141, ADR-0086): der Lese-Weg ist für jeden Sichtberechtigten da (auch mit Key); der Schreib-Weg `PATCH` nur für Administrator und
// Superadmin und nur mit Sitzung — kein .AuchMitKey(), ein Key bekommt 403 vor Pfad und Board (Angriffsmatrix I0081 A2). Es gibt genau einen Schreibweg: kein PUT, kein DELETE. Reihenfolge der
// Abweisung: 401 → 403 Sitzung → 404 Board → 403 Recht → 415 → 413 → 400 Form → 400 Wert → (unter der Sperre) 400 Zonen. Körper höchstens 1 KiB, vor dem Puffern geprüft, und alle Wertregeln
// laufen vor der Sperre der Boardzeile. Weder Wert noch ein Name aus dem Körper steht im Protokoll oder im Fehler.
internal static class Feverendpunkt
{
    private const int HoechstgroesseInByte = 1024;
    private const string Pfad = "/api/boards/{slug}/fever";
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string BoardUnbekannt = "board.nicht-gefunden";
    private const string Verboten = KeinRecht + " | " + SitzungErforderlich;

    public static void Bilde(IEndpointRouteBuilder app, Feverzugang zugang, Boardfever lesen, FeverSetzen setzen)
    {
        app.MapGet(Pfad, (HttpContext kontext, string slug) => LiesAsync(kontext, slug, lesen)).Wirkung(Wirkungen.BoardLesen).AuchMitKey()
            .Beschreibe("Liest die Fever-Einstellungen eines sichtbaren Boards (Puffer, Perzentil, Wochentage, Zonen, Auflösung, Zieltermin) und in vorgabe, welche Felder der Vorgabe folgen.")
            .Produces<Feverantwort>().Fehler(404, BoardUnbekannt);
        app.MapPatch(Pfad, (HttpContext kontext, string slug) => SetzeAsync(kontext, slug, zugang, setzen)).Wirkung(Wirkungen.BoardAdministrator)
            .Beschreibe("Ändert die genannten Fever-Einstellungen (mindestens ein Feld); ein fehlendes Feld bleibt, null setzt es auf die Vorgabe zurück (Puffer und Zieltermin: nicht gesetzt); "
                + "als Administrator mit Sitzung.")
            .BeschreibeKoerper<Fevereingabebeschreibung>().Produces<Feverantwort>()
            .Fehler(400, "anfrage.ungueltig | fever.puffer-ungueltig | fever.perzentil-ungueltig | fever.wochentage-ungueltig | fever.zonen-ungueltig | fever.aufloesung-ungueltig | fever.zieltermin-ungueltig")
            .Fehler(401, "anmeldung.erforderlich").Fehler(403, Verboten).Fehler(404, BoardUnbekannt).Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string slug, Boardfever lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var stand = await lesen.LiesFuerAsync(benutzer, slug, kontext.RequestAborted);
        if (stand is null)
        {
            return WeiseAb(kontext, 404, BoardUnbekannt);
        }

        return Results.Ok(Antwort(stand));
    }

    private static async Task<IResult> SetzeAsync(HttpContext kontext, string slug, Feverzugang zugang, FeverSetzen setzen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        if (!Feverzugang.HatSitzung(benutzer))
        {
            return WeiseAb(kontext, 403, SitzungErforderlich);
        }

        var zugriff = await zugang.PruefeAsync(benutzer, slug, kontext.RequestAborted);
        if (zugriff is not Einstellungszugriff.Erlaubt erlaubt)
        {
            return WeiseAbNachZugriff(kontext, zugriff);
        }

        var eingabe = await LiesEingabeAsync(kontext, erlaubt.BoardId);
        if (eingabe.Abweisung is not null)
        {
            return eingabe.Abweisung;
        }

        var ergebnis = await setzen.AusfuehrenAsync(benutzer, erlaubt, eingabe.Wert!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    // Typ, Größe und Form des Körpers und alle Werte in dieser Reihenfolge, erst nach dem Recht und vor jeder Sperre.
    private static async Task<Gelesen> LiesEingabeAsync(HttpContext kontext, int boardId)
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
            return Gelesen.Mit(WeiseAb(kontext, 400, Fevereingabe.FormUngueltig, boardId));
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return Gelesen.Mit(WeiseAb(kontext, 400, Fevereingabe.FormUngueltig, boardId));
        }

        var eingabe = Fevereingabe.Lies(dokument.RootElement);
        if (eingabe is Fevereingabe.Abgewiesen abgewiesen)
        {
            return Gelesen.Mit(WeiseAb(kontext, 400, abgewiesen.Fehlercode, boardId));
        }

        return Gelesen.Von(((Fevereingabe.Aenderung)eingabe).Wert);
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Feverergebnis ergebnis)
    {
        switch (ergebnis)
        {
            case Feverergebnis.Gesetzt gesetzt:
                Log.Information("board.fever gesetzt boardId={BoardId} felder={Felder} benutzerId={BenutzerId}", gesetzt.BoardId, string.Join(',', gesetzt.Felder), benutzerId);
                return Results.Ok(Antwort(gesetzt.Stand));
            case Feverergebnis.Unveraendert unveraendert:
                return Results.Ok(Antwort(unveraendert.Stand));
            case Feverergebnis.SitzungErforderlich:
                return WeiseAb(kontext, 403, SitzungErforderlich);
            case Feverergebnis.BoardUnbekannt:
                return WeiseAb(kontext, 404, BoardUnbekannt);
            case Feverergebnis.KeinRecht verboten:
                return WeiseAb(kontext, 403, KeinRecht, verboten.BoardId);
            case Feverergebnis.WertUngueltig ungueltig:
                return WeiseAb(kontext, 400, ungueltig.Fehlercode, ungueltig.BoardId);
            default:
                throw new InvalidOperationException("Der Ausgang der Fever-Handlung ist unbekannt.");
        }
    }

    private static Feverantwort Antwort(Fevereinstellung stand)
    {
        string? zieltermin = null;
        if (stand.Zieltermin is DateOnly tag)
        {
            zieltermin = Fevertermin.Text(tag);
        }

        return new Feverantwort(stand.Puffer, stand.Perzentil, stand.Wochentage, new Zoneantwort(stand.Gelb.Von, stand.Gelb.Bis), new Zoneantwort(stand.Rot.Von, stand.Rot.Bis),
            Feveraufloesung.Wort(stand.AufloesungInTagen), zieltermin, [.. stand.Vorgabe]);
    }

    private static IResult WeiseAbNachZugriff(HttpContext kontext, Einstellungszugriff zugriff) => zugriff switch
    {
        Einstellungszugriff.SitzungErforderlich => WeiseAb(kontext, 403, SitzungErforderlich),
        Einstellungszugriff.BoardUnbekannt => WeiseAb(kontext, 404, BoardUnbekannt),
        Einstellungszugriff.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        _ => throw new InvalidOperationException("Der Ausgang der Vorprüfung der Fever-Einstellungen ist unbekannt.")
    };

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        var antwort = Abweisung.Merke(kontext, grund);
        Protokolliere(grund, boardId);
        SchliesseBeiEinsPunktEins(kontext);
        return Results.Json(antwort, statusCode: status);
    }

    // Der Grund steht im Protokoll, nie ein Wert und nie ein Name aus dem Körper.
    private static void Protokolliere(string grund, int? boardId)
    {
        if (boardId is int id)
        {
            Log.Information("board.fever abgewiesen grund={Grund} boardId={BoardId}", grund, id);
        }
        else
        {
            Log.Information("board.fever abgewiesen grund={Grund}", grund);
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

    private readonly record struct Gelesen(Feveraenderung? Wert, IResult? Abweisung)
    {
        public static Gelesen Mit(IResult abweisung) => new(null, abweisung);

        public static Gelesen Von(Feveraenderung wert) => new(wert, null);
    }

    // Die Beschreibung des Körpers für die Wegliste: kein Feld ist Pflicht (mindestens eines gehört dazu), jedes darf null sein (zurücksetzen).
    internal sealed record Fevereingabebeschreibung(int? Puffer = null, int? Perzentil = null, int? Wochentage = null, Zoneantwort? Gelb = null, Zoneantwort? Rot = null,
        string? Aufloesung = null, string? Zieltermin = null);

    internal sealed record Zoneantwort(int Von, int Bis);

    internal sealed record Feverantwort(int? Puffer, int Perzentil, int Wochentage, Zoneantwort Gelb, Zoneantwort Rot, string Aufloesung, string? Zieltermin, string[] Vorgabe);
}

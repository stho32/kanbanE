using System.Text.Unicode;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00099): nur mit Sitzung (kein .AuchMitKey() bis I0031, kein .AuchBeiPasswortpflicht()); beide Kennungen kommen aus den
// Routenwerten (einmal dekodiert) und werden streng geprüft, nie ein zweites Mal dekodiert (Angriffsmatrix I0104 E2). Reihenfolge nach E1:
// Aufgabenform vor Teilaufgabenform vor Inhaltstyp vor Größe vor Form, alles vor der Datenbank. Kein Weg löscht eine Teilaufgabe (405 bis
// I0198). Das Protokoll nennt Aufgabe, Teilaufgabe, Stand und Länge, nie den Text (Leitplanke 11).
internal static class Teilaufgabenendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/teilaufgaben";
    public const string ElementPfad = "/api/aufgaben/{guid}/teilaufgaben/{id}";
    private const int HoechstgroesseInByte = 16 * 1024;
    private const string Angelegt =
        "teilaufgabe.angelegt aufgabeId={AufgabeId} teilaufgabeId={TeilaufgabeId} version={Version} laenge={Laenge} benutzerId={BenutzerId}";
    private const string Geaendert =
        "teilaufgabe.geaendert aufgabeId={AufgabeId} teilaufgabeId={TeilaufgabeId} version={Version} laenge={Laenge} benutzerId={BenutzerId}";

    public static void Bilde(IEndpointRouteBuilder app, TeilaufgabeAnlegen anlegen, TeilaufgabeAendern aendern)
    {
        Func<HttpContext, string, Task<IResult>> lege = (kontext, guid) => LegeAnAsync(kontext, guid, anlegen);
        Func<HttpContext, string, string, Task<IResult>> aendere = (kontext, guid, id) => AendereAsync(kontext, guid, id, aendern);
        app.MapPost(Pfad, lege)
            .Beschreibe("Hängt eine offene Teilaufgabe (eine Zeile, 1 bis 500 Zeichen) ans Ende einer Aufgabe; höchstens 100 je Aufgabe. Mit id (GUID) "
                + "ist die Anlage wiederholbar: dieselbe Kennung mit demselben Text antwortet 200 ohne Änderung. Der Stand der Aufgabe bleibt.")
            .BeschreibeKoerper<Teilaufgabenanlageeingabe>().Produces<Teilaufgabenantwort>(StatusCodes.Status201Created)
            .Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig | teilaufgabe.ungueltig | teilaufgabe.kennung-ungueltig | teilaufgabe.zu-viele")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden").Fehler(408, "anfrage.zu-langsam").Fehler(409, "teilaufgabe.kennung-vergeben")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
        app.MapPatch(ElementPfad, aendere)
            .Beschreibe("Ändert Text, Haken oder Stelle einer Teilaufgabe: nach ist die Kennung der Teilaufgabe, hinter der sie stehen soll, null heißt an "
                + "den Anfang. Ein fehlendes Feld bleibt; mit version nur, solange der Stand der Teilaufgabe gilt. Der Stand der Aufgabe bleibt.")
            .BeschreibeKoerper<Teilaufgabenaenderungseingabe>().Produces<Teilaufgabenantwort>()
            .Fehler(400, "aufgabe.ungueltig | teilaufgabe.kennung-ungueltig | anfrage.ungueltig | teilaufgabe.ungueltig | erledigt.ungueltig "
                + "| nach.ungueltig | nach.unbekannt | version.ungueltig")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden | teilaufgabe.nicht-gefunden").Fehler(408, "anfrage.zu-langsam")
            .Fehler(409, "teilaufgabe.veraltet").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> LegeAnAsync(HttpContext kontext, string guid, TeilaufgabeAnlegen anlegen)
    {
        var kennung = Aufgabenkennung.Aus(guid);
        if (kennung is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var koerper = await LiesKoerperAsync(kontext);
        if (koerper.Abweisung is IResult abweisung)
        {
            return abweisung;
        }

        var gelesen = Teilaufgabenanfrageleser.LiesAnlage(koerper.Bytes!);
        if (gelesen.Grund is string grund)
        {
            return WeiseAb(kontext, 400, grund);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await anlegen.AusfuehrenAsync(benutzer, kennung, gelesen.Anfrage!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, string guid, string id, TeilaufgabeAendern aendern)
    {
        var kennung = Aufgabenkennung.Aus(guid);
        if (kennung is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var teilaufgabe = Teilaufgabenkennung.Aus(id);
        if (teilaufgabe is null)
        {
            return WeiseAb(kontext, 400, "teilaufgabe.kennung-ungueltig");
        }

        var koerper = await LiesKoerperAsync(kontext);
        if (koerper.Abweisung is IResult abweisung)
        {
            return abweisung;
        }

        var gelesen = Teilaufgabenanfrageleser.LiesAenderung(koerper.Bytes!);
        if (gelesen.Grund is string grund)
        {
            return WeiseAb(kontext, 400, grund);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, kennung, teilaufgabe, gelesen.Anfrage!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    // Inhaltstyp vor Größe vor gültigem Unicode (ADR-0052): bis hierher hängt nichts von der Aufgabe ab.
    private static async Task<Koerperlesung> LiesKoerperAsync(HttpContext kontext)
    {
        var anfrage = kontext.Request;
        var istJson = Jsonanfrage.IstJson(anfrage.ContentType);
        if (!istJson)
        {
            return Koerperlesung.Abgewiesen(WeiseAb(kontext, 415, "anfrage.kein-json"));
        }

        byte[]? bytes;
        try
        {
            bytes = await Jsonanfrage.LiesBegrenztAsync(anfrage, kontext.RequestAborted, HoechstgroesseInByte);
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status400BadRequest)
        {
            return Koerperlesung.Abgewiesen(WeiseAb(kontext, 400, "anfrage.ungueltig"));
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status408RequestTimeout)
        {
            return Koerperlesung.Abgewiesen(WeiseAb(kontext, 408, "anfrage.zu-langsam"));
        }

        if (bytes is null)
        {
            return Koerperlesung.Abgewiesen(WeiseAb(kontext, 413, "anfrage.zu-gross"));
        }

        var istUtf8 = Utf8.IsValid(bytes);
        if (!istUtf8)
        {
            return Koerperlesung.Abgewiesen(WeiseAb(kontext, 400, "anfrage.ungueltig"));
        }

        return new Koerperlesung(bytes, null);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Teilaufgabenergebnis ergebnis) => ergebnis switch
    {
        Teilaufgabenergebnis.Angelegt angelegt => AntworteGeschrieben(benutzer, Angelegt, angelegt.Aufgabe, angelegt.Teilaufgabe, angelegt.Laenge, StatusCodes.Status201Created),
        Teilaufgabenergebnis.Geaendert geaendert => AntworteGeschrieben(benutzer, Geaendert, geaendert.Aufgabe, geaendert.Teilaufgabe, geaendert.Laenge, StatusCodes.Status200OK),
        Teilaufgabenergebnis.Unveraendert unveraendert => Results.Json(Teilaufgabenantwort.Aus(unveraendert.Teilaufgabe), statusCode: StatusCodes.Status200OK),
        Teilaufgabenergebnis.TextUngueltig => WeiseAb(kontext, 400, "teilaufgabe.ungueltig"),
        Teilaufgabenergebnis.ZuVieleTeilaufgaben voll => WeiseAb(kontext, 400, "teilaufgabe.zu-viele", voll.Aufgabe),
        Teilaufgabenergebnis.NachUnbekannt unbekannt => WeiseAb(kontext, 400, "nach.unbekannt", unbekannt.Aufgabe),
        Teilaufgabenergebnis.OhneBearbeitungsrecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Aufgabe),
        Teilaufgabenergebnis.AufgabeNichtGefunden => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Teilaufgabenergebnis.TeilaufgabeNichtGefunden fehlt => WeiseAb(kontext, 404, "teilaufgabe.nicht-gefunden", fehlt.Aufgabe),
        Teilaufgabenergebnis.KennungVergeben vergeben => WeiseAb(kontext, 409, "teilaufgabe.kennung-vergeben", vergeben.Aufgabe),
        Teilaufgabenergebnis.StandVeraltet veraltet => WeiseAb(kontext, 409, "teilaufgabe.veraltet", veraltet.Aufgabe),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Pflegen einer Teilaufgabe.")
    };

    private static IResult AntworteGeschrieben(AngemeldeterBenutzer benutzer, string zeile, Aufgabenkennung aufgabe, Teilaufgabeneintrag teilaufgabe,
        int laenge, int status)
    {
        Log.Information(zeile, aufgabe.Text, teilaufgabe.Kennung, teilaufgabe.Version, laenge, benutzer.Id);
        return Results.Json(Teilaufgabenantwort.Aus(teilaufgabe), statusCode: status);
    }

    // Die Kennung der Aufgabe steht nur in der Zeile, wenn der Benutzer die Aufgabe sehen darf.
    private static IResult WeiseAb(HttpContext kontext, int status, string grund, Aufgabenkennung? sichtbar = null)
    {
        if (sichtbar is not null)
        {
            Log.Information("teilaufgabe.abgewiesen grund={Grund} aufgabeId={AufgabeId}", grund, sichtbar.Text);
        }
        else
        {
            Log.Information("teilaufgabe.abgewiesen grund={Grund}", grund);
        }

        var schliesstDieVerbindung = (status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Koerperlesung(byte[]? Bytes, IResult? Abweisung)
    {
        public static Koerperlesung Abgewiesen(IResult abweisung) => new(null, abweisung);
    }

    private sealed record Teilaufgabenanlageeingabe(string Text, string? Id = null);

    private sealed record Teilaufgabenaenderungseingabe(string? Text = null, bool? Erledigt = null, string? Nach = null, int? Version = null);
}

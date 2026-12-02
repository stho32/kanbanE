using KanbanE.BL.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Microsoft.AspNetCore.Http.Features;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00099, B0540): nur mit Sitzung (kein .AuchMitKey() bis I0031, kein .AuchBeiPasswortpflicht()). Kennung und Element
// kommen aus dem rohen Request-Target, nie aus dem Routenwert (Angriffsmatrix I0108 E2); Reihenfolge nach E1: Kennungsform vor Körper vor
// Element, alles vor der Datenbank. Kein Körper an diesen Wegen. Das Protokoll nennt Aufgabe, Anwendung per Id, Richtung, Stand und
// Länge, nie den Verweis (Leitplanke 11).
internal static class Aufgabenherkunftsendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/herkunft/{element}";
    private const int HoechstgroesseInByte = 16 * 1024;
    private const string Geaendert =
        "aufgabe.herkunft aufgabeId={AufgabeId} anwendungId={AnwendungId} richtung={Richtung} version={Version} laenge={Laenge} benutzerId={BenutzerId}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabenherkunftAendern aendern)
    {
        Func<HttpContext, Task<IResult>> setze = kontext => AendereAsync(kontext, aendern, Aufgabenherkunftsrichtung.Setzen);
        Func<HttpContext, Task<IResult>> entferne = kontext => AendereAsync(kontext, aendern, Aufgabenherkunftsrichtung.Entfernen);
        Beschreibe(app.MapPut(Pfad, setze), "Setzt eine Herkunft {kürzel}:{verweis} an einer Aufgabe; wiederholbar, ein wiederholter Aufruf ändert nichts.");
        Beschreibe(app.MapDelete(Pfad, entferne), "Entfernt eine Herkunft {kürzel}:{verweis} von einer Aufgabe; wiederholbar, ein wiederholter Aufruf ändert nichts.");
    }

    private static void Beschreibe(RouteHandlerBuilder weg, string text)
    {
        weg.Beschreibe(text).Produces<Aufgabenleseantwort>()
            .Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig | herkunft.ungueltig | herkunft.anwendung-unbekannt | herkunft.zu-viele")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden | weg.unbekannt").Fehler(408, "anfrage.zu-langsam")
            .Fehler(413, "anfrage.zu-gross");
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, AufgabenherkunftAendern aendern, Aufgabenherkunftsrichtung richtung)
    {
        var rohziel = kontext.Features.GetRequiredFeature<IHttpRequestFeature>().RawTarget;
        if (Aufgabenherkunftspfad.Zerlege(rohziel) is not Herkunftspfad.Weg weg)
        {
            return WeiseAb(kontext, 404, "weg.unbekannt");
        }

        var kennung = Aufgabenkennung.Aus(weg.Kennung);
        if (kennung is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var koerperfehler = await PruefeLeerenKoerperAsync(kontext);
        if (koerperfehler is not null)
        {
            return koerperfehler;
        }

        if (weg.Element is not string element)
        {
            return WeiseAb(kontext, 400, "herkunft.ungueltig");
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, kennung, element, richtung, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, richtung, ergebnis);
    }

    // Ein Körper hat an diesen Wegen keine Bedeutung: leer gilt, jeder Inhalt ist 400, über 16 KiB 413 ohne Lesen.
    private static async Task<IResult?> PruefeLeerenKoerperAsync(HttpContext kontext)
    {
        byte[]? bytes;
        try
        {
            bytes = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseInByte);
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status400BadRequest)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }
        catch (BadHttpRequestException fehler) when (fehler.StatusCode == StatusCodes.Status408RequestTimeout)
        {
            return WeiseAb(kontext, 408, "anfrage.zu-langsam");
        }

        if (bytes is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross");
        }

        if (bytes.Length > 0)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        return null;
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabenherkunftsrichtung richtung,
        Aufgabenherkunftsergebnis ergebnis) => ergebnis switch
    {
        Aufgabenherkunftsergebnis.HerkunftGeaendert geaendert => AntworteGeaendert(benutzer, richtung, geaendert),
        Aufgabenherkunftsergebnis.HerkunftUnveraendert unveraendert => Results.Ok(Aufgabenleseantwort.Aus(unveraendert.Aufgabe)),
        Aufgabenherkunftsergebnis.HerkunftUngueltig => WeiseAb(kontext, 400, "herkunft.ungueltig"),
        Aufgabenherkunftsergebnis.AnwendungUnbekannt => WeiseAb(kontext, 400, "herkunft.anwendung-unbekannt"),
        Aufgabenherkunftsergebnis.ZuVieleHerkuenfte voll => WeiseAb(kontext, 400, "herkunft.zu-viele", voll.Kennung),
        Aufgabenherkunftsergebnis.HerkunftOhneSichtbareAufgabe => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Aufgabenherkunftsergebnis.OhneBearbeitungsrecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern einer Herkunft.")
    };

    private static IResult AntworteGeaendert(AngemeldeterBenutzer benutzer, Aufgabenherkunftsrichtung richtung,
        Aufgabenherkunftsergebnis.HerkunftGeaendert geaendert)
    {
        var kopf = geaendert.Aufgabe.Kopf;
        Log.Information(Geaendert, kopf.Kennung.Text, geaendert.AnwendungId, Richtungstext(richtung), kopf.Version, geaendert.Laenge, benutzer.Id);
        return Results.Ok(Aufgabenleseantwort.Aus(geaendert.Aufgabe));
    }

    private static string Richtungstext(Aufgabenherkunftsrichtung richtung) => richtung switch
    {
        Aufgabenherkunftsrichtung.Setzen => "gesetzt",
        Aufgabenherkunftsrichtung.Entfernen => "entfernt",
        _ => throw new ArgumentOutOfRangeException(nameof(richtung), richtung, "Unbekannte Richtung.")
    };

    // Die Kennung steht nur in der Zeile, wenn der Benutzer die Aufgabe sehen darf.
    private static IResult WeiseAb(HttpContext kontext, int status, string grund, Aufgabenkennung? sichtbar = null)
    {
        if (sichtbar is not null)
        {
            Log.Information("aufgabe.abgewiesen grund={Grund} aufgabeId={AufgabeId}", grund, sichtbar.Text);
        }
        else
        {
            Log.Information("aufgabe.abgewiesen grund={Grund}", grund);
        }

        var schliesstDieVerbindung = (status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }
}

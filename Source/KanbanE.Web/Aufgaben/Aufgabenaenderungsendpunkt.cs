using System.Text.Json.Serialization;
using System.Text.Unicode;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00099): nur mit Sitzung (kein .AuchMitKey() bis I0031, kein .AuchBeiPasswortpflicht()); Reihenfolge nach E1 der
// Angriffsmatrix I0102: Kennungsform vor Inhaltstyp vor Größe vor Form, alles vor der Datenbank. Das Protokoll nennt Aufgabe, Feld,
// Stand und Länge, nie den Text.
internal static class Aufgabenaenderungsendpunkt
{
    private const string Pfad = "/api/aufgaben/{guid}";
    private const int HoechstgroesseInByte = 256 * 1024;
    private const string Geaendert = "aufgabe.geaendert aufgabeId={AufgabeId} feld={Feld} version={Version} laenge={Laenge} titel_laenge={TitelLaenge} "
        + "labels_anzahl={LabelsAnzahl} labels_laenge={LabelsLaenge} klasseId={KlasseId} benutzerId={BenutzerId}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeAendern aendern)
    {
        Func<HttpContext, string, Task<IResult>> aendereAufgabe = (kontext, guid) => AendereAsync(kontext, guid, aendern);
        app.MapPatch(Pfad, aendereAufgabe)
            .Beschreibe("Ändert Beschreibung, Titel, Klasse (Schlüssel), Labels und Fälligkeit (JJJJ-MM-TT) einer Aufgabe in einem Zug; mit version "
                + "nur, solange der Stand gilt. Ein fehlendes Feld bleibt, null entfernt Klasse, Labels und Fälligkeit.")
            .BeschreibeKoerper<Aenderungseingabe>().Produces<Aufgabenleseantwort>()
            .Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig | beschreibung.ungueltig | beschreibung.zu-lang | version.ungueltig | titel.ungueltig "
                + "| klasse.unbekannt | labels.ungueltig | faellig.ungueltig")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden").Fehler(408, "anfrage.zu-langsam")
            .Fehler(409, "aufgabe.veraltet").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, string guid, AufgabeAendern aendern)
    {
        var kennung = Aufgabenkennung.Aus(guid);
        if (kennung is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var anfrage = kontext.Request;
        var istJson = Jsonanfrage.IstJson(anfrage.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, 415, "anfrage.kein-json");
        }

        byte[]? bytes;
        try
        {
            bytes = await Jsonanfrage.LiesBegrenztAsync(anfrage, kontext.RequestAborted, HoechstgroesseInByte);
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

        var istUtf8 = Utf8.IsValid(bytes);
        if (!istUtf8)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        var gelesen = Aenderungsanfrageleser.Lies(bytes);
        if (gelesen.Grund is string grund)
        {
            return WeiseAb(kontext, 400, grund);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, kennung, gelesen.Anfrage!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Aenderungsergebnis ergebnis) => ergebnis switch
    {
        Aenderungsergebnis.AufgabeGeaendert geaendert => AntworteGeaendert(benutzer, geaendert),
        Aenderungsergebnis.AufgabeUnveraendert unveraendert => Results.Ok(Aufgabenleseantwort.Aus(unveraendert.Aufgabe)),
        Aenderungsergebnis.AenderungUngueltig ungueltig => WeiseAb(kontext, 400, Grundtext(ungueltig.Grund)),
        Aenderungsergebnis.FeldUngueltig ungueltig => WeiseAb(kontext, 400, Feldgrundtext(ungueltig.Grund)),
        Aenderungsergebnis.KlasseUnbekannt unbekannt => WeiseAb(kontext, 400, "klasse.unbekannt", unbekannt.Kennung),
        Aenderungsergebnis.AenderungOhneSichtbareAufgabe => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Aenderungsergebnis.OhneBearbeitungsrecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Kennung),
        Aenderungsergebnis.StandVeraltet veraltet => WeiseAb(kontext, 409, "aufgabe.veraltet", veraltet.Kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern einer Aufgabe.")
    };

    private static string Grundtext(Beschreibungsgrund grund) => grund switch
    {
        Beschreibungsgrund.ZuLang => "beschreibung.zu-lang",
        Beschreibungsgrund.UngueltigesZeichen => "beschreibung.ungueltig",
        _ => throw new InvalidOperationException("Unbekannter Grund einer ungültigen Beschreibung.")
    };

    private static string Feldgrundtext(Feldgrund grund) => grund switch
    {
        Feldgrund.TitelUngueltig => "titel.ungueltig",
        Feldgrund.LabelsUngueltig => "labels.ungueltig",
        Feldgrund.FaelligUngueltig => "faellig.ungueltig",
        _ => throw new InvalidOperationException("Unbekannter Grund eines ungültigen Felds.")
    };

    private static IResult AntworteGeaendert(AngemeldeterBenutzer benutzer, Aenderungsergebnis.AufgabeGeaendert geaendert)
    {
        var kopf = geaendert.Aufgabe.Kopf;
        var mass = geaendert.Mass;
        Log.Information(Geaendert, kopf.Kennung.Text, mass.Felder, kopf.Version, mass.Beschreibungslaenge, mass.Titellaenge, mass.Labelanzahl,
            mass.Labelcodepunkte, mass.KlasseId, benutzer.Id);
        return Results.Ok(Aufgabenleseantwort.Aus(geaendert.Aufgabe));
    }

    // Die Kennung steht nur in der Zeile, wenn der Benutzer die Aufgabe sehen darf.
    private static IResult WeiseAb(HttpContext kontext, int status, string grund, Aufgabenkennung? sichtbar = null)
    {
        if (sichtbar is not null)
        {
            Log.Information("aufgabe.aendern-abgewiesen grund={Grund} aufgabeId={AufgabeId}", grund, sichtbar.Text);
        }
        else
        {
            Log.Information("aufgabe.aendern-abgewiesen grund={Grund}", grund);
        }

        var schliesstDieVerbindung = (status is 408 or 413) && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Aenderungseingabe(string? Beschreibung = null, int? Version = null, string? Titel = null, string? Klasse = null,
        string[]? Labels = null, string? Faellig = null);
}

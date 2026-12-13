using KanbanE.BL.Aufgaben.Aufgabensignale;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00099, B0589): mit Sitzung oder Key (I0031, kein .AuchBeiPasswortpflicht()). Kennung und Schlüssel
// kommen aus den Werten derselben Route, die Kestrel genau einmal dekodiert hat — kein zweites Dekodieren (Angriffsmatrix I0110 E2, P1).
// Reihenfolge nach E1: Kennungsform vor Körper vor Schlüssel, alles vor der Datenbank. Kein Körper an diesen Wegen. Das Protokoll nennt
// Aufgabe, Signal per Id, Richtung und Stand, nie die Bezeichnung (Leitplanke 11).
internal static class Aufgabensignalendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/signale/{schluessel}";
    private const string Geaendert =
        "aufgabe.signal aufgabeId={AufgabeId} signalId={SignalId} richtung={Richtung} version={Version} benutzerId={BenutzerId}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabensignalAendern aendern)
    {
        Func<HttpContext, string, string, Task<IResult>> setze = (kontext, guid, schluessel) =>
            AendereAsync(kontext, guid, schluessel, aendern, Aufgabensignalrichtung.Setzen);
        Func<HttpContext, string, string, Task<IResult>> nimmZurueck = (kontext, guid, schluessel) =>
            AendereAsync(kontext, guid, schluessel, aendern, Aufgabensignalrichtung.Zuruecknehmen);
        Beschreibe(app.MapPut(Pfad, setze).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(), "Setzt ein eingerichtetes Signal an einer Aufgabe; wiederholbar, ein wiederholter Aufruf ändert nichts.");
        Beschreibe(app.MapDelete(Pfad, nimmZurueck).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(),
            "Nimmt ein Signal von einer Aufgabe zurück, auch ein nicht mehr eingerichtetes; wiederholbar, ein wiederholter Aufruf ändert nichts.");
    }

    private static void Beschreibe(RouteHandlerBuilder weg, string text)
    {
        weg.Beschreibe(text).Produces<Aufgabenleseantwort>()
            .Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig | signal.schluessel-ungueltig | signal.eingebaut | signal.unbekannt | signal.zu-viele")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden").Fehler(408, "anfrage.zu-langsam").Fehler(413, "anfrage.zu-gross");
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, string guid, string schluessel, AufgabensignalAendern aendern,
        Aufgabensignalrichtung richtung)
    {
        var kennung = Aufgabenkennung.Aus(guid);
        if (kennung is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var koerperfehler = await Leerkoerper.PruefeAsync(kontext);
        if (koerperfehler is not null)
        {
            return WeiseAb(kontext, koerperfehler.Status, koerperfehler.Grund);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, kennung, schluessel, richtung, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, richtung, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabensignalrichtung richtung,
        Aufgabensignalergebnis ergebnis) => ergebnis switch
    {
        Aufgabensignalergebnis.SignalGeaendert geaendert => AntworteGeaendert(benutzer, richtung, geaendert),
        Aufgabensignalergebnis.SignalUnveraendert unveraendert => Results.Ok(Aufgabenleseantwort.Aus(unveraendert.Aufgabe)),
        Aufgabensignalergebnis.SchluesselUngueltig => WeiseAb(kontext, 400, "signal.schluessel-ungueltig"),
        Aufgabensignalergebnis.SignalEingebaut => WeiseAb(kontext, 400, "signal.eingebaut"),
        Aufgabensignalergebnis.SignalUnbekannt => WeiseAb(kontext, 400, "signal.unbekannt"),
        Aufgabensignalergebnis.ZuVieleSignale voll => WeiseAb(kontext, 400, "signal.zu-viele", voll.Kennung),
        Aufgabensignalergebnis.SignalOhneSichtbareAufgabe => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Aufgabensignalergebnis.OhneBearbeitungsrecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern eines Signals.")
    };

    private static IResult AntworteGeaendert(AngemeldeterBenutzer benutzer, Aufgabensignalrichtung richtung, Aufgabensignalergebnis.SignalGeaendert geaendert)
    {
        var kopf = geaendert.Aufgabe.Kopf;
        Log.Information(Geaendert, kopf.Kennung.Text, geaendert.SignalId, Richtungstext(richtung), kopf.Version, benutzer.Id);
        return Results.Ok(Aufgabenleseantwort.Aus(geaendert.Aufgabe));
    }

    private static string Richtungstext(Aufgabensignalrichtung richtung) => richtung switch
    {
        Aufgabensignalrichtung.Setzen => "gesetzt",
        Aufgabensignalrichtung.Zuruecknehmen => "zurueckgenommen",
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

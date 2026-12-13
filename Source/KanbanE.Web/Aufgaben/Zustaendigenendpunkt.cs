using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Zustaendige;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Personen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00099, B0942): mit Sitzung oder Key (I0031, kein .AuchBeiPasswortpflicht()). Kennung und Kürzel
// kommen aus den Werten derselben Route, die Kestrel genau einmal dekodiert hat — kein zweites Dekodieren (Angriffsmatrix I0106 P1, P7).
// Reihenfolge nach E1: Kennungsform vor Kürzelform vor Körper vor Interactor, alles vor der Datenbank — die Form hängt nicht von der
// Aufgabe ab und verrät nichts. Kein Körper an diesen Wegen. Das Protokoll nennt Aufgabe, Person per Id, Richtung und Stand, nie Name
// oder Kürzel (Leitplanke 11).
internal static class Zustaendigenendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/zustaendige/{kuerzel}";
    private const string Geaendert =
        "aufgabe.zustaendige aufgabeId={AufgabeId} personId={PersonId} richtung={Richtung} version={Version} benutzerId={BenutzerId}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeZustaendigeAendern aendern)
    {
        Func<HttpContext, string, string, Task<IResult>> setze = (kontext, guid, kuerzel) =>
            AendereAsync(kontext, guid, kuerzel, aendern, Zustaendigenrichtung.Setzen);
        Func<HttpContext, string, string, Task<IResult>> entferne = (kontext, guid, kuerzel) =>
            AendereAsync(kontext, guid, kuerzel, aendern, Zustaendigenrichtung.Entfernen);
        Beschreibe(app.MapPut(Pfad, setze).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(), "Macht eine Person an einer Aufgabe zuständig; wiederholbar, ein wiederholter Aufruf ändert nichts.");
        Beschreibe(app.MapDelete(Pfad, entferne).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(),
            "Entfernt eine Person von den Zuständigen einer Aufgabe, auch eine stillgelegte und die letzte; wiederholbar, ein wiederholter Aufruf ändert nichts.");
    }

    private static void Beschreibe(RouteHandlerBuilder weg, string text)
    {
        weg.Beschreibe(text).Produces<Aufgabenleseantwort>()
            .Fehler(400, "aufgabe.ungueltig | zustaendige.ungueltig | anfrage.ungueltig | zustaendige.unbekannt | zustaendige.stillgelegt | zustaendige.zu-viele")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden").Fehler(408, "anfrage.zu-langsam").Fehler(413, "anfrage.zu-gross");
    }

    private static async Task<IResult> AendereAsync(HttpContext kontext, string guid, string kuerzel, AufgabeZustaendigeAendern aendern,
        Zustaendigenrichtung richtung)
    {
        var kennung = Aufgabenkennung.Aus(guid);
        if (kennung is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var hatKeineKuerzelform = !Kuerzelregel.IstGueltig(kuerzel);
        if (hatKeineKuerzelform)
        {
            return WeiseAb(kontext, 400, "zustaendige.ungueltig");
        }

        var koerperfehler = await Leerkoerper.PruefeAsync(kontext);
        if (koerperfehler is not null)
        {
            return WeiseAb(kontext, koerperfehler.Status, koerperfehler.Grund);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await aendern.AusfuehrenAsync(benutzer, kennung, kuerzel, richtung, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, richtung, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Zustaendigenrichtung richtung,
        Zustaendigenergebnis ergebnis) => ergebnis switch
    {
        Zustaendigenergebnis.ZustaendigeGeaendert geaendert => AntworteGeaendert(benutzer, richtung, geaendert),
        Zustaendigenergebnis.ZustaendigeUnveraendert unveraendert => Results.Ok(Aufgabenleseantwort.Aus(unveraendert.Aufgabe)),
        Zustaendigenergebnis.KuerzelUngueltig => WeiseAb(kontext, 400, "zustaendige.ungueltig"),
        Zustaendigenergebnis.PersonUnbekannt unbekannt => WeiseAb(kontext, 400, "zustaendige.unbekannt", unbekannt.Kennung),
        Zustaendigenergebnis.PersonStillgelegt stillgelegt => WeiseAb(kontext, 400, "zustaendige.stillgelegt", stillgelegt.Kennung),
        Zustaendigenergebnis.ZuVieleZustaendige voll => WeiseAb(kontext, 400, "zustaendige.zu-viele", voll.Kennung),
        Zustaendigenergebnis.ZustaendigeOhneSichtbareAufgabe => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Zustaendigenergebnis.OhneBearbeitungsrecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern der Zuständigen.")
    };

    private static IResult AntworteGeaendert(AngemeldeterBenutzer benutzer, Zustaendigenrichtung richtung, Zustaendigenergebnis.ZustaendigeGeaendert geaendert)
    {
        var kopf = geaendert.Aufgabe.Kopf;
        Log.Information(Geaendert, kopf.Kennung.Text, geaendert.PersonId, Richtungstext(richtung), kopf.Version, benutzer.Id);
        return Results.Ok(Aufgabenleseantwort.Aus(geaendert.Aufgabe));
    }

    private static string Richtungstext(Zustaendigenrichtung richtung) => richtung switch
    {
        Zustaendigenrichtung.Setzen => "gesetzt",
        Zustaendigenrichtung.Entfernen => "entfernt",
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

using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00104, ADR-0056): mit Sitzung oder Key (I0031, kein .AuchBeiPasswortpflicht()); beide Kennungen kommen aus den Routenwerten
// (einmal dekodiert) und werden streng geprüft. Reihenfolge wie an den Teilaufgabenwegen: Aufgabenform vor Teilaufgabenform vor Inhaltstyp vor Größe vor
// Unicode vor Form, alles vor der Datenbank; die Körpergrenze ist 1 KiB (er trägt nur Slug, Stand und Spalte). Das Protokoll nennt Kennungen, nie Text, Titel
// oder den gesendeten Slug (Leitplanke 11; Angriffsmatrix I0229 H6).
internal static class Teilaufgabenausgliederungsendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern";
    internal const int HoechstgroesseInByte = 1024;
    private const string Ausgegliedert = "teilaufgabe.ausgegliedert aufgabeId={AufgabeId} teilaufgabeId={TeilaufgabeId} neueAufgabeId={NeueAufgabeId} boardId={BoardId} benutzerId={BenutzerId}";

    public static void Bilde(IEndpointRouteBuilder app, TeilaufgabeAusgliedern ausgliedern)
    {
        Func<HttpContext, string, string, Task<IResult>> handler = (kontext, guid, id) => AusgliederAsync(kontext, guid, id, ausgliedern);
        app.MapPost(Pfad, handler).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey()
            .Beschreibe("Gliedert eine Teilaufgabe als eigene Aufgabe auf einem Board der Aufgabe aus: der Text wird Titel (über 200 Zeichen gekürzt, der volle Text wird "
                + "Beschreibung), Klasse und Labels kommen von der Quelle, sonst nichts; die neue Aufgabe steht oben in der ersten oder der gewählten Spalte. Die Teilaufgabe "
                + "verschwindet, ihre Historie nennt die neue Aufgabe. Version ist Pflicht (der Weg ist nicht umkehrbar), ein Wiederholen nach Erfolg ergibt 404. Alles oder nichts.")
            .BeschreibeKoerper<Ausgliederungseingabe>().Produces<Aufgabenantwort>(StatusCodes.Status201Created)
            .Fehler(400, "aufgabe.ungueltig | teilaufgabe.kennung-ungueltig | anfrage.ungueltig | board.fehlt | version.ungueltig | spalte.ungueltig | teilaufgabe.ungueltig")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden | board.nicht-gefunden | teilaufgabe.nicht-gefunden")
            .Fehler(409, "teilaufgabe.veraltet").Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> AusgliederAsync(HttpContext kontext, string guid, string id, TeilaufgabeAusgliedern ausgliedern)
    {
        var quelle = Aufgabenkennung.Aus(guid);
        if (quelle is null)
        {
            return Teilaufgabenendpunkt.WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var teilaufgabe = Teilaufgabenkennung.Aus(id);
        if (teilaufgabe is null)
        {
            return Teilaufgabenendpunkt.WeiseAb(kontext, 400, "teilaufgabe.kennung-ungueltig");
        }

        var koerper = await Teilaufgabenendpunkt.LiesKoerperAsync(kontext, HoechstgroesseInByte);
        if (koerper.Abweisung is IResult abweisung)
        {
            return abweisung;
        }

        var gelesen = Ausgliederungsanfrageleser.Lies(koerper.Bytes!);
        if (gelesen.Grund is string grund)
        {
            return Teilaufgabenendpunkt.WeiseAb(kontext, 400, grund);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await ausgliedern.AusfuehrenAsync(benutzer, quelle, teilaufgabe, gelesen.Anfrage!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Ausgliederungsergebnis ergebnis) => ergebnis switch
    {
        Ausgliederungsergebnis.Ausgegliedert ausgegliedert => AntworteAusgegliedert(benutzer, ausgegliedert),
        Ausgliederungsergebnis.TextUngueltig text => Teilaufgabenendpunkt.WeiseAb(kontext, 400, "teilaufgabe.ungueltig", text.Quelle),
        Ausgliederungsergebnis.UnzulaessigeSpalte spalte => Teilaufgabenendpunkt.WeiseAb(kontext, 400, "spalte.ungueltig", spalte.Quelle),
        Ausgliederungsergebnis.OhneBearbeitungsrecht verboten => Teilaufgabenendpunkt.WeiseAb(kontext, 403, "recht.fehlt", verboten.Quelle),
        Ausgliederungsergebnis.AufgabeNichtGefunden => Teilaufgabenendpunkt.WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Ausgliederungsergebnis.BoardNichtGefunden kein => Teilaufgabenendpunkt.WeiseAb(kontext, 404, "board.nicht-gefunden", kein.Quelle),
        Ausgliederungsergebnis.TeilaufgabeNichtGefunden fehlt => Teilaufgabenendpunkt.WeiseAb(kontext, 404, "teilaufgabe.nicht-gefunden", fehlt.Quelle),
        Ausgliederungsergebnis.Veraltet veraltet => Teilaufgabenendpunkt.WeiseAb(kontext, 409, "teilaufgabe.veraltet", veraltet.Quelle),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ausgliedern einer Teilaufgabe.")
    };

    private static IResult AntworteAusgegliedert(AngemeldeterBenutzer benutzer, Ausgliederungsergebnis.Ausgegliedert ausgegliedert)
    {
        var aufgabe = ausgegliedert.Aufgabe;
        Log.Information(Ausgegliedert, ausgegliedert.Quelle.Text, ausgegliedert.Teilaufgabe, aufgabe.Id, aufgabe.BoardId, benutzer.Id);
        return Results.Json(Aufgabenantwort.Aus(aufgabe), statusCode: StatusCodes.Status201Created);
    }

    private sealed record Ausgliederungseingabe(string Board, int Version, int? Spalte = null);
}

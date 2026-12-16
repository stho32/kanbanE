using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter: mit Sitzung oder Key (I0031, kein .AuchBeiPasswortpflicht()); die Kennung kommt als Text,
// damit eine andere Form 400 statt 404 bekommt. Unbekannt und nicht sichtbar antworten mit derselben Konstante.
// Das Protokoll nennt Benutzer, Aufgabe und Ergebnis, nie den Titel.
internal static class Aufgabenleseendpunkt
{
    private const string Pfad = "/api/aufgaben/{guid}";
    private const string GrundUngueltig = "aufgabe.ungueltig";
    private const string GrundNichtGefunden = "aufgabe.nicht-gefunden";
    private const string Gelesen = "aufgabe.gelesen benutzerId={BenutzerId} aufgabeId={AufgabeId} ergebnis={Ergebnis} zugang={Zugang} abfragen={Abfragen}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeLesen lesen)
    {
        Func<HttpContext, string, Task<IResult>> liesAufgabe = (kontext, guid) => LiesAsync(kontext, guid, lesen);
        app.MapGet(Pfad, liesAufgabe).Wirkung(Wirkungen.AufgabeLesen).AuchMitKey()
            .Beschreibe("Liest eine sichtbare Aufgabe über ihre GUID oder ihre Nummer im eigenen Kreis (slug%23nr). Das Feld nummer nennt den Kreis nur für Leser, die das Board des Kreises sehen, sonst ist es null, und die Rautenform eines Kreises, den der Leser nicht sieht, antwortet 404 wie für einen unbekannten Kreis.")
            .Produces<Aufgabenleseantwort>().Fehler(400, GrundUngueltig).Fehler(404, GrundNichtGefunden);
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string guid, AufgabeLesen lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, guid, kontext.RequestAborted);
        return ergebnis switch
        {
            Aufgabenleseergebnis.AufgabeGelesen gelesen => AntworteMitAufgabe(benutzer, gelesen),
            Aufgabenleseergebnis.KeineSichtbareAufgabe nichtGefunden => AntworteNichtGefunden(kontext, benutzer, nichtGefunden),
            Aufgabenleseergebnis.UngueltigeAufgabenkennung => Results.BadRequest(Abweisung.Merke(kontext, GrundUngueltig)),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens einer Aufgabe ist unbekannt.")
        };
    }

    private static IResult AntworteMitAufgabe(AngemeldeterBenutzer benutzer, Aufgabenleseergebnis.AufgabeGelesen gelesen)
    {
        Log.Information(Gelesen, benutzer.Id, gelesen.Aufgabe.Kopf.Kennung.Text, "gelesen", Anmeldepflicht.Zugangstext(benutzer.Zugang),
            gelesen.Lesemass.Abfragen);
        return Results.Ok(Aufgabenleseantwort.Aus(gelesen.Aufgabe));
    }

    private static IResult AntworteNichtGefunden(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabenleseergebnis.KeineSichtbareAufgabe nichtGefunden)
    {
        Log.Information(Gelesen, benutzer.Id, nichtGefunden.Kennung?.Text, "nicht-gefunden", Anmeldepflicht.Zugangstext(benutzer.Zugang),
            nichtGefunden.Lesemass.Abfragen);
        return Results.Json(Abweisung.Merke(kontext, GrundNichtGefunden), statusCode: StatusCodes.Status404NotFound);
    }
}

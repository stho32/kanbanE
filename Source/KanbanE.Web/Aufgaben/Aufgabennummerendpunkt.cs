using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter: `GET /api/aufgaben/{kreis}/{nummer}` (ADR-0097 Entscheidung 4) liest dasselbe Aufgabenbild wie `GET /api/aufgaben/{guid}`, Byte für Byte. Falsch geformt: 400
// `aufgabe.ungueltig`; ein Kreis ohne Aufgabe, eine Nummer ohne Aufgabe und eine nicht sichtbare Aufgabe antworten gleich mit 404 `aufgabe.nicht-gefunden`.
// Kreis und Nummer stehen nie im Protokoll: Pfadfeld macht aus dem Pfad die Vorlage `/api/aufgaben/{kreis}/{nummer}`.
internal static class Aufgabennummerendpunkt
{
    private const string Pfad = "/api/aufgaben/{kreis}/{nummer}";
    private const string GrundUngueltig = "aufgabe.ungueltig";
    private const string GrundNichtGefunden = "aufgabe.nicht-gefunden";
    private const string Gelesen = "aufgabe.gelesen benutzerId={BenutzerId} aufgabeId={AufgabeId} ergebnis={Ergebnis} zugang={Zugang} abfragen={Abfragen}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeLesen lesen)
    {
        Func<HttpContext, string, string, Task<IResult>> liesAufgabe = (kontext, kreis, nummer) => LiesAsync(kontext, kreis, nummer, lesen);
        app.MapGet(Pfad, liesAufgabe).Wirkung(Wirkungen.AufgabeLesen).AuchMitKey()
            .Beschreibe("Liest eine sichtbare Aufgabe über den Kreis ihrer Nummer (Slug eines eigenen Kreises oder Präfix eines globalen) und die Nummer. Das Feld nummer nennt den Kreis nur für Leser, die das Board des Kreises sehen; für jeden anderen Kreis antwortet der Weg 404 wie für einen unbekannten Kreis.")
            .Produces<Aufgabenleseantwort>().Fehler(400, GrundUngueltig).Fehler(404, GrundNichtGefunden);
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string kreis, string nummer, AufgabeLesen lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, kreis, nummer, kontext.RequestAborted);
        return ergebnis switch
        {
            Aufgabenleseergebnis.AufgabeGelesen gelesen => AntworteMitAufgabe(benutzer, gelesen),
            Aufgabenleseergebnis.KeineSichtbareAufgabe nichtGefunden => AntworteNichtGefunden(kontext, benutzer, nichtGefunden),
            Aufgabenleseergebnis.UngueltigeAufgabenkennung => Results.BadRequest(Abweisung.Merke(kontext, GrundUngueltig)),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens einer Aufgabe über Kreis und Nummer ist unbekannt.")
        };
    }

    private static IResult AntworteMitAufgabe(AngemeldeterBenutzer benutzer, Aufgabenleseergebnis.AufgabeGelesen gelesen)
    {
        Log.Information(Gelesen, benutzer.Id, gelesen.Aufgabe.Kopf.Kennung.Text, "gelesen", Anmeldepflicht.Zugangstext(benutzer.Zugang), gelesen.Lesemass.Abfragen);
        return Results.Ok(Aufgabenleseantwort.Aus(gelesen.Aufgabe));
    }

    private static IResult AntworteNichtGefunden(HttpContext kontext, AngemeldeterBenutzer benutzer, Aufgabenleseergebnis.KeineSichtbareAufgabe nichtGefunden)
    {
        Log.Information(Gelesen, benutzer.Id, nichtGefunden.Kennung?.Text, "nicht-gefunden", Anmeldepflicht.Zugangstext(benutzer.Zugang), nichtGefunden.Lesemass.Abfragen);
        return Results.Json(Abweisung.Merke(kontext, GrundNichtGefunden), statusCode: StatusCodes.Status404NotFound);
    }
}

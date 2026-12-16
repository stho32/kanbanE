using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Verlauf;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (ADR-0121, A00180): `GET /api/aufgaben/{guid}/verlauf` mit Sitzung oder Key. Reihenfolge der Abweisungen: 401 (Anmeldepflicht) → `aufgabe.ungueltig` → `verlauf.ungueltig` → 404 `aufgabe.nicht-gefunden`
// (für unbekannt und unsichtbar byte-gleich) → 200. Die Form der Abfrage hängt nur am Wert, nie an Recht oder Sicht; der Cursor ist nur eine Schranke im Pfad der Aufgabe. `Cache-Control: no-store` setzt
// die Anmeldepflicht vor jeder Antwort unter /api. Das Protokoll nennt Aufgabe, Benutzer, anzahl und limit, nie einen Wert.
internal static class Verlaufendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/verlauf";
    private const string GrundAufgabeUngueltig = "aufgabe.ungueltig";
    private const string GrundVerlaufUngueltig = "verlauf.ungueltig";
    private const string GrundNichtGefunden = "aufgabe.nicht-gefunden";
    private const string Gelesen = "aufgabe.verlauf-gelesen aufgabeId={AufgabeId} benutzerId={BenutzerId} anzahl={Anzahl} limit={Limit}";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeVerlaufLesen lesen)
    {
        Func<HttpContext, string, Task<IResult>> liesVerlauf = (kontext, guid) => LiesAsync(kontext, guid, lesen);
        app.MapGet(Pfad, liesVerlauf).Wirkung(Wirkungen.AufgabeLesen).AuchMitKey()
            .Beschreibe("Liest den Verlauf einer Aufgabe, neueste zuerst: wer wann was getan hat, seitenweise. Je Eintrag art, zeitpunkt, nachgetragen, wer, ueber und die Felder seiner Art "
                + "(alt und neu bei einer Änderung, bei der Beschreibung nur die Länge). Bewegungen auf einem Board, das der Aufrufer nicht sieht, stehen anonym als aufgabe.bewegt-anonym ohne Ort; "
                + "anzahl ist die Gesamtzahl, weiter der Cursor der nächsten Seite und fehlt auf der letzten.")
            .Abfragezahl("limit", "1 bis 100 Einträge je Seite (Vorgabe 50).")
            .Abfrage("nach", "Cursor aus weiter der vorigen Seite.")
            .Produces<Aufgabenverlaufsantwort>()
            .Fehler(400, "aufgabe.ungueltig | verlauf.ungueltig")
            .Fehler(404, GrundNichtGefunden);
    }

    private static async Task<IResult> LiesAsync(HttpContext kontext, string guid, AufgabeVerlaufLesen lesen)
    {
        var kennung = Aufgabenkennung.Aus(guid);
        if (kennung is null)
        {
            return Abgewiesen(kontext, 400, GrundAufgabeUngueltig);
        }

        var wahl = Verlaufswahl.Aus(Abfragewerte.Aus(kontext.Request.QueryString));
        if (wahl is null)
        {
            return Abgewiesen(kontext, 400, GrundVerlaufUngueltig);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await lesen.AusfuehrenAsync(benutzer, kennung, wahl, kontext.RequestAborted);
        return ergebnis switch
        {
            Aufgabenverlaufsergebnis.VerlaufGelesen gelesen => Antworte(benutzer.Id, gelesen),
            Aufgabenverlaufsergebnis.VerlaufOhneSichtbareAufgabe => Abgewiesen(kontext, 404, GrundNichtGefunden),
            _ => throw new InvalidOperationException("Der Ausgang des Lesens des Verlaufs ist unbekannt.")
        };
    }

    private static IResult Antworte(int benutzerId, Aufgabenverlaufsergebnis.VerlaufGelesen gelesen)
    {
        Log.Information(Gelesen, gelesen.Kennung.Text, benutzerId, gelesen.Seite.Anzahl, gelesen.Limit);
        return Results.Ok(Aufgabenverlaufsantwort.Aus(gelesen.Seite));
    }

    private static IResult Abgewiesen(HttpContext kontext, int status, string grund) =>
        Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
}

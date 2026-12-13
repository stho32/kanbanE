using System.Text;
using KanbanE.BL.Aufgaben.Fortschritt;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

internal static class Aufgabenfortschrittsendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/fortschritt";
    private const int Koerpergrenze = 4 * 1024;
    private const string Geschrieben = "aufgabe.fortschritt aufgabeId={AufgabeId} prozent={Prozent} kurzstatusLaenge={KurzstatusLaenge} ergebnis={Ergebnis}";
    private const string Formfehler = "aufgabe.ungueltig | anfrage.ungueltig";

    public static void Bilde(IEndpointRouteBuilder app, AufgabeFortschrittSetzen setzen, AufgabeFortschrittLoeschen loeschen)
    {
        Func<HttpContext, string, Task<IResult>> setze = (kontext, guid) => SetzeAsync(kontext, guid, setzen);
        Func<HttpContext, string, Task<IResult>> entferne = (kontext, guid) => EntferneAsync(kontext, guid, loeschen);
        Beschreibe(app.MapPut(Pfad, setze).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(),
            "Ersetzt den Fortschritt vollständig: prozent (ganzzahlig, 0 bis 100) und kurzstatus (einzeilig, 1 bis 120 Codepunkte "
            + "nach NFC und Trimmen). Mindestens eine Angabe, höchstens 4 KiB. Unveränderte Stände behalten den Setzzeitpunkt.",
            Formfehler + " | fortschritt.prozent-ungueltig | fortschritt.kurzstatus-ungueltig | fortschritt.leer")
            .BeschreibeKoerper<Fortschrittseingabe>().Produces<Fortschrittsantwort>().Fehler(415, "anfrage.kein-json");
        Beschreibe(app.MapDelete(Pfad, entferne).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey(), "Entfernt den Fortschritt der Aufgabe, auch wenn keiner gesetzt ist. Ohne Körper.", Formfehler)
            .Produces(StatusCodes.Status204NoContent);
    }

    private static RouteHandlerBuilder Beschreibe(RouteHandlerBuilder weg, string text, string formfehler) =>
        weg.Beschreibe(text).Fehler(400, formfehler).Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden")
            .Fehler(408, "anfrage.zu-langsam").Fehler(413, "anfrage.zu-gross");

    private static async Task<IResult> SetzeAsync(HttpContext kontext, string guid, AufgabeFortschrittSetzen fortschritt)
    {
        var aufgabe = Aufgabenkennung.Aus(guid);
        if (aufgabe is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, 415, "anfrage.kein-json");
        }

        var bytes = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, Koerpergrenze);
        if (bytes is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross");
        }

        var gelesen = Fortschrittspruefung.Lies(bytes);
        if (gelesen.Fehler is string fehler)
        {
            return WeiseAb(kontext, 400, fehler);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await fortschritt.AusfuehrenAsync(benutzer, aufgabe, gelesen.Anfrage!, kontext.RequestAborted);
        return Beantworte(kontext, aufgabe, ergebnis);
    }

    private static async Task<IResult> EntferneAsync(HttpContext kontext, string guid, AufgabeFortschrittLoeschen fortschritt)
    {
        var aufgabe = Aufgabenkennung.Aus(guid);
        if (aufgabe is null)
        {
            return WeiseAb(kontext, 400, "aufgabe.ungueltig");
        }

        var bytes = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, Koerpergrenze);
        if (bytes is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross");
        }

        if (bytes.Length != 0)
        {
            return WeiseAb(kontext, 400, "anfrage.ungueltig");
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await fortschritt.AusfuehrenAsync(benutzer, aufgabe, kontext.RequestAborted);
        return Beantworte(kontext, aufgabe, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, Aufgabenkennung aufgabe, Fortschrittsergebnis ergebnis) => ergebnis switch
    {
        Fortschrittsergebnis.Gesetzt gesetzt => AntworteMitStand(aufgabe, gesetzt.Bild, "gesetzt"),
        Fortschrittsergebnis.Geloescht => AntworteOhneStand(aufgabe, "entfernt"),
        Fortschrittsergebnis.Unveraendert { Bild: { } bild } => AntworteMitStand(aufgabe, bild, "unveraendert"),
        Fortschrittsergebnis.Unveraendert => AntworteOhneStand(aufgabe, "unveraendert"),
        Fortschrittsergebnis.NichtGefunden => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Fortschrittsergebnis.OhneBearbeitungsrecht => WeiseAb(kontext, 403, "recht.fehlt"),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Schreiben des Fortschritts.")
    };

    private static IResult AntworteMitStand(Aufgabenkennung aufgabe, Fortschrittsbild bild, string ergebnis)
    {
        var laenge = 0;
        if (bild.Kurzstatus is not null)
        {
            laenge = bild.Kurzstatus.EnumerateRunes().Count();
        }

        Log.Information(Geschrieben, aufgabe.Text, bild.Prozent, laenge, ergebnis);
        return Results.Ok(new Fortschrittsantwort(bild));
    }

    private static IResult AntworteOhneStand(Aufgabenkennung aufgabe, string ergebnis)
    {
        Log.Information(Geschrieben, aufgabe.Text, null, 0, ergebnis);
        return Results.NoContent();
    }

    private static IResult WeiseAb(HttpContext kontext, int status, string grund)
    {
        var schliesstDieVerbindung = status == 413 && kontext.Request.Protocol == "HTTP/1.1";
        if (schliesstDieVerbindung)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Fortschrittsantwort(Fortschrittsbild Fortschritt);
    private sealed record Fortschrittseingabe(int? Prozent = null, string? Kurzstatus = null);
}

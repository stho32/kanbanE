using System.Text.Unicode;
using KanbanE.BL.Aufgaben.Commits;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter (A00147, B1408): mit Sitzung oder Key (I0031, kein .AuchBeiPasswortpflicht()). Reihenfolge nach der Angriffsmatrix I0122 R11, R12: Kennungsform vor
// Inhaltstyp vor Größe (64 KiB, 65 536 Byte, abgewiesen vor dem Puffern) vor Unicode; alles Weitere entscheidet der Interactor. Das Protokoll nennt Aufgabe, Zahlen und
// Benutzer, nie Hash, Kürzel oder Körper (Leitplanke 11).
internal static class Aufgabencommitsendpunkt
{
    public const string Pfad = "/api/aufgaben/{guid}/commits";
    public const int HoechstgroesseInByte = 64 * 1024;
    private const string Hinterlegt = "aufgabe.commits aufgabeId={AufgabeId} angefragt={Angefragt} neu={Neu} uebersprungen={Uebersprungen} benutzerId={BenutzerId}";

    public static void Bilde(IEndpointRouteBuilder app, CommitsHinterlegen hinterlegen)
    {
        Func<HttpContext, string, Task<IResult>> hinterlege = (kontext, guid) => HinterlegeAsync(kontext, guid, hinterlegen);
        app.MapPost(Pfad, hinterlege).Wirkung(Wirkungen.AufgabeBearbeiten).AuchMitKey()
            .Beschreibe("Hinterlegt 1 bis 500 Commit-Verweise {kürzel}:{hash} (Hash 7 bis 64 Zeichen aus 0-9a-f, klein, wie geliefert) an einer Aufgabe, alles oder nichts: "
                + "ein Fehler lässt nichts stehen. Wiederholbar: ein Verweis, dessen Hash Präfix eines vorhandenen derselben Anwendung ist oder umgekehrt, gilt als schon da. "
                + "Höchstens 500 je Aufgabe. Der Stand der Aufgabe bleibt; die Antwort ist die Aufgabe.")
            .BeschreibeKoerper<Commitseingabe>().Produces<Aufgabenleseantwort>()
            .Fehler(400, "aufgabe.ungueltig | anfrage.ungueltig | commits.ungueltig | commits.zu-viele | commits.anwendung-unbekannt")
            .Fehler(403, "recht.fehlt").Fehler(404, "aufgabe.nicht-gefunden").Fehler(408, "anfrage.zu-langsam").Fehler(413, "anfrage.zu-gross")
            .Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> HinterlegeAsync(HttpContext kontext, string guid, CommitsHinterlegen hinterlegen)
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

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await hinterlegen.AusfuehrenAsync(benutzer, kennung, koerper.Bytes!, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    // Inhaltstyp vor Größe vor gültigem Unicode (ADR-0052): bis hierher hängt nichts von der Aufgabe ab.
    private static async Task<Koerper> LiesKoerperAsync(HttpContext kontext)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return Koerper.Abgewiesen(WeiseAb(kontext, 415, "anfrage.kein-json"));
        }

        var bytes = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseInByte);
        if (bytes is null)
        {
            return Koerper.Abgewiesen(WeiseAb(kontext, 413, "anfrage.zu-gross"));
        }

        var istUtf8 = Utf8.IsValid(bytes);
        if (!istUtf8)
        {
            return Koerper.Abgewiesen(WeiseAb(kontext, 400, "anfrage.ungueltig"));
        }

        return new Koerper(bytes, null);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Commitsergebnis ergebnis) => ergebnis switch
    {
        Commitsergebnis.Hinterlegt hinterlegt => AntworteHinterlegt(benutzer, hinterlegt),
        Commitsergebnis.Unveraendert unveraendert => Results.Ok(Aufgabenleseantwort.Aus(unveraendert.Aufgabe)),
        Commitsergebnis.AnfrageUngueltig => WeiseAb(kontext, 400, "anfrage.ungueltig"),
        Commitsergebnis.CommitsUngueltig => WeiseAb(kontext, 400, "commits.ungueltig"),
        Commitsergebnis.ZuVieleImAufruf => WeiseAb(kontext, 400, "commits.zu-viele"),
        Commitsergebnis.AnwendungUnbekannt => WeiseAb(kontext, 400, "commits.anwendung-unbekannt"),
        Commitsergebnis.ZuVieleAnDerAufgabe voll => WeiseAb(kontext, 400, "commits.zu-viele", voll.Kennung),
        Commitsergebnis.NichtGefunden => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden"),
        Commitsergebnis.OhneBearbeitungsrecht verboten => WeiseAb(kontext, 403, "recht.fehlt", verboten.Kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Hinterlegen von Commit-Verweisen.")
    };

    private static IResult AntworteHinterlegt(AngemeldeterBenutzer benutzer, Commitsergebnis.Hinterlegt hinterlegt)
    {
        Log.Information(Hinterlegt, hinterlegt.Aufgabe.Kopf.Kennung.Text, hinterlegt.Angefragt, hinterlegt.Neue, hinterlegt.Uebersprungen, benutzer.Id);
        return Results.Ok(Aufgabenleseantwort.Aus(hinterlegt.Aufgabe));
    }

    // Die Kennung der Aufgabe steht nur in der Zeile, wenn der Benutzer die Aufgabe sehen darf.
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

    private sealed record Koerper(byte[]? Bytes, IResult? Abweisung)
    {
        public static Koerper Abgewiesen(IResult abweisung) => new(null, abweisung);
    }

    private sealed record Commitseingabe(IReadOnlyList<string> Commits);
}

using System.Text.Json.Serialization;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Bewegen;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

internal static class Bewegungsendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app, KarteBewegen bewegen)
    {
        Func<HttpContext, string, Task<IResult>> handler = (kontext, slug) => BewegeAsync(kontext, slug, bewegen);
        app.MapPost(Pfadfeld.Bewegungsroute, handler).Wirkung(Wirkungen.BoardBearbeitenMitNachtrag).AuchMitKey().Beschreibe("Bewegt eine Karte innerhalb eines bearbeitbaren Boards an ihren Zielplatz.")
            .BeschreibeKoerper<Bewegungseingabe>().Produces<Bewegungsantwort>()
            .Fehler(400, "anfrage.ungueltig | aufgabe.ungueltig | spalte.ungueltig | index.ungueltig | zeitpunkt.ungueltig | zeitpunkt.zukunft | zeitpunkt.zu-frueh")
            .Fehler(403, "recht.fehlt | zeitpunkt.recht-fehlt").Fehler(404, "board.nicht-gefunden | aufgabe.nicht-gefunden").Fehler(409, "zeitpunkt.vor-verlauf")
            .Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> BewegeAsync(HttpContext kontext, string slug, KarteBewegen bewegen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return await WeiseFruehAbAsync(kontext, bewegen, benutzer, slug, StatusCodes.Status415UnsupportedMediaType, "anfrage.kein-json");
        }

        var bytes = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted);
        if (bytes is null)
        {
            return await WeiseFruehAbAsync(kontext, bewegen, benutzer, slug, StatusCodes.Status413PayloadTooLarge, "anfrage.zu-gross");
        }

        using var dokument = Jsonanfrage.LiesObjektMitNachtrag(bytes);
        if (dokument is null)
        {
            return await WeiseFruehAbAsync(kontext, bewegen, benutzer, slug, StatusCodes.Status400BadRequest, "anfrage.ungueltig");
        }

        var ergebnis = await bewegen.AusfuehrenAsync(benutzer, slug, dokument.RootElement, kontext.RequestAborted);
        return Beantworte(kontext, benutzer, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, AngemeldeterBenutzer benutzer, Bewegungsergebnis ergebnis) => ergebnis switch
    {
        Bewegungsergebnis.Bewegt bewegt => AntworteMitBewegung(benutzer, bewegt),
        Bewegungsergebnis.UngueltigeForm ungueltig => WeiseAb(kontext, 400, ungueltig.Grund, ungueltig.BoardId),
        Bewegungsergebnis.ZugOhneSichtbaresBoard => WeiseAb(kontext, 404, "board.nicht-gefunden"),
        Bewegungsergebnis.ZugOhneBearbeitungsrecht ohneRecht => WeiseAb(kontext, 403, "recht.fehlt", ohneRecht.BoardId, ohneRecht.Aufgabe),
        Bewegungsergebnis.ZugOhneNachtragsrecht ohneRecht => WeiseAb(kontext, 403, Nachtragscodes.RechtFehlt, ohneRecht.BoardId, ohneRecht.Aufgabe),
        Bewegungsergebnis.ZugMitAbgewiesenemZeitpunkt zeit => WeiseAb(kontext, 400, zeit.Grund, zeit.BoardId, zeit.Aufgabe),
        Bewegungsergebnis.ZugVorDemVerlauf vorVerlauf => WeiseAb(kontext, 409, Nachtragscodes.VorVerlauf, vorVerlauf.BoardId, vorVerlauf.Aufgabe),
        Bewegungsergebnis.ZugInUnzulaessigeSpalte spalte => WeiseAb(kontext, 400, "spalte.ungueltig", spalte.BoardId, spalte.Aufgabe),
        Bewegungsergebnis.AufgabeNichtGefunden fehlt => WeiseAb(kontext, 404, "aufgabe.nicht-gefunden", fehlt.BoardId, fehlt.Aufgabe),
        _ => throw new InvalidOperationException("Unbekannter Ausgang eines Kartenzugs.")
    };

    private static IResult AntworteMitBewegung(AngemeldeterBenutzer benutzer, Bewegungsergebnis.Bewegt ergebnis)
    {
        Log.Information("aufgabe.bewegen boardId={BoardId} aufgabeId={AufgabeId} vonSpalteId={VonSpalteId} nachSpalteId={NachSpalteId} bewegt={Bewegt}",
            ergebnis.BoardId, ergebnis.Aufgabe, ergebnis.Von.Id, ergebnis.Nach.Id, ergebnis.HatSichBewegt);
        if (ergebnis.Nachgetragen)
        {
            // Nie der Zeitwert (Angriffsmatrix I0041 H1): er ist Benutzereingabe.
            Log.Information("aufgabe.nachgetragen benutzerId={BenutzerId} boardId={BoardId} aufgabeId={AufgabeId} art={Art}",
                benutzer.Id, ergebnis.BoardId, ergebnis.Aufgabe, "aufgabe.bewegt");
        }

        return Results.Ok(new Bewegungsantwort(ergebnis.HatSichBewegt, ergebnis.Aufgabe, ergebnis.Von, ergebnis.Nach));
    }

    // Noch vor der Logik: Das Board wird nur für die Zeile des Protokolls gelesen, damit auch diese Abweisung ihr Board nennt (nie die Adresse).
    private static async Task<IResult> WeiseFruehAbAsync(HttpContext kontext, KarteBewegen bewegen, AngemeldeterBenutzer benutzer,
        string slug, int status, string grund)
    {
        var board = await bewegen.LiesBoardIdAsync(benutzer, slug, kontext.RequestAborted);
        return WeiseAb(kontext, status, grund, board);
    }

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? board = null, Guid? aufgabe = null)
    {
        Log.Information("aufgabe.bewegen-abgewiesen boardId={BoardId} aufgabeId={AufgabeId} vonSpalteId={VonSpalteId} nachSpalteId={NachSpalteId} grund={Grund}",
            board, aufgabe, null, null, grund);
        if (status == StatusCodes.Status413PayloadTooLarge)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Bewegungseingabe([property: JsonRequired] Guid Aufgabe, [property: JsonRequired] int Spalte, int? Index = null, string? Zeitpunkt = null);

    private sealed record Bewegungsantwort(bool Bewegt, Guid Aufgabe, Bewegungsergebnis.Spalte Von, Bewegungsergebnis.Spalte Nach);
}

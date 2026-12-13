using System.Text.Json.Serialization;
using KanbanE.BL.Boards.Umbenennen;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

internal static class Boardtitelendpunkt
{
    private const int HoechstgroesseInByte = 2048;
    private const string KeinRecht = "recht.fehlt";
    private const string Unbekannt = "board.nicht-gefunden";
    private const string UngueltigeForm = "anfrage.ungueltig";

    public static void Bilde(IEndpointRouteBuilder app, BoardUmbenennen umbenennen)
    {
        app.MapPut("/api/boards/{slug}/titel", (HttpContext kontext, string slug) => SetzeAsync(kontext, slug, umbenennen)).Wirkung(Wirkungen.BoardAdministrator)
            .Beschreibe("Benennt ein Board als Administrator mit Sitzung um. Adresse und Aufgabennummern bleiben unverändert.")
            .BeschreibeKoerper<Titeleingabe>().Produces<Titelantwort>()
            .Fehler(400, UngueltigeForm + " | board.titel-leer | board.titel-zu-lang | board.titel-ohne-adresse | board.titel-ungueltig")
            .Fehler(401, "anmeldung.erforderlich").Fehler(403, KeinRecht + " | anmeldung.sitzung-erforderlich")
            .Fehler(404, Unbekannt).Fehler(413, "anfrage.zu-gross").Fehler(415, "anfrage.kein-json");
    }

    private static async Task<IResult> SetzeAsync(HttpContext kontext, string slug, BoardUmbenennen umbenennen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var zugriff = await umbenennen.PruefeZugriffAsync(benutzer, slug, kontext.RequestAborted);
        return zugriff switch
        {
            Boardtitelzugriff.Erlaubt erlaubt => await LiesTitelUndSpeichereAsync(kontext, umbenennen, erlaubt),
            Boardtitelzugriff.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
            Boardtitelzugriff.BoardUnbekannt => WeiseAb(kontext, 404, Unbekannt),
            _ => throw new InvalidOperationException("Unbekannter Boardtitelzugriff.")
        };
    }

    private static async Task<IResult> LiesTitelUndSpeichereAsync(HttpContext kontext, BoardUmbenennen umbenennen, Boardtitelzugriff.Erlaubt erlaubt)
    {
        var istJson = Jsonanfrage.IstJson(kontext.Request.ContentType);
        if (!istJson)
        {
            return WeiseAb(kontext, 415, "anfrage.kein-json", erlaubt.BoardId);
        }

        var inhalt = await Jsonanfrage.LiesBegrenztAsync(kontext.Request, kontext.RequestAborted, HoechstgroesseInByte);
        if (inhalt is null)
        {
            return WeiseAb(kontext, 413, "anfrage.zu-gross", erlaubt.BoardId);
        }

        using var dokument = Jsonanfrage.LiesObjekt(inhalt);
        if (dokument is null)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var titel = Jsonanfrage.Textfeld(dokument, "titel");
        if (titel is null)
        {
            return WeiseAb(kontext, 400, UngueltigeForm, erlaubt.BoardId);
        }

        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await umbenennen.AusfuehrenAsync(benutzer, erlaubt, titel, kontext.RequestAborted);
        return Beantworte(kontext, benutzer.Id, ergebnis);
    }

    private static IResult Beantworte(HttpContext kontext, int benutzerId, Umbenennergebnis ergebnis) => ergebnis switch
    {
        Umbenennergebnis.Umbenannt umbenannt => Bestaetige(benutzerId, umbenannt),
        Umbenennergebnis.Unveraendert unveraendert => Results.Ok(new Titelantwort(unveraendert.Slug, unveraendert.Titel)),
        Umbenennergebnis.TitelAbgewiesen abgewiesen => WeiseAb(kontext, 400, Boardendpunkt.Titelfehlercode(abgewiesen.Grund), abgewiesen.BoardId),
        Umbenennergebnis.KeinRecht verboten => WeiseAb(kontext, 403, KeinRecht, verboten.BoardId),
        Umbenennergebnis.BoardUnbekannt => WeiseAb(kontext, 404, Unbekannt),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Umbenennen.")
    };

    private static IResult Bestaetige(int benutzerId, Umbenennergebnis.Umbenannt umbenannt)
    {
        Log.Information("board.umbenannt boardId={BoardId} benutzerId={BenutzerId}", umbenannt.BoardId, benutzerId);
        return Results.Ok(new Titelantwort(umbenannt.Slug, umbenannt.Titel));
    }

    private static IResult WeiseAb(HttpContext kontext, int status, string grund, int? boardId = null)
    {
        if (boardId is int id)
        {
            Log.Information("board.umbenennen-abgewiesen grund={Grund} boardId={BoardId}", grund, id);
        }
        else
        {
            Log.Information("board.umbenennen-abgewiesen grund={Grund}", grund);
        }

        var istHttpEinsPunktEins = kontext.Request.Protocol == "HTTP/1.1";
        if (istHttpEinsPunktEins)
        {
            kontext.Response.Headers.Connection = "close";
        }

        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Titeleingabe([property: JsonRequired] string Titel);
    private sealed record Titelantwort(string Slug, string Titel);
}

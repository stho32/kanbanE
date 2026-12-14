using KanbanE.BL.Abfragen;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.Web.Anmeldung;
using KanbanE.Web.Api;
using KanbanE.Web.Protokoll;
using Serilog;

namespace KanbanE.Web.Boards;

internal static class Archivierungsendpunkt
{
    private const string Aenderungsweg = "/api/boards/{slug}/archivierung";
    private const string NichtGefunden = "board.nicht-gefunden";
    private const string KeinRecht = "recht.fehlt";
    private const string SitzungErforderlich = "anmeldung.sitzung-erforderlich";
    private const string OhneAnmeldung = "anmeldung.erforderlich";
    private const string UngueltigeAbfrage = "anfrage.ungueltig";

    public static void Bilde(IEndpointRouteBuilder app, Boardarchivierung archivierung, ArchivierteBoardsLesen lesen)
    {
        app.MapPut(Aenderungsweg, (HttpContext kontext, string slug) => ArchiviereAsync(kontext, slug, archivierung)).Wirkung(Wirkungen.BoardAdministrator)
            .Beschreibe("Archiviert ein verwaltetes Board. Der Weg liest keinen Körper.")
            .Produces<Archivierungsantwort>().Fehler(401, OhneAnmeldung).Fehler(403, KeinRecht + " | " + SitzungErforderlich).Fehler(404, NichtGefunden);
        app.MapDelete(Aenderungsweg, (HttpContext kontext, string slug) => HoleZurueckAsync(kontext, slug, archivierung)).Wirkung(Wirkungen.BoardAdministrator)
            .Beschreibe("Holt ein verwaltetes Board aus dem Archiv zurück. Der Weg liest keinen Körper.")
            .Produces<Zurueckholantwort>().Fehler(401, OhneAnmeldung).Fehler(403, KeinRecht + " | " + SitzungErforderlich).Fehler(404, NichtGefunden);
        Func<HttpContext, Task<IResult>> liesArchiv = kontext => LiesArchivAsync(kontext, lesen);
        app.MapGet("/api/archivierte-boards", liesArchiv).Wirkung(Wirkungen.Sichtbare)
            .Beschreibe("Liest die archivierten Boards, die der angemeldete Benutzer verwalten darf.")
            .Abfragezahl("seite", "Seitennummer ab 1 (Vorgabe 1).")
            .Abfragezahl("proSeite", "Zeilen je Seite ab 1 (Vorgabe 20, begrenzt auf 100).")
            .Produces<Archivliste>().Fehler(400, UngueltigeAbfrage).Fehler(401, OhneAnmeldung).Fehler(403, SitzungErforderlich);
    }

    private static async Task<IResult> ArchiviereAsync(HttpContext kontext, string slug, Boardarchivierung archivierung)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await archivierung.ArchiviereAsync(benutzer, slug, kontext.RequestAborted);
        return ergebnis switch
        {
            Boardarchivergebnis.Archiviert archiviert => Bestaetige(archiviert),
            Boardarchivergebnis.Unveraendert { ArchiviertAm: { } seit } gleich => Results.Ok(new Archivierungsantwort(gleich.Slug, gleich.Titel, seit)),
            _ => WeiseAb(kontext, ergebnis)
        };
    }

    private static async Task<IResult> HoleZurueckAsync(HttpContext kontext, string slug, Boardarchivierung archivierung)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var ergebnis = await archivierung.HoleZurueckAsync(benutzer, slug, kontext.RequestAborted);
        return ergebnis switch
        {
            Boardarchivergebnis.Zurueckgeholt zurueckgeholt => Bestaetige(zurueckgeholt),
            Boardarchivergebnis.Unveraendert gleich => Results.Ok(new Zurueckholantwort(gleich.Slug, gleich.Titel)),
            _ => WeiseAb(kontext, ergebnis)
        };
    }

    private static async Task<IResult> LiesArchivAsync(HttpContext kontext, ArchivierteBoardsLesen lesen)
    {
        var benutzer = Anmeldepflicht.BenutzerAus(kontext);
        var abfrage = kontext.Request.Query;
        var seite = await lesen.AusfuehrenAsync(benutzer, Abfragewert.Aus(abfrage["seite"]), Abfragewert.Aus(abfrage["proSeite"]), kontext.RequestAborted);
        if (seite is null)
        {
            return Results.Json(Abweisung.Merke(kontext, UngueltigeAbfrage), statusCode: 400);
        }

        return Results.Ok(new Archivliste([.. seite], seite.HatWeitere));
    }

    private static IResult Bestaetige(Boardarchivergebnis.Archiviert ergebnis)
    {
        Log.Information("board.archiviert boardId={BoardId}", ergebnis.BoardId);
        return Results.Ok(new Archivierungsantwort(ergebnis.Slug, ergebnis.Titel, ergebnis.ArchiviertAm));
    }

    private static IResult Bestaetige(Boardarchivergebnis.Zurueckgeholt ergebnis)
    {
        Log.Information("board.zurueckgeholt boardId={BoardId}", ergebnis.BoardId);
        return Results.Ok(new Zurueckholantwort(ergebnis.Slug, ergebnis.Titel));
    }

    private static IResult WeiseAb(HttpContext kontext, Boardarchivergebnis ergebnis)
    {
        var (status, grund, boardId) = ergebnis switch
        {
            Boardarchivergebnis.BoardUnbekannt => (404, NichtGefunden, (int?)null),
            Boardarchivergebnis.KeinRecht verboten => (403, KeinRecht, (int?)verboten.BoardId),
            Boardarchivergebnis.SitzungErforderlich => (403, SitzungErforderlich, (int?)null),
            Boardarchivergebnis.SitzungUngueltig => (401, OhneAnmeldung, (int?)null),
            _ => throw new InvalidOperationException("Der Ausgang der Archivzustandsänderung ist unbekannt.")
        };
        Log.Information("board.archivieren-abgewiesen boardId={BoardId} grund={Grund}", boardId, grund);
        return Results.Json(Abweisung.Merke(kontext, grund), statusCode: status);
    }

    private sealed record Archivierungsantwort(string Slug, string Titel, DateTimeOffset ArchiviertAm);
    private sealed record Zurueckholantwort(string Slug, string Titel);
    private sealed record Archivliste(ArchiviertesBoard[] Boards, bool Weiter);
}
